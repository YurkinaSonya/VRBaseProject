using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

/// <summary>CLI entry points for reproducing setup, tests and preview without desktop automation.</summary>
public static class TextInputBatch
{
    public static void PrepareAndTest()
    {
        EditorSceneManager.OpenScene(VRBaseProjectSetup.ScenePath);
        VRBaseProjectSetup.Prepare();
        VRBaseValidation.ValidateProject();
        TextInputTestRunner.Run();
        RenderPreview();
    }

    public static void RunSceneCheck()
    {
        EditorSceneManager.OpenScene(VRBaseProjectSetup.ScenePath);
        VRBaseProjectSetup.Prepare();
        SessionState.SetBool("VRBase.ArchitectureOnly", true);
        SessionState.SetBool("VRBase.ExitAfterPlay", true);
        VRBaseValidation.RunPlayModeCheck();
    }

    public static void BuildAndroid()
    {
        PrepareAndTest();
        // SDK editor hooks may change feature settings while the test runner runs.
        VRBaseProjectSetup.Prepare();
        VRBaseValidation.BuildQuestAPK();
    }

    private static void RenderPreview()
    {
        var obj = new GameObject("Preview Camera", typeof(Camera));
        var camera = obj.GetComponent<Camera>();
        camera.transform.position = new Vector3(0f, 1.5f, 0f);
        camera.fieldOfView = 47f;
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = 50f;
        camera.clearFlags = CameraClearFlags.Skybox;
        var canvas = Object.FindFirstObjectByType<Canvas>();
        canvas.worldCamera = camera;
        var target = new RenderTexture(1400, 1000, 24);
        var image = new Texture2D(1400, 1000, TextureFormat.RGB24, false);
        try
        {
            Canvas.ForceUpdateCanvases();
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1400, 1000), 0, 0);
            image.Apply();
            Directory.CreateDirectory("Logs");
            File.WriteAllBytes("Logs/TextInput-Preview.png", image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = null;
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(obj);
        }
    }
}
