using System;
using UnityEngine;

[Serializable]
public class HintStep
{
    public float idleSeconds = 45f;   // give this hint after this many seconds of doing nothing (0 = never)
    public int failedAttempts = 0;    // ...or after this many mistakes (0 = never)
    public float cooldown = 20f;      // quiet time after THIS hint, before the next one
    public VoiceCue cue;              // the recording and subtitle
}
public enum HintReason
{
    Idle,
    FailedAttempts,
    Requested
}

public struct HintEvent
{
    public string PuzzleId;
    public int Level;          // 0 = first nudge
    public HintReason Reason;
    public HintStep Step;      // holds the cue to play
}