namespace SectorMenu.Domain
{
    /// <summary>A menu command, independent of text input, controllers and rendering.</summary>
    public interface ISectorAction
    {
        void Execute();
    }
}
