namespace VRTextInput.Domain
{
    public readonly struct SymbolTyped
    {
        public TextSymbol Symbol { get; }
        public SymbolTyped(TextSymbol symbol) => Symbol = symbol;
    }

    public readonly struct TextEditRequested
    {
        public TextEditOperation Operation { get; }
        public TextEditRequested(TextEditOperation operation) => Operation = operation;
    }

    public readonly struct TextChanged
    {
        public TextSnapshot Snapshot { get; }
        public TextChanged(TextSnapshot snapshot) => Snapshot = snapshot;
    }
}
