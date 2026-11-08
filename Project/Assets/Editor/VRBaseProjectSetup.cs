using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using VRTextInput.Domain;
using VRTextInput.Unity;
using Object = UnityEngine.Object;

public static class VRBaseProjectSetup
{
    public const string ScenePath = "Assets/Scenes/FirstScene.unity";
    public const string ActionsPath = "Assets/Input/VRInputActions.inputactions";
    public const string DisplayPath = "Assets/Prefabs/TextInput/TextDisplay.prefab";
    public const string DevicePath = "Assets/Prefabs/TextInput/TestInputDevice.prefab";
    public const string WorkspaceName = "Text Input Workspace";

    [MenuItem("Tools/VR Base/Prepare Text Input Workspace %&F5", false, 1)]
    public static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play mode first.");
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            throw new InvalidOperationException("Open FirstScene before preparing the workspace.");

        ConfigureXR();
        PlayerSettings.runInBackground = true;
        EnsureFolder("Assets/Materials");
        EnsureFolder("Assets/Prefabs/TextInput");
        EnsureFolder("Assets/Input/TextActions");
        ConfigureProjectContext();
        ConfigureScene(CreateDisplay(), CreateDevice());
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("[VR Base] Text input workspace prepared.");
    }

    private static void ConfigureXR()
    {
        var perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>("Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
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
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(target);
            settings.GetFeature<OculusTouchControllerProfile>().enabled = true;
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(general.AssignedSettings);
            EditorUtility.SetDirty(settings.GetFeature<OculusTouchControllerProfile>());
        }
        EditorUtility.SetDirty(perTarget);
        XRGeneralSettings.Instance = perTarget.SettingsForBuildTarget(BuildTargetGroup.Standalone);
    }

    private static void ConfigureProjectContext()
    {
        const string path = "Assets/Resources/ProjectContext.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var installer = root.GetComponentInChildren<CoreProjectInstaller>();
            var input = root.GetComponentInChildren<InputSystemUIInputModule>();
            root.GetComponentInChildren<EventSystem>().sendNavigationEvents = false;
            var serialized = new SerializedObject(installer);
            serialized.FindProperty("_uiInputModule").objectReferenceValue = input;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var oldUI = root.transform.Find("UI");
            if (oldUI)
                Object.DestroyImmediate(oldUI.gameObject);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static GameObject CreateDisplay()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(DisplayPath);
        if (existing)
            return existing;
        var root = new GameObject("TextDisplay", typeof(RectTransform), typeof(Image), typeof(TextDocumentView));
        try
        {
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(660f, 160f);
            root.GetComponent<Image>().color = new Color(0.035f, 0.029f, 0.05f, 0.96f);
            root.GetComponent<Image>().raycastTarget = false;
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(root.transform, false);
            var viewportRect = (RectTransform)viewport.transform;
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(24f, 20f);
            viewportRect.offsetMax = new Vector2(-24f, -20f);
            var text = CreateText(viewport.transform, string.Empty, new Vector2(612f, 120f), 42);
            text.alignment = TextAnchor.UpperLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var contentRect = text.rectTransform;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = Vector2.one;
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = new Vector2(0f, 120f);
            contentRect.anchoredPosition = Vector2.zero;
            root.GetComponent<TextDocumentView>().Configure(text, viewportRect);
            return PrefabUtility.SaveAsPrefabAsset(root, DisplayPath);
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static GameObject CreateDevice()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(DevicePath);
        if (existing)
            return existing;
        var root = new GameObject("TestInputDevice", typeof(RectTransform));
        try
        {
            ((RectTransform)root.transform).sizeDelta = new Vector2(520f, 220f);
            Key(root.transform, SymbolAction("Latin A", "A"), new Vector2(-150f, 55f), 135f);
            Key(root.transform, SymbolAction("Cyrillic Be", "Б"), new Vector2(0f, 55f), 135f);
            Key(root.transform, SymbolAction("Digit One", "1"), new Vector2(150f, 55f), 135f);
            Key(root.transform, SymbolAction("Space", " "), new Vector2(-120f, -55f), 195f);
            Key(root.transform, EditAction("Backspace", TextEditOperation.Backspace), new Vector2(45f, -55f), 105f);
            Key(root.transform, EditAction("Clear", TextEditOperation.Clear), new Vector2(165f, -55f), 105f);
            return PrefabUtility.SaveAsPrefabAsset(root, DevicePath);
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static TypeSymbolAction SymbolAction(string name, string symbol)
    {
        var path = $"Assets/Input/TextActions/{name}.asset";
        var action = AssetDatabase.LoadAssetAtPath<TypeSymbolAction>(path);
        if (action)
            return action;
        action = ScriptableObject.CreateInstance<TypeSymbolAction>();
        action.Configure(symbol);
        AssetDatabase.CreateAsset(action, path);
        return action;
    }

    private static EditTextAction EditAction(string name, TextEditOperation operation)
    {
        var path = $"Assets/Input/TextActions/{name}.asset";
        var action = AssetDatabase.LoadAssetAtPath<EditTextAction>(path);
        if (action)
            return action;
        action = ScriptableObject.CreateInstance<EditTextAction>();
        action.Configure(operation);
        AssetDatabase.CreateAsset(action, path);
        return action;
    }

    private static void Key(Transform parent, TextInputAction action, Vector2 position, float width)
    {
        var root = new GameObject(action.name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(TextInputKey));
        root.transform.SetParent(parent, false);
        var rect = (RectTransform)root.transform;
        rect.sizeDelta = new Vector2(width, 90f);
        rect.anchoredPosition = position;
        var image = root.GetComponent<Image>();
        image.color = new Color(0.19f, 0.16f, 0.24f);
        var button = root.GetComponent<Button>();
        button.targetGraphic = image;
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        var colors = button.colors;
        colors.highlightedColor = new Color(0.8f, 0.7f, 0.95f);
        colors.pressedColor = new Color(0.55f, 0.45f, 0.7f);
        button.colors = colors;
        var label = CreateText(root.transform, action.Label, new Vector2(width, 85f), 38);
        root.GetComponent<TextInputKey>().Configure(action, label);
    }

    private static Text CreateText(Transform parent, string value, Vector2 size, int fontSize)
    {
        var obj = new GameObject("Text", typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        ((RectTransform)obj.transform).sizeDelta = size;
        var text = obj.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.supportRichText = false;
        text.color = new Color(0.94f, 0.92f, 0.97f);
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        return text;
    }

    private static void ConfigureScene(GameObject displayPrefab, GameObject devicePrefab)
    {
        var rig = Object.FindFirstObjectByType<OVRCameraRig>();
        var installer = Object.FindFirstObjectByType<CoreSceneInstaller>();
        var serialized = new SerializedObject(installer);
        serialized.FindProperty("_cameraRig").objectReferenceValue = rig;
        serialized.FindProperty("_leftControllerAnchor").objectReferenceValue = rig.transform.Find("TrackingSpace/LeftHandAnchor/LeftControllerAnchor");
        serialized.FindProperty("_rightControllerAnchor").objectReferenceValue = rig.transform.Find("TrackingSpace/RightHandAnchor/RightControllerAnchor");
        serialized.FindProperty("_viewer").objectReferenceValue = rig.transform.Find("TrackingSpace/CenterEyeAnchor");
        serialized.ApplyModifiedPropertiesWithoutUndo();

        foreach (var old in EditorSceneManager.GetActiveScene().GetRootGameObjects()
            .Where(obj => obj.name == "[VR Base] Test Environment" || obj.name == "Main Camera"))
            Object.DestroyImmediate(old);
        if (!GameObject.Find("Floor"))
        {
            var floor = new GameObject("Floor", typeof(BoxCollider));
            floor.transform.position = new Vector3(0f, -0.05f, 0f);
            floor.GetComponent<BoxCollider>().size = new Vector3(10f, 0.1f, 10f);
        }
        if (!GameObject.Find(WorkspaceName))
        {
            var root = new GameObject(WorkspaceName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(TrackedDeviceRaycaster), typeof(VRUIRigBinding));
            root.layer = 5;
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(700f, 500f);
            rect.localScale = Vector3.one * 0.002f;
            var yaw = Quaternion.Euler(0f, rig.transform.eulerAngles.y, 0f);
            root.transform.SetPositionAndRotation(rig.transform.position + yaw * new Vector3(0f, 1.5f, 2.2f), yaw);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = rig.transform.Find("TrackingSpace/CenterEyeAnchor").GetComponent<Camera>();
            var display = (GameObject)PrefabUtility.InstantiatePrefab(displayPrefab, root.transform);
            ((RectTransform)display.transform).anchoredPosition = new Vector2(0f, 155f);
            var device = (GameObject)PrefabUtility.InstantiatePrefab(devicePrefab, root.transform);
            ((RectTransform)device.transform).anchoredPosition = new Vector2(0f, -80f);
        }
        GameObject.Find(WorkspaceName).transform.Find("TestInputDevice")?.gameObject.SetActive(false);
        const string skyPath = "Assets/Materials/Ash Violet Sky.mat";
        var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if (!sky)
        {
            sky = new Material(Shader.Find("VRTextInput/Ash Violet Sky"));
            AssetDatabase.CreateAsset(sky, skyPath);
        }
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.2f, 0.18f, 0.23f);
        RenderSettings.fog = false;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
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
