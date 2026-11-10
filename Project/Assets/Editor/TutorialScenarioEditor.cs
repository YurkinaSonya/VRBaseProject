using System;
using TextEntryModes.Domain;
using UnityEditor;
using UnityEngine;
using VRTutorial.Domain;
using VRTutorial.Unity;

[CustomEditor(typeof(TutorialScenario))]
public sealed class TutorialScenarioEditor : Editor
{
    private int _firstMode;
    private bool _showRoute = true;
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("Сценарий читается без Play Mode. {mode} заменяется названием нужного режима. Назад/Далее доступны на каждом шаге.", MessageType.Info);
        DrawDefaultInspector();
        EditorGUILayout.Space();
        _showRoute = EditorGUILayout.Foldout(_showRoute, "Полный маршрут и тексты", true);
        if (!_showRoute) return;
        _firstMode = GUILayout.Toolbar(_firstMode, new[] { "Сначала Жесты", "Сначала Связка" });
        try
        {
            var modes = new[] { new InputModeInfo("gesture", "Жесты"), new InputModeInfo("coupled", "Связка") };
            var route = ((TutorialScenario)target).BuildPlan(modes[_firstMode].Id, modes);
            for (var i = 0; i < route.Length; ++i)
            {
                var step = route[i];
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField($"{i + 1}. {step.Title}", EditorStyles.boldLabel);
                EditorGUILayout.LabelField(step.Instruction, EditorStyles.wordWrappedLabel);
                EditorGUILayout.LabelField("Условие: " + Goal(step), EditorStyles.wordWrappedMiniLabel);
                EditorGUILayout.LabelField("Режим: " + (string.IsNullOrEmpty(step.RequiredMode) ? "любой" : step.RequiredMode)
                    + (step.SelectModeOnEnter ? " · включить при входе" : " · выбор пользователя"), EditorStyles.wordWrappedMiniLabel);
                EditorGUILayout.LabelField(step.AutoAdvance ? $"Автопереход после выполнения · минимум {step.MinimumSeconds:0.0} с" : "Переход кнопкой «Далее»",
                    EditorStyles.wordWrappedMiniLabel);
                if (!string.IsNullOrEmpty(step.Success)) EditorGUILayout.LabelField("После выполнения: " + step.Success, EditorStyles.wordWrappedMiniLabel);
                EditorGUILayout.EndVertical();
            }
        }
        catch (Exception error) { EditorGUILayout.HelpBox(error.Message, MessageType.Error); }
    }
    private static string Goal(TutorialStep step)
    {
        switch (step.Goal)
        {
            case TutorialGoal.Manual: return "прочитать и перейти дальше";
            case TutorialGoal.TextMatches: return "набрать «" + step.TargetText + "» на этом шаге";
            case TutorialGoal.GesturePosition: return "положение " + step.Pose + " · " + step.Hand;
            case TutorialGoal.ModeSelected: return "самостоятельно выбрать режим " + step.RequiredMode;
            default: return step.Goal + " × " + step.RequiredCount + (step.AnyHand ? " · любая рука" : " · " + step.Hand);
        }
    }
}
