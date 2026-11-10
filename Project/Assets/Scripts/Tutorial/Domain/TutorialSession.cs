using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VRTutorial.Domain
{
    /// <summary>Step navigation and evidence only. Never changes the application's text or input bindings.</summary>
    public sealed class TutorialSession
    {
        private readonly IReadOnlyList<TutorialStep> _steps;
        private int _count;
        private double _elapsed;
        private double _completedFor;
        private bool _allowAuto;
        public bool IsRunning { get; private set; }
        public int Index { get; private set; } = -1;
        public int Count => _steps.Count;
        public int Visit { get; private set; }
        public TutorialStep Step => Index >= 0 ? _steps[Index] : null;
        public bool Completed { get; private set; }
        public string PracticeText { get; private set; } = string.Empty;
        public string CurrentMode { get; private set; } = string.Empty;
        public bool ContextReady => Step == null || string.IsNullOrEmpty(Step.RequiredMode) || CurrentMode == Step.RequiredMode;
        public event Action Changed;

        public TutorialSession(IReadOnlyList<TutorialStep> steps)
        {
            if (steps == null || steps.Count == 0) throw new ArgumentException("Configure tutorial steps.", nameof(steps));
            var copy = new TutorialStep[steps.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < copy.Length; ++i)
            {
                var step = steps[i] ?? throw new ArgumentException("Missing tutorial step.", nameof(steps));
                if (string.IsNullOrWhiteSpace(step.Id) || !ids.Add(step.Id)) throw new ArgumentException("Step IDs must be unique.", nameof(steps));
                if (step.RequiredCount < 1 || !Finite(step.MinimumSeconds) || step.MinimumSeconds < 0
                    || !Finite(step.SuccessSeconds) || step.SuccessSeconds < 0)
                    throw new ArgumentException("Invalid step timing/count.", nameof(steps));
                if (step.Goal == TutorialGoal.TextMatches && string.IsNullOrEmpty(step.TargetText))
                    throw new ArgumentException("Text tasks need a target.", nameof(steps));
                copy[i] = step;
            }
            _steps = Array.AsReadOnly(copy);
        }

        public void Start(string currentMode)
        {
            CurrentMode = currentMode;
            IsRunning = true;
            Enter(0, true);
        }
        public void Next()
        {
            if (!IsRunning) return;
            if (Index == Count - 1) Stop(); else Enter(Index + 1, true);
        }
        public void Previous() { if (IsRunning && Index > 0) Enter(Index - 1, false); }
        public void Stop()
        {
            if (!IsRunning) return;
            IsRunning = false;
            ++Visit;
            Changed?.Invoke();
        }
        private void Enter(int index, bool allowAuto)
        {
            Index = index;
            ++Visit;
            _count = 0; _elapsed = 0; _completedFor = 0;
            _allowAuto = allowAuto;
            PracticeText = string.Empty;
            Completed = false;
            Changed?.Invoke();
        }

        public void Observe(TutorialObservation observation)
        {
            if (!IsRunning) return;
            if (observation.Kind == TutorialGoal.ModeSelected)
            {
                CurrentMode = observation.ModeId;
                Changed?.Invoke();
            }
            if (!IsRunning || !ContextReady || Completed || (observation.IsSnapshot && !Step.AcceptSnapshot)) return;
            if (observation.Kind != TutorialGoal.ModeSelected && observation.ModeId != CurrentMode) return;
            if (Step.Goal == TutorialGoal.TextMatches)
            {
                if (observation.Kind == TutorialGoal.SymbolsTyped)
                    PracticeText = (PracticeText + observation.Text).Normalize(NormalizationForm.FormC);
                else if (observation.Kind == TutorialGoal.Clear) PracticeText = string.Empty;
                else if (observation.Kind == TutorialGoal.Backspace)
                {
                    var starts = StringInfo.ParseCombiningCharacters(PracticeText);
                    if (starts.Length > 0) PracticeText = PracticeText.Substring(0, starts[starts.Length - 1]);
                }
                else return;
                Completed = string.Equals(PracticeText, Step.TargetText,
                    Step.IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
                Changed?.Invoke();
                return;
            }
            var matches = observation.Kind == Step.Goal;
            if (Step.Goal == TutorialGoal.SpaceTyped)
                matches = observation.Kind == TutorialGoal.SymbolsTyped && observation.Text == " ";
            if (!matches) return;
            if (!Step.AnyHand && observation.Hand != Step.Hand) return;
            if (Step.Goal == TutorialGoal.GesturePosition && observation.Pose != Step.Pose) return;
            if (++_count >= Step.RequiredCount) Completed = true;
            Changed?.Invoke();
        }

        public void Tick(double seconds)
        {
            if (!IsRunning || !Finite(seconds) || seconds < 0 || !ContextReady) return;
            _elapsed += seconds;
            if (Completed) _completedFor += seconds;
            if (Completed && _allowAuto && Step.AutoAdvance && _elapsed >= Step.MinimumSeconds && _completedFor >= Step.SuccessSeconds)
                Next();
        }
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
