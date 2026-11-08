using System;

namespace VRTextInput.Domain
{
    public readonly struct TextSnapshot
    {
        public string Text { get; }
        public long Revision { get; }
        public TextSnapshot(string text, long revision)
        {
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Revision = revision;
        }
    }

    public interface IReadOnlyTextDocument
    {
        TextSnapshot Snapshot { get; }
    }
}
