/// <summary>
/// What happened in a puzzle. Published on the GameEventBus so narration can react to it.
/// </summary>
public enum PuzzleEvent
{
    Started,
    Solved,
    Penalty
}
