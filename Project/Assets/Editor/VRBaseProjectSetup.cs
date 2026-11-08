using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using Object = UnityEngine.Object;

public static class VRBaseProjectSetup
{
    public const string ScenePath = "Assets/Scenes/FirstScene.unity";
    public const string ScreenPath = "Assets/Resources/UI/VRDiagnosticsScreen.prefab";
    public const string ActionsPath = "Assets/Input/VRInputActions.inputactions";
    private const string EnvironmentName = "[VR Base] Test Environment";

    [MenuItem("Tools/VR Base/Prepare Foundation %&F5", false, 1)]
    public static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play mode before preparing the project.");
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            throw new InvalidOperationException("Open FirstScene before preparing the foundation.");

        ConfigureXR();
        PlayerSettings.runInBackground = true;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => File.Exists(s.path)).ToArray();

        EnsureFolder("Assets/Input");
        EnsureFolder("Assets/Materials");
        EnsureFolder("Assets/Resources/UI");
        var actions = CreateInputActions();
        var screen = CreateDiagnosticsScreen();
        ConfigureProjectContext(actions, screen);
        ConfigureScene();
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("[VR Base] Foundation prepared. Use Tools > VR Base > Validate Project, then Run Play Mode Check.");
    }

    private static void ConfigureXR()
    {
        var perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>("Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
        if (!perTarget)
            throw new InvalidOperationException("XR settings asset was not found.");

        foreach (var target in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
        {
            if (!perTarget.HasSettingsForBuildTarget(target))
                perTarget.CreateDefaultSettingsForBuildTarget(target);
            var general = perTarget.SettingsForBuildTarget(target);
            if (!general.AssignedSettings)
                perTarget.CreateDefaultManagerSettingsForBuildTarget(target);
            general.InitManagerOnStart = true;
            if (!XRPackageMetadataStore.AssignLoader(general.AssignedSettings, typeof(OpenXRLoader).FullName, target))
                throw new InvalidOperationException($"Could not assign OpenXR for {target}.");
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(general.AssignedSettings);

            var openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(target);
            var touch = openXR.GetFeature<OculusTouchControllerProfile>();
            if (!touch)
                throw new InvalidOperationException($"Oculus Touch feature is missing for {target}.");
            touch.enabled = true;
            EditorUtility.SetDirty(touch);
            EditorUtility.SetDirty(openXR);
        }
        EditorUtility.SetDirty(perTarget);
        // XR Management uses Standalone in Editor, even with Android selected as the build target.
        XRGeneralSettings.Instance = perTarget.SettingsForBuildTarget(BuildTargetGroup.Standalone);
    }

    private static InputActionAsset CreateInputActions()
    {
        if (!File.Exists(ActionsPath))
        {
            var source = AssetDatabase.GUIDToAssetPath("ca9f5fa95ffab41fb9a615ab714db018");
            var actions = InputActionAsset.FromJson(File.ReadAllText(source));
            actions.name = "VRInputActions";
            foreach (var map in actions.actionMaps.ToArray())
                if (map.name != "UI")
                    actions.RemoveActionMap(map);
            var ui = actions.FindActionMap("UI", true);
            var position = ui.FindAction("TrackedDevicePosition", true);
            var rotation = ui.FindAction("TrackedDeviceOrientation", true);
            position.ChangeBinding(0).WithPath("<XRController>/pointerPosition");
            rotation.ChangeBinding(0).WithPath("<XRController>/pointerRotation");
            File.WriteAllText(ActionsPath, actions.ToJson());
            Object.DestroyImmediate(actions);
            AssetDatabase.ImportAsset(ActionsPath, ImportAssetOptions.ForceSynchronousImport);
        }
        return AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
    }

    private static InputActionReference Reference(InputActionAsset asset, string name)
    {
        var action = asset.FindAction("UI/" + name, true);
        return AssetDatabase.LoadAllAssetsAtPath(ActionsPath).OfType<InputActionReference>()
            .First(reference => reference.action.id == action.id);
    }

    private static void ConfigureProjectContext(InputActionAsset actions, ScreenView screen)
    {
        const string path = "Assets/Resources/ProjectContext.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var canvas = root.GetComponentInChildren<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)canvas.transform;
            rect.localPosition = new Vector3(0f, 1.5f, 2.2f);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * 0.002f;
            rect.sizeDelta = new Vector2(700f, 500f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            if (!canvas.GetComponent<TrackedDeviceRaycaster>())
                canvas.gameObject.AddComponent<TrackedDeviceRaycaster>();
            if (!canvas.GetComponent<VRUIRigBinding>())
                canvas.gameObject.AddComponent<VRUIRigBinding>();

            var input = root.GetComponentInChildren<InputSystemUIInputModule>();
            // The actionsAsset setter remaps existing references into transient objects.
            // Assign imported sub-assets directly so every reference survives saving/reloading.
            var serializedInput = new SerializedObject(input);
            serializedInput.FindProperty("m_ActionsAsset").objectReferenceValue = actions;
            var fields = new[] { "m_PointAction", "m_LeftClickAction", "m_RightClickAction", "m_MiddleClickAction",
                "m_ScrollWheelAction", "m_MoveAction", "m_SubmitAction", "m_CancelAction",
                "m_TrackedDevicePositionAction", "m_TrackedDeviceOrientationAction" };
            var names = new[] { "Point", "Click", "RightClick", "MiddleClick", "ScrollWheel", "Navigate", "Submit", "Cancel",
                "TrackedDevicePosition", "TrackedDeviceOrientation" };
            for (var i = 0; i < fields.Length; ++i)
                serializedInput.FindProperty(fields[i]).objectReferenceValue = Reference(actions, names[i]);
            serializedInput.FindProperty("m_PointerBehavior").intValue = (int)UIPointerBehavior.AllPointersAsIs;
            serializedInput.ApplyModifiedPropertiesWithoutUndo();

            var controller = new SerializedObject(root.GetComponentInChildren<UIController>());
            var views = controller.FindProperty("_views");
            if (!Enumerable.Range(0, views.arraySize).Any(i => views.GetArrayElementAtIndex(i).objectReferenceValue == screen))
            {
                views.InsertArrayElementAtIndex(views.arraySize);
                views.GetArrayElementAtIndex(views.arraySize - 1).objectReferenceValue = screen;
            }
            controller.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static ScreenView CreateDiagnosticsScreen()
    {
        var existing = AssetDatabase.LoadAssetAtPath<ScreenView>(ScreenPath);
        if (existing)
            return existing;

        var root = new GameObject("VRDiagnosticsScreen", typeof(RectTransform), typeof(Image), typeof(VRDiagnosticsScreen));
        try
        {
            var rect = (RectTransform)root.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = new Color(0.035f, 0.065f, 0.1f, 0.97f);
            var screen = root.GetComponent<VRDiagnosticsScreen>();
            var serialized = new SerializedObject(screen);
            serialized.FindProperty("_id").stringValue = "vr-diagnostics";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            CreateText(root.transform, "Title", "VR BASE / QUEST 2", new Vector2(0f, 180f), new Vector2(640f, 55f), 36);
            CreateText(root.transform, "Instructions", "Наведите луч и нажмите курок.\nКуб справа изменит цвет.", new Vector2(0f, 105f), new Vector2(640f, 70f), 24);
            var status = CreateText(root.transform, "Status", "Подключение XR…", new Vector2(0f, 10f), new Vector2(640f, 100f), 22);
            var buttonRoot = new GameObject("Test Input", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonRoot.transform.SetParent(root.transform, false);
            var buttonRect = (RectTransform)buttonRoot.transform;
            buttonRect.sizeDelta = new Vector2(400f, 65f);
            buttonRect.anchoredPosition = new Vector2(0f, -95f);
            buttonRoot.GetComponent<Image>().color = new Color(0.06f, 0.6f, 0.5f);
            var button = buttonRoot.GetComponent<Button>();
            button.targetGraphic = buttonRoot.GetComponent<Image>();
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            CreateText(buttonRoot.transform, "Label", "Проверить ввод", Vector2.zero, new Vector2(390f, 60f), 27);
            var counter = CreateText(root.transform, "Clicks", "Нажатий: 0", new Vector2(0f, -180f), new Vector2(640f, 55f), 23);
            screen.Configure(status, counter, button);
            return PrefabUtility.SaveAsPrefabAsset(root, ScreenPath).GetComponent<ScreenView>();
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static Text CreateText(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        var rect = (RectTransform)obj.transform;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        var text = obj.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        return text;
    }

    private static void ConfigureScene()
    {
        var rig = Object.FindFirstObjectByType<OVRCameraRig>();
        if (!rig)
            throw new InvalidOperationException("FirstScene must contain an OVRCameraRig.");
        var tracking = rig.transform.Find("TrackingSpace");
        var pointerMaterial = MaterialAsset("Pointer", new Color(0.15f, 1f, 0.8f), true);
        foreach (var left in new[] { true, false })
        {
            var name = left ? "Left UI Pointer" : "Right UI Pointer";
            if (tracking.Find(name))
                continue;
            var pointer = new GameObject(name, typeof(LineRenderer), typeof(VRUIPointer));
            pointer.transform.SetParent(tracking, false);
            pointer.GetComponent<VRUIPointer>().Configure(tracking, left);
            var line = pointer.GetComponent<LineRenderer>();
            line.sharedMaterial = pointerMaterial;
            line.positionCount = 2;
            line.startWidth = line.endWidth = 0.003f;
            line.useWorldSpace = true;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
        }

        if (GameObject.Find(EnvironmentName))
            return;
        var root = new GameObject(EnvironmentName);
        var floor = MaterialAsset("Floor", new Color(0.15f, 0.19f, 0.23f));
        var grid = MaterialAsset("Grid", new Color(0.25f, 0.35f, 0.4f));
        var teal = MaterialAsset("Test Cube", new Color(0.1f, 0.8f, 0.7f));
        Box(root.transform, "Floor", new Vector3(0f, -0.05f, 0f), new Vector3(10f, 0.1f, 10f), floor);
        for (var i = -4; i <= 4; ++i)
        {
            Box(root.transform, $"Grid X {i}", new Vector3(i, 0.002f, 0f), new Vector3(0.012f, 0.003f, 10f), grid);
            Box(root.transform, $"Grid Z {i}", new Vector3(0f, 0.002f, i), new Vector3(10f, 0.003f, 0.012f), grid);
        }
        var cube = Box(root.transform, "Input Test Cube", new Vector3(1.3f, 1.1f, 2.2f), Vector3.one * 0.4f, teal);
        Box(root.transform, "Cube Pedestal", new Vector3(1.3f, 0.4f, 2.2f), new Vector3(0.5f, 0.8f, 0.5f), grid);
        var demo = root.AddComponent<VRFoundationDemo>();
        demo.Configure(cube.GetComponent<Renderer>());
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = scale;
        box.GetComponent<Renderer>().sharedMaterial = material;
        return box;
    }

    private static Material MaterialAsset(string name, Color color, bool unlit = false)
    {
        var path = $"Assets/Materials/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material)
            return material;
        material = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
