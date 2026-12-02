using UnityEngine;

public class SimonSaysMiniGame : MiniGame
{
    [SerializeField] private SimonSequence sequence;
    [SerializeField] private SimonBoard board;
    [SerializeField] private int targetRounds = 5;

    private int round;
    private int inputIndex;
    private bool acceptingInput;
    public int Round => round;
    public int TargetRounds => targetRounds;

    // Right-click the component header in Play mode -> "Debug: start Simon Says".
    [ContextMenu("Debug: start Simon Says")]
    private void DebugStart()
    {
        BeginPuzzle();
    }
    private void Start()
    {
        BeginPuzzle();
    }

    protected override void BeginPuzzle()
    {
        base.BeginPuzzle();   // resets IsSolved/Attempts, starts hints, publishes Started

        StopAllCoroutines();
        sequence.Clear();
        round = 0;
        inputIndex = 0;
        acceptingInput = false;

        Unsubscribe();
        board.OnColourPressed += HandlePress;
        board.OnSequenceFinished += HandleSequenceFinished;
        board.OnFailFinished += HandleFailFinished;

        Debug.Log($"Simon Says: start, target rounds = {targetRounds}", this);
        NextRound();
    }

    // Adds one colour and shows the whole sequence again.
    private void NextRound()
    {
        round++;
        sequence.AddRandom();
        Debug.Log($"Simon Says: round {round}/{targetRounds}, length {sequence.Length}", this);
        PlaySequence();
    }

    // Locks input; the board unlocks it and calls HandleSequenceFinished when done.
    private void PlaySequence()
    {
        acceptingInput = false;
        inputIndex = 0;
        board.PlaySequence(sequence);
    }

    private void HandlePress(SimonColour c)
    {
        if (!acceptingInput) return;

        ReportActivity(); // any real press counts as activity for the hint timer

        if (c != sequence.ColourAt(inputIndex))
        {
            acceptingInput = false;
            ReportFailedAttempt();
            board.ShowFail(); // HandleFailFinished replays the same sequence
            return;
        }

        inputIndex++;
        EvaluateInput();
    }

    // Runs after every correct press: is the whole sequence repeated yet?
    private void EvaluateInput()
    {
        if (inputIndex < sequence.Length) return; // keep going

        acceptingInput = false;
        if (round >= targetRounds) CompletePuzzle();
        else NextRound();
    }

    private void HandleSequenceFinished()
    {
        inputIndex = 0;
        acceptingInput = true;
    }

    private void HandleFailFinished()
    {
        PlaySequence(); // retry the same sequence
    }

    protected override void OnCompleted()
    {
        acceptingInput = false;
        board.SetInputEnabled(false);
        board.ShowSuccess();
        Debug.Log("Simon Says: puzzle solved.");
        Unsubscribe();
    }

    private void Unsubscribe()
    {
        board.OnColourPressed -= HandlePress;
        board.OnSequenceFinished -= HandleSequenceFinished;
        board.OnFailFinished -= HandleFailFinished;
    }
}