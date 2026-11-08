using System;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

public static class TextInputTestRunner
{
    [MenuItem("Tools/VR Base/Run Text Input Tests %&F9", false, 5)]
    public static void Run()
    {
        var runner = ScriptableObject.CreateInstance<TestRunnerApi>();
        var results = new Results();
        try
        {
            runner.RegisterCallbacks(results);
            runner.Execute(new ExecutionSettings(new Filter
            {
                testMode = TestMode.EditMode,
                assemblyNames = new[] { "VRTextInput.Tests" }
            }) { runSynchronously = true });
        }
        finally
        {
            runner.UnregisterCallbacks(results);
            UnityEngine.Object.DestroyImmediate(runner);
        }
        if (!results.Succeeded)
            throw new InvalidOperationException("Text input tests failed. See Logs/TextInput-EditMode.xml.");
    }

    private sealed class Results : ICallbacks
    {
        public bool Succeeded { get; private set; }
        public void RunStarted(ITestAdaptor testsToRun) { }
        public void TestStarted(ITestAdaptor test) { }
        public void TestFinished(ITestResultAdaptor result) { }
        public void RunFinished(ITestResultAdaptor result)
        {
            Succeeded = result.PassCount > 0 && result.FailCount == 0 && result.ResultState == "Passed";
            Directory.CreateDirectory("Logs");
            TestRunnerApi.SaveResultToFile(result, "Logs/TextInput-EditMode.xml");
            File.WriteAllText("Logs/TextInput-EditMode.txt", $"Passed: {result.PassCount}\nFailed: {result.FailCount}\nResult: {result.ResultState}\n");
            Debug.Log($"[VR Text Input] {result.PassCount} tests passed; {result.FailCount} failed.");
        }
    }
}
