using System;
using System.Globalization;
using System.Text;
using VRTextInput.Domain;

namespace VRTextInput.Application
{
    /// <summary>Scene-scoped document. Knows neither devices nor Unity views.</summary>
    public sealed class TextDocument : IReadOnlyTextDocument, IDisposable
    {
        private readonly IEventPublisher _events;
        private readonly IDisposable _symbols;
        private readonly IDisposable _edits;
        public TextSnapshot Snapshot { get; private set; } = new TextSnapshot(string.Empty, 0);

        public TextDocument(IEventPublisher publisher, IEventSubscriber subscriber)
        {
            _events = publisher;
            _symbols = subscriber.Subscribe<SymbolTyped>(OnSymbolTyped);
            _edits = subscriber.Subscribe<TextEditRequested>(OnEdit);
        }

        private void OnSymbolTyped(SymbolTyped typed)
        {
            if (!typed.Symbol.IsValid)
                throw new ArgumentException("A typed event must contain a valid symbol.");
            SetText((Snapshot.Text + typed.Symbol.Value).Normalize(NormalizationForm.FormC));
        }

        private void OnEdit(TextEditRequested edit)
        {
            switch (edit.Operation)
            {
                case TextEditOperation.Backspace:
                    var starts = StringInfo.ParseCombiningCharacters(Snapshot.Text);
                    if (starts.Length != 0)
                        SetText(Snapshot.Text.Substring(0, starts[starts.Length - 1]));
                    break;
                case TextEditOperation.Clear:
                    SetText(string.Empty);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(edit));
            }
        }

        private void SetText(string text)
        {
            if (text == Snapshot.Text)
                return;
            Snapshot = new TextSnapshot(text, Snapshot.Revision + 1);
            _events.Publish(new TextChanged(Snapshot));
        }

        public void Dispose()
        {
            _symbols.Dispose();
            _edits.Dispose();
        }
    }
}
