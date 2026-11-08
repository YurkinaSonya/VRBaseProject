namespace VRTextInput.Domain
{
    public interface ITextInput
    {
        void Type(TextSymbol symbol);
        void Edit(TextEditOperation operation);
    }

    public enum TextEditOperation
    {
        Backspace = 0,
        Clear = 1
    }

    public interface ITextInputAction
    {
        void Execute(ITextInput input);
    }
}
