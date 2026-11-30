using UnityEngine;
using static PuzzelEvent;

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

        if (hintMonitor == null) hintMonitor = FindFirstObjectByType<HintMonitor>();
        if (bus == null) bus = FindFirstObjectByType<GameEventBus>();

        if (hintMonitor == null) Debug.LogWarning($"{name}: no HintMonitor in the scene, hints are off.", this);
        if (bus == null) Debug.LogWarning($"{name}: no GameEventBus in the scene, narration events are off.", this);
    }
}