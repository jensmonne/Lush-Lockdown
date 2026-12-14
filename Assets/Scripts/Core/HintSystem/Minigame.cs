using UnityEngine;

public abstract class MiniGame : MonoBehaviour
{
    [Header("Hint and narration link")]
    [SerializeField] protected string puzzleId = "puzzle";
    [SerializeField] private HintSettings hintSettings;
    [SerializeField] private HintMonitor hintMonitor;   // found automatically if empty
    [SerializeField] private GameEventBus bus;          // found automatically if empty

    public bool IsSolved { get; private set; }
    public int Attempts { get; private set; }

    private bool linked;

    protected virtual void BeginPuzzle()
    {
        FindLinks();
        IsSolved = false;
        Attempts = 0;

        if (hintMonitor != null) hintMonitor.Watch(puzzleId, hintSettings);
        Publish(PuzzleEvent.Started);
    }

    public void ReportActivity()
    {
        if (IsSolved) return;
        FindLinks();
        if (hintMonitor != null) hintMonitor.ReportActivity();
    }

    protected void ReportFailedAttempt()
    {
        if (IsSolved) return;
        FindLinks();
        Attempts++;

        if (hintMonitor != null)
        {
            hintMonitor.ReportFailedAttempt();
            hintMonitor.ReportActivity();
        }
        Publish(PuzzleEvent.Penalty);
    }

    protected void CompletePuzzle()
    {
        if (IsSolved) return;
        FindLinks();
        IsSolved = true;

        if (hintMonitor != null) hintMonitor.StopWatching();
        Publish(PuzzleEvent.Solved);
        OnCompleted();
    }

    protected virtual void OnCompleted() { }

    private void Publish(PuzzleEvent evt)
    {
        if (bus != null) bus.Publish(puzzleId, evt);
    }

    private void FindLinks()
    {
        if (linked) return;
        linked = true;

        if (hintMonitor == null) hintMonitor = FindAnyObjectByType<HintMonitor>();
        if (bus == null) bus = FindAnyObjectByType<GameEventBus>();

        // One line per minigame instead of two: the hint/narration system is optional.
        if (hintMonitor == null || bus == null)
        {
            string missing = hintMonitor == null && bus == null ? "HintMonitor and GameEventBus"
                           : hintMonitor == null ? "HintMonitor" : "GameEventBus";
            Debug.LogWarning($"[{GetType().Name}] No {missing} in the scene, so hints/narration are off for '{puzzleId}'.", this);
        }
    }
}