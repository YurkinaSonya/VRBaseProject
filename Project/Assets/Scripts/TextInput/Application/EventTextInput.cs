using System;
using VRTextInput.Domain;

namespace VRTextInput.Application
{
    public sealed class EventTextInput : ITextInput
    {
        private readonly IEventPublisher _events;
        public EventTextInput(IEventPublisher events) => _events = events;

        public void Type(TextSymbol symbol)
        {
            if (!symbol.IsValid)
                throw new ArgumentException("The default TextSymbol is not a printable symbol.", nameof(symbol));
            _events.Publish(new SymbolTyped(symbol));
        }

        public void Edit(TextEditOperation operation)
        {
            if (operation != TextEditOperation.Backspace && operation != TextEditOperation.Clear)
                throw new ArgumentOutOfRangeException(nameof(operation));
            _events.Publish(new TextEditRequested(operation));
        }
    }
}
