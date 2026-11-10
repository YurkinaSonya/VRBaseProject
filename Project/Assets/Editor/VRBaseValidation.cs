using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.OpenXR;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using VRTextInput.Domain;
using VRTextInput.Unity;
using SectorMenu.Unity;
using SectorMenu.Domain;
using TextEntryModes.Unity;
using VRTutorial.Unity;
using Zenject;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class VRBaseValidation
{
    private const string PendingKey = "VRBase.PlayCheck.Pending";
    private static double _started;
    private static readonly List<string> RuntimeErrors = new();

    [Serializable]
    private class Report
    {
        public string utc = DateTime.UtcNow.ToString("O");
        public string runtime;
        public string headsetStatus;
        public List<string> passed = new();
        public List<string> warnings = new();
        public List<string> failed = new();
    }

    static VRBaseValidation()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
        Application.logMessageReceived += OnLog;
        EditorApplication.update += Tick;
    }

    [MenuItem("Tools/VR Base/Validate Project %&F6", false, 2)]
    public static void ValidateProject()
    {
        var report = ProjectReport();
        Save(report, "Project");
    }

    private static Report ProjectReport()
    {
        var report = new Report();
        foreach (var target in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
        {
            var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(target);
            Check(report, xr && xr.InitManagerOnStart && xr.Manager && xr.Manager.activeLoaders.Any(l => l is OpenXRLoader),
                $"{target}: OpenXR loader and initialization");
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(target);
            Check(report, settings && settings.GetFeature<OculusTouchControllerProfile>()?.enabled == true,
                $"{target}: Oculus Touch controller profile");
            var issues = new List<OpenXRFeature.ValidationRule>();
            // Some OpenXR rules consult the selected UI tab instead of the supplied target.
            var selectedTarget = EditorUserBuildSettings.selectedBuildTargetGroup;
            try
            {
                EditorUserBuildSettings.selectedBuildTargetGroup = target;
                OpenXRProjectValidation.GetCurrentValidationIssues(issues, target);
            }
            finally { EditorUserBuildSettings.selectedBuildTargetGroup = selectedTarget; }
            foreach (var issue in issues)
                (issue.error ? report.failed : report.warnings).Add($"{target}: {issue.message}");
        }
        Check(report, PlayerSettings.runInBackground, "Continue rendering while Editor loses focus");
        Check(report, EditorBuildSettings.scenes.Any(s => s.enabled && s.path == VRBaseProjectSetup.ScenePath), "FirstScene included in build");
        Check(report, EditorBuildSettings.scenes.All(s => File.Exists(s.path)), "All build scene paths exist");
        Check(report, Object.FindObjectsByType<OVRCameraRig>(FindObjectsSortMode.None).Length == 1, "Exactly one VR camera rig");
        foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                CheckMissingScripts(report, transform.gameObject);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/ProjectContext.prefab");
        var canvas = Object.FindFirstObjectByType<Canvas>();
        Check(report, canvas && canvas.renderMode == RenderMode.WorldSpace && canvas.GetComponent<TrackedDeviceRaycaster>(), "World-space UI with tracked-device raycaster");
        var input = prefab.GetComponentInChildren<InputSystemUIInputModule>();
        Check(report, !prefab.GetComponentInChildren<EventSystem>().sendNavigationEvents, "UI pointer clicks reserved separately from text command buttons");
        Check(report, input.actionsAsset && input.trackedDevicePosition && input.trackedDeviceOrientation && input.leftClick, "UI action references assigned");
        Check(report, input.trackedDevicePosition && input.trackedDeviceOrientation
            && input.trackedDevicePosition.action != null && input.trackedDeviceOrientation.action != null
            && input.trackedDevicePosition.action.bindings.Any(b => b.path == "<XRController>/pointerPosition")
            && input.trackedDeviceOrientation.action.bindings.Any(b => b.path == "<XRController>/pointerRotation"), "UI uses OpenXR aim pose");
        foreach (var transform in prefab.GetComponentsInChildren<Transform>(true))
            CheckMissingScripts(report, transform.gameObject);
        Check(report, AssetDatabase.LoadAssetAtPath<GameObject>(VRBaseProjectSetup.DisplayPath), "Text display prefab exists");
        Check(report, AssetDatabase.LoadAssetAtPath<GameObject>(VRBaseProjectSetup.DevicePath), "Test input device prefab exists");
        var view = Object.FindFirstObjectByType<TextDocumentView>();
        Check(report, view && view.Content && view.Viewport && !view.GetComponent<InputField>()
            && string.IsNullOrEmpty(view.Content.text), "Read-only display starts empty");
        Check(report, RenderSettings.skybox && RenderSettings.skybox.shader.name == "VRTextInput/Ash Violet Sky", "Ash violet gradient sky assigned");
        var floor = GameObject.Find("Floor");
        Check(report, floor && floor.GetComponent<Collider>() && !floor.GetComponent<Renderer>(), "Floor has collision without a renderer");
        var menus = Object.FindObjectsByType<ControllerSectorMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Check(report, menus.Length == 0, "Prototype sector devices replaced by experimental modes");
        foreach (var menu in menus)
            Check(report, menu.TryValidate(out _), "Sector action bindings: " + menu.name);
        var legacyDevice = canvas ? canvas.transform.Find("TestInputDevice") : null;
        Check(report, legacyDevice && !legacyDevice.gameObject.activeSelf, "Legacy test device is hidden");
        var gestureInputs = Object.FindObjectsByType<GestureControllerInput>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Check(report, gestureInputs.Length == 2 && gestureInputs.Any(g => g.Hand == ControllerHand.Left)
            && gestureInputs.Any(g => g.Hand == ControllerHand.Right), "Independent gesture controllers configured");
        foreach (var gesture in gestureInputs)
            Check(report, gesture.Profile && gesture.Profile.TryValidate(out _), "Gesture layout profile: " + gesture.name);
        var coupledInputs = Object.FindObjectsByType<CoupledControllerInput>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Check(report, coupledInputs.Length == 1, "One coordinated two-hand input session configured");
        foreach (var coupled in coupledInputs)
            Check(report, coupled.Profile && coupled.Profile.Count == 10 && coupled.Profile.TryValidate(out _),
                "Ten-layout coupled profile: " + coupled.name);
        Check(report, Object.FindFirstObjectByType<InputModeSelectorView>() && Object.FindFirstObjectByType<InputModesHost>(),
            "Input mode host and selector exist");
        var modeBindings = new SerializedObject(Object.FindFirstObjectByType<CoreSceneInstaller>()).FindProperty("_inputModes");
        Check(report, modeBindings.arraySize == 2
            && modeBindings.GetArrayElementAtIndex(0).objectReferenceValue is InputModeRoot firstMode && firstMode.Info.Id == "gesture"
            && modeBindings.GetArrayElementAtIndex(1).objectReferenceValue is InputModeRoot secondMode && secondMode.Info.Id == "coupled",
            "Gesture mode is first; coupled mode is second");
        var tutorial = Object.FindFirstObjectByType<TutorialController>();
        Check(report, tutorial && tutorial.Scenario, "Tutorial widget and scenario configured");
        if (tutorial && tutorial.Scenario)
        {
            try
            {
                var infos = new TextEntryModes.Domain.InputModeInfo[modeBindings.arraySize];
                for (var i = 0; i < infos.Length; ++i)
                    infos[i] = ((InputModeRoot)modeBindings.GetArrayElementAtIndex(i).objectReferenceValue).Info;
                foreach (var info in infos)
                    Check(report, tutorial.Scenario.BuildPlan(info.Id, infos).Length > 0, "Tutorial route from " + info.Id);
            }
            catch (Exception exception) { report.failed.Add("Tutorial scenario: " + exception.Message); }
        }
        return report;
    }

    private static void CheckMissingScripts(Report report, GameObject gameObject)
    {
        if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gameObject) != 0)
            report.failed.Add("Missing script on " + gameObject.name);
    }

    [MenuItem("Tools/VR Base/Run Play Mode Check %&F7", false, 3)]
    public static void RunPlayModeCheck()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play mode before starting the check.");
        var report = ProjectReport();
        Save(report, "Project");
        if (report.failed.Count != 0)
        {
            if (Application.isBatchMode)
                EditorApplication.Exit(1);
            return;
        }
        RuntimeErrors.Clear();
        _started = 0;
        SessionState.SetBool(PendingKey, true);
        if (SessionState.GetBool("VRBase.ArchitectureOnly", false))
            XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone).InitManagerOnStart = false;
        EditorApplication.isPlaying = true;
    }

    private static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
            _started = EditorApplication.timeSinceStartup;
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(PendingKey, false);
            if (Application.isBatchMode && SessionState.GetBool("VRBase.ExitAfterPlay", false))
                EditorApplication.Exit(SessionState.GetInt("VRBase.PlayExitCode", 1));
        }
    }

    private static void OnLog(string message, string stack, LogType type)
    {
        if (SessionState.GetBool(PendingKey, false) && (type == LogType.Exception || type == LogType.Error || type == LogType.Assert))
            RuntimeErrors.Add(message);
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(PendingKey, false) || !EditorApplication.isPlaying || _started <= 0
            || EditorApplication.timeSinceStartup - _started < 8)
            return;
        var report = new Report();
        GameObject temporaryDevice = null;
        var previousDeviceActive = false;
        try
        {
            var loader = XRGeneralSettings.Instance?.Manager?.activeLoader;
            report.runtime = OpenXRRuntime.name + " " + OpenXRRuntime.version;
            report.headsetStatus = $"OVR hmdPresent={OVRPlugin.hmdPresent}, userPresent={OVRPlugin.userPresent}, headset={OVRPlugin.GetSystemHeadsetType()}";
            if (!SessionState.GetBool("VRBase.ArchitectureOnly", false))
                Check(report, loader is OpenXRLoader, "OpenXR loader active in Play mode");
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            (displays.Any(d => d.running && d.GetRenderPassCount() > 0) ? report.passed : report.warnings)
                .Add("XR display running with render passes (requires awake headset)");
            var inputs = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(inputs);
            (inputs.Any(i => i.running) ? report.passed : report.warnings).Add("XR input subsystem running");
            foreach (var node in new[] { XRNode.Head, XRNode.LeftHand, XRNode.RightHand })
            {
                var device = InputDevices.GetDeviceAtXRNode(node);
                var tracked = device.TryGetFeatureValue(CommonUsages.isTracked, out var value) && value;
                if (node == XRNode.Head)
                    (tracked ? report.passed : report.warnings).Add("Headset tracked: " + device.name);
                else
                    (tracked ? report.passed : report.warnings).Add(node + ": " + device.name + ", tracked=" + tracked);
            }

            var rig = Object.FindFirstObjectByType<OVRCameraRig>();
            var input = EventSystem.current.currentInputModule as InputSystemUIInputModule;
            var view = Object.FindFirstObjectByType<TextDocumentView>();
            var canvas = view.GetComponentInParent<Canvas>();
            Check(report, input && input.xrTrackingOrigin == rig.trackingSpace, "UI tracking origin bound to VR rig");
            Check(report, canvas.worldCamera == rig.centerEyeAnchor.GetComponent<Camera>(), "UI event camera bound to center eye");
            Canvas.ForceUpdateCanvases();
            var deviceRoot = canvas.transform.Find("TestInputDevice").gameObject;
            temporaryDevice = deviceRoot;
            previousDeviceActive = deviceRoot.activeSelf;
            deviceRoot.SetActive(true);
            Canvas.ForceUpdateCanvases();
            var keys = deviceRoot.GetComponentsInChildren<TextInputKey>();
            var button = keys[0].GetComponent<Button>();
            var pointer = new ExtendedPointerEventData(EventSystem.current)
            {
                pointerType = UIPointerType.Tracked,
                trackedDevicePosition = button.transform.position - canvas.transform.forward * 2f,
                trackedDeviceOrientation = canvas.transform.rotation
            };
            var hits = new List<RaycastResult>();
            canvas.GetComponent<TrackedDeviceRaycaster>().Raycast(pointer, hits);
            Check(report, hits.Any(hit => hit.gameObject == button.gameObject), "World-space ray hits an input key");
            var container = Object.FindFirstObjectByType<SceneContext>().Container;
            var textInput = container.Resolve<ITextInput>();
            var document = container.Resolve<IReadOnlyTextDocument>();
            textInput.Edit(TextEditOperation.Clear);
            foreach (var key in keys.Where(k => k.Action is TypeSymbolAction action && action.Symbol.Value != " "))
                key.GetComponent<Button>().onClick.Invoke();
            Check(report, document.Snapshot.Text == "AБ1" && view.Content.text == "AБ1", "Keys -> actions -> input port -> typed events -> document -> view");
            keys.First(k => k.Action is TypeSymbolAction action && action.Symbol.Value == " ").GetComponent<Button>().onClick.Invoke();
            Check(report, view.Content.text == "AБ1 ", "Space action");
            keys.First(k => k.Action is EditTextAction action && action.Operation == TextEditOperation.Backspace).GetComponent<Button>().onClick.Invoke();
            Check(report, view.Content.text == "AБ1", "Backspace action");
            deviceRoot.SetActive(false);
            textInput.Type(TextSymbol.From("X"));
            Check(report, view.Content.text == "AБ1X", "Disabling device preserves document and other input sources");
            deviceRoot.SetActive(true);
            view.enabled = false;
            textInput.Type(TextSymbol.From("Y"));
            Check(report, document.Snapshot.Text == "AБ1XY" && view.Content.text == "AБ1X", "Disabled view unsubscribes while document continues");
            view.enabled = true;
            Check(report, view.Content.text == "AБ1XY", "Re-enabled view restores current snapshot");
            var typed = 0;
            using (container.Resolve<IEventSubscriber>().Subscribe<SymbolTyped>(_ => ++typed))
            {
                deviceRoot.SetActive(false);
                deviceRoot.SetActive(true);
                button.onClick.Invoke();
            }
            Check(report, typed == 1, "Re-enabling device does not duplicate click listeners");
            keys.First(k => k.Action is EditTextAction action && action.Operation == TextEditOperation.Clear).GetComponent<Button>().onClick.Invoke();
            Check(report, document.Snapshot.Text == string.Empty && view.Content.text == string.Empty, "Clear action");
            for (var i = 0; i < 120; ++i)
                textInput.Type(TextSymbol.From("W"));
            textInput.Type(TextSymbol.From("Z"));
            Canvas.ForceUpdateCanvases();
            var vertices = view.Content.cachedTextGenerator.verts;
            var lastGlyph = 120 * 4;
            var lastTop = vertices.Count > lastGlyph
                ? view.Viewport.InverseTransformPoint(view.Content.transform.TransformPoint(
                    vertices[lastGlyph].position / view.Content.pixelsPerUnit)).y
                : float.PositiveInfinity;
            Check(report, document.Snapshot.Text.Length == 121 && view.Content.text.EndsWith("Z")
                && lastTop > view.Viewport.rect.yMin && lastTop <= view.Viewport.rect.yMax,
                "Long text keeps latest input visible without truncating document");
            textInput.Edit(TextEditOperation.Clear);
            Check(report, RuntimeErrors.Count == 0, "No runtime errors or exceptions");
            report.failed.AddRange(RuntimeErrors.Distinct());
        }
        catch (Exception error) { report.failed.Add(error.ToString()); }
        finally
        {
            if (temporaryDevice) temporaryDevice.SetActive(previousDeviceActive);
            SessionState.SetBool(PendingKey, false);
            Save(report, "PlayMode");
            SessionState.SetInt("VRBase.PlayExitCode", report.failed.Count == 0 ? 0 : 1);
            EditorApplication.isPlaying = false;
        }
    }

    [MenuItem("Tools/VR Base/Build Quest APK %&F8", false, 4)]
    public static void BuildQuestAPK()
    {
        var validation = ProjectReport();
        Save(validation, "Project");
        if (validation.failed.Count != 0)
            throw new InvalidOperationException("Project validation failed. See Logs/VRBase-Project.json.");
        Directory.CreateDirectory("Builds/Quest2");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = "Builds/Quest2/VRBase.apk",
            target = BuildTarget.Android,
            options = BuildOptions.Development
        });
        File.WriteAllText("Logs/VRBase-Build.txt", $"Result: {report.summary.result}\nErrors: {report.summary.totalErrors}\nSize: {report.summary.totalSize}\nDuration: {report.summary.totalTime}\n");
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Android build failed. See Console and Logs/VRBase-Build.txt.");
        else
            Debug.Log("[VR Base] Android build succeeded: Builds/Quest2/VRBase.apk");
    }

    private static void Check(Report report, bool condition, string description)
    {
        (condition ? report.passed : report.failed).Add(description);
    }

    private static void Save(Report report, string name)
    {
        Directory.CreateDirectory("Logs");
        File.WriteAllText($"Logs/VRBase-{name}.json", JsonUtility.ToJson(report, true));
        var result = $"[VR Base] {name}: {report.passed.Count} passed, {report.failed.Count} failed, {report.warnings.Count} warnings. See Logs/VRBase-{name}.json.";
        if (report.failed.Count == 0)
            Debug.Log(result);
        else
            Debug.LogError(result);
    }
}
