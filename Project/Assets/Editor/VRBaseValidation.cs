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
            OpenXRProjectValidation.GetCurrentValidationIssues(issues, target);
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
        var canvas = prefab.GetComponentInChildren<Canvas>();
        Check(report, canvas.renderMode == RenderMode.WorldSpace && canvas.GetComponent<TrackedDeviceRaycaster>(), "World-space UI with tracked-device raycaster");
        var input = prefab.GetComponentInChildren<InputSystemUIInputModule>();
        Check(report, input.actionsAsset && input.trackedDevicePosition && input.trackedDeviceOrientation && input.leftClick, "UI action references assigned");
        Check(report, input.trackedDevicePosition && input.trackedDeviceOrientation
            && input.trackedDevicePosition.action != null && input.trackedDeviceOrientation.action != null
            && input.trackedDevicePosition.action.bindings.Any(b => b.path == "<XRController>/pointerPosition")
            && input.trackedDeviceOrientation.action.bindings.Any(b => b.path == "<XRController>/pointerRotation"), "UI uses OpenXR aim pose");
        foreach (var transform in prefab.GetComponentsInChildren<Transform>(true))
            CheckMissingScripts(report, transform.gameObject);
        Check(report, AssetDatabase.LoadAssetAtPath<ScreenView>(VRBaseProjectSetup.ScreenPath), "Diagnostics screen prefab exists");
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
            return;
        RuntimeErrors.Clear();
        _started = 0;
        SessionState.SetBool(PendingKey, true);
        EditorApplication.isPlaying = true;
    }

    private static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
            _started = EditorApplication.timeSinceStartup;
        if (state == PlayModeStateChange.EnteredEditMode)
            SessionState.SetBool(PendingKey, false);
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
        // Link may need several seconds to move from IDLE to READY after entering Play.
        var activeDisplays = new List<XRDisplaySubsystem>();
        SubsystemManager.GetSubsystems(activeDisplays);
        if (EditorApplication.timeSinceStartup - _started < 30 && !activeDisplays.Any(display => display.running))
            return;
        var report = new Report();
        try
        {
            var loader = XRGeneralSettings.Instance?.Manager?.activeLoader;
            report.runtime = OpenXRRuntime.name + " " + OpenXRRuntime.version;
            report.headsetStatus = $"OVR hmdPresent={OVRPlugin.hmdPresent}, userPresent={OVRPlugin.userPresent}, headset={OVRPlugin.GetSystemHeadsetType()}";
            Check(report, loader is OpenXRLoader, "OpenXR loader active in Play mode");
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            Check(report, displays.Any(d => d.running && d.GetRenderPassCount() > 0), "XR display running with render passes");
            var inputs = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(inputs);
            Check(report, inputs.Any(i => i.running), "XR input subsystem running");
            foreach (var node in new[] { XRNode.Head, XRNode.LeftHand, XRNode.RightHand })
            {
                var device = InputDevices.GetDeviceAtXRNode(node);
                var tracked = device.TryGetFeatureValue(CommonUsages.isTracked, out var value) && value;
                if (node == XRNode.Head)
                    Check(report, tracked, "Headset tracked: " + device.name);
                else
                    (tracked ? report.passed : report.warnings).Add(node + ": " + device.name + ", tracked=" + tracked);
            }

            var rig = Object.FindFirstObjectByType<OVRCameraRig>();
            var input = EventSystem.current.currentInputModule as InputSystemUIInputModule;
            var screen = Object.FindFirstObjectByType<VRDiagnosticsScreen>();
            var canvas = screen.GetComponentInParent<Canvas>();
            Check(report, input && input.xrTrackingOrigin == rig.trackingSpace, "UI tracking origin bound to VR rig");
            Check(report, canvas.worldCamera == rig.centerEyeAnchor.GetComponent<Camera>(), "UI event camera bound to center eye");
            Canvas.ForceUpdateCanvases();
            var button = screen.GetComponentInChildren<Button>();
            var pointer = new ExtendedPointerEventData(EventSystem.current)
            {
                pointerType = UIPointerType.Tracked,
                trackedDevicePosition = button.transform.position - canvas.transform.forward * 2f,
                trackedDeviceOrientation = canvas.transform.rotation
            };
            var hits = new List<RaycastResult>();
            canvas.GetComponent<TrackedDeviceRaycaster>().Raycast(pointer, hits);
            Check(report, hits.Any(hit => hit.gameObject == button.gameObject), "World-space controller ray hits test button");
            var cube = GameObject.Find("Input Test Cube").GetComponent<Renderer>();
            var before = new MaterialPropertyBlock();
            cube.GetPropertyBlock(before);
            button.onClick.Invoke();
            var after = new MaterialPropertyBlock();
            cube.GetPropertyBlock(after);
            Check(report, before.GetColor("_BaseColor") != after.GetColor("_BaseColor"), "Button click reaches scene through DI event manager");
            Check(report, RuntimeErrors.Count == 0, "No runtime errors or exceptions");
            report.failed.AddRange(RuntimeErrors.Distinct());
        }
        catch (Exception error) { report.failed.Add(error.ToString()); }
        finally
        {
            SessionState.SetBool(PendingKey, false);
            Save(report, "PlayMode");
            EditorApplication.isPlaying = false;
        }
    }

    [MenuItem("Tools/VR Base/Build Quest APK %&F8", false, 4)]
    public static void BuildQuestAPK()
    {
        var validation = ProjectReport();
        Save(validation, "Project");
        if (validation.failed.Count != 0)
            return;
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
            Debug.LogError("[VR Base] Android build failed. See Console and Logs/VRBase-Build.txt.");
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
