namespace Game.Dialogue
{
    public interface DialogueLinePresenter
    {
        bool IsPresenting { get; }
        bool ShowLine(string line, int priority);
    }
}
