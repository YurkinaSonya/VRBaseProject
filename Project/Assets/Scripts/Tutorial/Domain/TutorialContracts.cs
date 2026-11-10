using SectorMenu.Domain;
using TextEntryModes.Domain;

namespace VRTutorial.Domain
{
    public enum TutorialGoal
    {
        Manual, RingOpened, RingConfirmed, RingCancelled, SpaceTyped, Backspace, Clear,
        ShiftHeld, GesturePosition, LayoutChanged, TextMatches, ModeSelected, SymbolsTyped
    }
    public enum TutorialFocus { None, TextField, ModeSwitch, LeftHand, RightHand, BothHands }

    public readonly struct TutorialObservation
    {
        public TutorialGoal Kind { get; }
        public ControllerHand Hand { get; }
        public RingPosition Pose { get; }
        public string Text { get; }
        public string ModeId { get; }
        public bool IsSnapshot { get; }
        public TutorialObservation(TutorialGoal kind, string modeId, ControllerHand hand = ControllerHand.Right,
            string text = null, RingPosition pose = RingPosition.Center, bool snapshot = false)
        {
            Kind = kind; ModeId = modeId; Hand = hand; Text = text; Pose = pose; IsSnapshot = snapshot;
        }
    }

    public sealed class TutorialStep
    {
        public string Id { get; }
        public string Title { get; }
        public string Instruction { get; }
        public string Success { get; }
        public string RequiredMode { get; }
        public bool SelectModeOnEnter { get; }
        public TutorialGoal Goal { get; }
        public bool AnyHand { get; }
        public ControllerHand Hand { get; }
        public RingPosition Pose { get; }
        public string TargetText { get; }
        public bool IgnoreCase { get; }
        public int RequiredCount { get; }
        public bool AcceptSnapshot { get; }
        public bool AutoAdvance { get; }
        public double MinimumSeconds { get; }
        public double SuccessSeconds { get; }
        public TutorialFocus Focus { get; }
        public bool Vibrate { get; }

        public TutorialStep(string id, string title, string instruction, string success = "",
            string requiredMode = "", bool selectModeOnEnter = false, TutorialGoal goal = TutorialGoal.Manual,
            bool anyHand = true, ControllerHand hand = ControllerHand.Right, RingPosition pose = RingPosition.Center,
            string targetText = "", bool ignoreCase = true, int requiredCount = 1, bool acceptSnapshot = false,
            bool autoAdvance = false, double minimumSeconds = 1.5, double successSeconds = 1,
            TutorialFocus focus = TutorialFocus.None, bool vibrate = false)
        {
            Id = id; Title = title; Instruction = instruction; Success = success;
            RequiredMode = requiredMode; SelectModeOnEnter = selectModeOnEnter; Goal = goal;
            AnyHand = anyHand; Hand = hand; Pose = pose; TargetText = targetText; IgnoreCase = ignoreCase;
            RequiredCount = requiredCount; AcceptSnapshot = acceptSnapshot; AutoAdvance = autoAdvance;
            MinimumSeconds = minimumSeconds; SuccessSeconds = successSeconds; Focus = focus; Vibrate = vibrate;
        }
    }

    public interface ITutorialSessionFactory
    {
        TutorialSession Create(System.Collections.Generic.IReadOnlyList<TutorialStep> steps);
    }
    public sealed class TutorialSessionFactory : ITutorialSessionFactory
    {
        public TutorialSession Create(System.Collections.Generic.IReadOnlyList<TutorialStep> steps) => new TutorialSession(steps);
    }
}
