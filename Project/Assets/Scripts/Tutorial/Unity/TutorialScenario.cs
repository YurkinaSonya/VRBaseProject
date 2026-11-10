using System;
using System.Collections.Generic;
using SectorMenu.Domain;
using TextEntryModes.Domain;
using UnityEngine;
using VRTutorial.Domain;

namespace VRTutorial.Unity
{
    [Serializable]
    public sealed class TutorialStepDefinition
    {
        [SerializeField] private string _id;
        [SerializeField] private string _title;
        [SerializeField, TextArea(2, 5)] private string _instruction;
        [SerializeField, TextArea(1, 3)] private string _success = "Получилось. Можно продолжить.";
        [SerializeField] private TutorialGoal _goal;
        [SerializeField, Tooltip("Рука различается для колец, положения и Shift. Текстовые события легаси не содержат руку.")]
        private bool _anyHand = true;
        [SerializeField] private ControllerHand _hand = ControllerHand.Right;
        [SerializeField] private RingPosition _pose;
        [SerializeField] private string _targetText;
        [SerializeField] private bool _ignoreCase = true;
        [SerializeField, Min(1)] private int _requiredCount = 1;
        [SerializeField] private bool _acceptCurrentState;
        [SerializeField] private bool _requireMode = true;
        [SerializeField] private bool _selectModeOnEnter = true;
        [SerializeField] private bool _autoAdvance;
        [SerializeField, Min(0)] private float _minimumSeconds = 2;
        [SerializeField, Min(0)] private float _successSeconds = 1;
        [SerializeField] private TutorialFocus _focus;
        [SerializeField] private bool _vibrate;

        public TutorialStep Create(string modeId, string modeLabel)
        {
            string Resolve(string value) => (value ?? string.Empty).Replace("{mode}", modeLabel ?? string.Empty);
            return new TutorialStep(_id, Resolve(_title), Resolve(_instruction), Resolve(_success),
                _requireMode ? modeId : string.Empty, _requireMode && _selectModeOnEnter, _goal,
                _anyHand, _hand, _pose, _targetText ?? string.Empty, _ignoreCase, _requiredCount,
                _acceptCurrentState, _autoAdvance, _minimumSeconds, _successSeconds, _focus, _vibrate);
        }
    }

    [Serializable]
    public sealed class TutorialModeSection
    {
        [SerializeField] private string _modeId;
        [SerializeField] private TutorialStepDefinition[] _steps;
        public string ModeId => _modeId;
        public TutorialStepDefinition[] Steps => _steps;
    }

    [CreateAssetMenu(menuName = "VR Text Input/Tutorial Scenario")]
    public sealed class TutorialScenario : ScriptableObject
    {
        [SerializeField] private TutorialStepDefinition[] _commonSteps;
        [SerializeField] private TutorialModeSection[] _modeSections;
        [SerializeField] private TutorialStepDefinition _switchModeStep;
        [SerializeField] private TutorialStepDefinition[] _finishSteps;

        public TutorialStep[] BuildPlan(string firstMode, IReadOnlyList<InputModeInfo> modes)
        {
            if (_modeSections == null || _modeSections.Length != 2) throw new InvalidOperationException("Configure two tutorial mode sections.");
            TutorialModeSection first = null, second = null;
            foreach (var section in _modeSections)
                if (section.ModeId == firstMode) first = section; else second = section;
            if (first == null || second == null || first.ModeId == second.ModeId)
                throw new InvalidOperationException("The active mode must match a tutorial section.");
            string Label(string id)
            {
                foreach (var mode in modes) if (mode.Id == id) return mode.Label;
                throw new InvalidOperationException("Tutorial mode is missing: " + id);
            }
            var result = new List<TutorialStep>();
            void Add(TutorialStepDefinition[] definitions, string mode)
            {
                if (definitions == null) return;
                foreach (var definition in definitions)
                    result.Add((definition ?? throw new InvalidOperationException("Missing tutorial step.")).Create(mode, Label(mode)));
            }
            Add(_commonSteps, first.ModeId);
            Add(first.Steps, first.ModeId);
            result.Add((_switchModeStep ?? throw new InvalidOperationException("Configure the mode-switch step.")).Create(second.ModeId, Label(second.ModeId)));
            Add(second.Steps, second.ModeId);
            Add(_finishSteps, second.ModeId);
            // Reuse the same validation as the runtime, without starting a lesson.
            new TutorialSession(result);
            return result.ToArray();
        }
    }
}
