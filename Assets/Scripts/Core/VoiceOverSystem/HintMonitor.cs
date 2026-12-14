using System;
using UnityEngine;

public class HintMonitor : MonoBehaviour
{
    public event Action<HintEvent> OnHint;        // a hint is due: play step.cue
    public event Action<float> OnHintDenied;      // asked too soon: seconds left

    public int HintLevel => level;
    public bool HasMoreHints => watching && settings != null && level < settings.Count;
    public float CooldownLeft => cooldownLeft;

    private HintSettings settings;
    private string puzzleId;
    private bool watching;
    private int level;
    private int failedAttempts;
    private float idleTimer;
    private float cooldownLeft;
    private bool narrationBusy;
    private HintEvent lastHint;
    private bool hasLastHint;

    public void Watch(string id, HintSettings hintSettings)
    {
        puzzleId = id;
        settings = hintSettings;
        watching = true;
        level = 0;
        ResetCounters();
        cooldownLeft = 0f;
        hasLastHint = false;

        if (settings == null)
            Debug.LogWarning($"[HintMonitor] Puzzle '{id}' has no HintSettings, so it gets no hints.", this);
    }

    public void StopWatching() => watching = false;

    public void ReportActivity()
    {
        if (watching) idleTimer = 0f;
    }

    public void ReportFailedAttempt()
    {
        if (watching) failedAttempts++;
    }

    public void SetNarrationBusy(bool busy)
    {
        if (narrationBusy && !busy) idleTimer = 0f;   // fresh idle period after the line ends
        narrationBusy = busy;
    }

    private void Update() => CheckProgress();

    public void CheckProgress()
    {
        if (!watching || settings == null) return;

        if (cooldownLeft > 0f) cooldownLeft -= Time.deltaTime;
        if (narrationBusy) return;                    // the player is listening, not idle

        idleTimer += Time.deltaTime;

        if (!HasMoreHints || cooldownLeft > 0f) return;

        HintStep step = settings.steps[level];
        if (step.idleSeconds > 0f && idleTimer >= step.idleSeconds)
            Trigger(HintReason.Idle);
        else if (step.failedAttempts > 0 && failedAttempts >= step.failedAttempts)
            Trigger(HintReason.FailedAttempts);
    }

    public bool RequestHint()
    {
        if (!watching || settings == null) return false;

        if (cooldownLeft > 0f)
        {
            OnHintDenied?.Invoke(cooldownLeft);
            return false;
        }

        if (HasMoreHints) { Trigger(HintReason.Requested); return true; }

        if (hasLastHint) { ReplayLast(); return true; }

        return false;
    }

    private void Trigger(HintReason reason)
    {
        HintStep step = settings.steps[level];
        HintEvent e = new HintEvent
        {
            PuzzleId = puzzleId,
            Level = level,
            Reason = reason,
            Step = step
        };

        lastHint = e;
        hasLastHint = true;

        level++;                                      // update the state first, then tell the listeners
        ResetCounters();
        cooldownLeft = Mathf.Max(0f, step.cooldown);

        OnHint?.Invoke(e);
    }

    private void ReplayLast()
    {
        HintEvent e = lastHint;
        e.Reason = HintReason.Requested;
        cooldownLeft = Mathf.Max(0f, e.Step.cooldown);
        OnHint?.Invoke(e);
    }

    private void ResetCounters()
    {
        failedAttempts = 0;
        idleTimer = 0f;
    }
}