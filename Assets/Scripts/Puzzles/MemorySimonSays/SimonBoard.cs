using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SimonBoard : MonoBehaviour
{
    [SerializeField] private SimonButton[] buttons = new SimonButton[4];

    [Header("Timing")]
    [SerializeField] private float leadInSeconds = 0.8f;
    [SerializeField] private float flashMs = 500f;
    [SerializeField] private float gapMs = 250f;
    [SerializeField] private int failBlinks = 3;
    [SerializeField] private float failBlinkMs = 200f;

    // Raised when the player presses any of the buttons.
    public event Action<SimonColour> OnColourPressed;
    // Raised when PlaySequence has shown every colour (buttons are unlocked by then).
    public event Action OnSequenceFinished;
    // Raised when the ShowFail blink has ended (buttons are still locked).
    public event Action OnFailFinished;

    private readonly Dictionary<SimonColour, SimonButton> byColour = new Dictionary<SimonColour, SimonButton>();
    private Coroutine routine;

    private void Awake()
    {
        foreach (SimonButton b in buttons)
        {
            if (b == null)
            {
                Debug.LogWarning("[SimonBoard] A button slot is empty.", this);
                continue;
            }
            byColour[b.Colour] = b;
            b.OnPressed += HandleButtonPressed;
        }
    }

    private void OnDestroy()
    {
        foreach (SimonButton b in buttons)
        {
            if (b != null) b.OnPressed -= HandleButtonPressed;
        }
    }

    // Shows the sequence one colour at a time, with the buttons locked.
    public void PlaySequence(SimonSequence seq)
    {
        Run(PlayRoutine(seq));
    }

    // Lights one button (used by PlaySequence, can also be called directly).
    public void Flash(SimonColour c)
    {
        if (byColour.TryGetValue(c, out SimonButton b)) b.Flash(flashMs);
        else Debug.LogWarning($"[SimonBoard] No button for {c}.", this);
    }

    // Lock or unlock all buttons for the player.
    public void SetInputEnabled(bool on)
    {
        foreach (SimonButton b in buttons)
        {
            if (b != null) b.SetInteractable(on);
        }
    }

    // All buttons blink together, without tones, to show a wrong press.
    public void ShowFail()
    {
        Run(FailRoutine());
    }

    // All buttons blink twice together, without tones, to show the puzzle is solved.
    public void ShowSuccess()
    {
        Run(SuccessRoutine());
    }

    private void Run(IEnumerator r)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(r);
    }

    private IEnumerator PlayRoutine(SimonSequence seq)
    {
        SetInputEnabled(false);
        yield return new WaitForSeconds(leadInSeconds);

        for (int i = 0; i < seq.Length; i++)
        {
            Flash(seq.ColourAt(i));
            yield return new WaitForSeconds((flashMs + gapMs) / 1000f);
        }

        routine = null;
        SetInputEnabled(true);
        OnSequenceFinished?.Invoke();
    }

    private IEnumerator FailRoutine()
    {
        SetInputEnabled(false);

        for (int n = 0; n < failBlinks; n++)
        {
            foreach (SimonButton b in buttons)
            {
                if (b != null) b.Flash(failBlinkMs, false);
            }
            yield return new WaitForSeconds(failBlinkMs * 2f / 1000f);
        }

        routine = null;
        OnFailFinished?.Invoke();
    }

    private IEnumerator SuccessRoutine()
    {
        SetInputEnabled(false);

        for (int n = 0; n < 2; n++)
        {
            foreach (SimonButton b in buttons)
            {
                if (b != null) b.Flash(400f, false);
            }
            yield return new WaitForSeconds(0.8f);
        }

        routine = null;
    }

    private void HandleButtonPressed(SimonColour c)
    {
        OnColourPressed?.Invoke(c);
    }
}