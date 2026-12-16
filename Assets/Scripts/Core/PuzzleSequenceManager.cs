using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Runs the puzzles of the room in order. Only the current puzzle is unlocked; solving it unlocks the next one.
/// When the last puzzle is solved, onComplete is called (open the exit, stop the timer, ...).
/// </summary>
public class PuzzleSequenceManager : MonoBehaviour
{
    [Tooltip("The puzzles in the order they must be solved.")]
    [SerializeField] private List<Puzzle> sequence = new();

    [Tooltip("Called when every puzzle in the sequence is solved.")]
    public UnityEvent onComplete;

    [Tooltip("Called every time a puzzle in the sequence is solved, with the puzzle that was solved.")]
    public UnityEvent<Puzzle> onPuzzleSolved;

    [Tooltip("Unlock the first puzzle as soon as the scene starts. Turned off by the GameLoop when the scene has a main menu: then the puzzles wait for Start.")]
    [SerializeField] private bool beginOnStart = true;

    private int currentIndex;
    private bool begun;

    public bool BeginOnStart { get => beginOnStart; set => beginOnStart = value; }

    public Puzzle CurrentPuzzle => currentIndex < sequence.Count ? sequence[currentIndex] : null;
    public int SolvedCount => currentIndex;
    public int TotalCount => sequence.Count;
    public bool IsComplete => sequence.Count > 0 && currentIndex >= sequence.Count;

    private void Start()
    {
        sequence.RemoveAll(p => p == null);

        foreach (var puzzle in sequence)
            puzzle.Solved += OnPuzzleSolved;

        if (beginOnStart) Begin();
    }

    /// <summary>Unlocks the first puzzle. Called on Start, or by the GameLoop when the player presses Start.</summary>
    public void Begin()
    {
        if (begun) return;
        begun = true;

        if (sequence.Count == 0)
        {
            Debug.LogWarning("[PuzzleSequenceManager] The sequence is empty, there is nothing to solve.", this);
            return;
        }

        sequence[0].Unlock();
    }

    private void OnDestroy()
    {
        foreach (var puzzle in sequence)
        {
            if (puzzle != null) puzzle.Solved -= OnPuzzleSolved;
        }
    }

    private void OnPuzzleSolved(Puzzle puzzle)
    {
        if (puzzle != CurrentPuzzle) return;

        currentIndex++;
        PlayerHaptics.Success();
        onPuzzleSolved.Invoke(puzzle);

        if (CurrentPuzzle != null)
        {
            CurrentPuzzle.Unlock();
            return;
        }

        Debug.Log("[PuzzleSequenceManager] All puzzles solved.", this);
        onComplete.Invoke();
    }

    [ContextMenu("Skip Current Puzzle")]
    public void SkipCurrentPuzzle()
    {
        if (!Application.isPlaying || CurrentPuzzle == null) return;

        Debug.Log($"[PuzzleSequenceManager] Skipping '{CurrentPuzzle.PuzzleName}' (debug).", this);
        CurrentPuzzle.Complete();
    }

    private void OnValidate()
    {
        var seen = new HashSet<Puzzle>();
        foreach (var puzzle in sequence)
        {
            if (puzzle != null && !seen.Add(puzzle))
                Debug.LogWarning($"[PuzzleSequenceManager] '{puzzle.PuzzleName}' is in the sequence more than once.", this);
        }
    }
}
