using System.Collections.Generic;
using UnityEngine;
using static PuzzelEvent;

public class NarrationManager : MonoBehaviour
{
    [Header("Links")]
    [SerializeField] private HintMonitor monitor;        // found automatically if empty
    [SerializeField] private GameEventBus bus;           // found automatically if empty
    [SerializeField] private ClueTable clueTable;
    [SerializeField] private SpatialAudioSource audioSource;
    [SerializeField] private SubtitleDisplay subs;       // optional: no subtitles if empty

    [Header("Settings")]
    [SerializeField] private int maxQueueSize = 5;
    [SerializeField] private VoiceCue hintDeniedCue;     // optional: "give it a moment"

    private readonly List<VoiceCue> queue = new List<VoiceCue>();
    private VoiceCue current;

    private void Awake()
    {
        if (monitor == null) monitor = FindAnyObjectByType<HintMonitor>();
        if (bus == null) bus = FindAnyObjectByType<GameEventBus>();

        if (clueTable == null) Debug.LogWarning("NarrationManager: no ClueTable, puzzle events will be silent.", this);
        if (audioSource == null) Debug.LogError("NarrationManager: no SpatialAudioSource assigned.", this);
    }

    private void OnEnable()
    {
        if (bus != null) bus.Subscribe(OnPuzzleEvent);
        if (monitor != null)
        {
            monitor.OnHint += OnHint;
            monitor.OnHintDenied += OnHintDenied;
        }
        if (audioSource != null) audioSource.OnFinished += OnLineFinished;
    }

    private void OnDisable()
    {
        if (bus != null) bus.Unsubscribe(OnPuzzleEvent);
        if (monitor != null)
        {
            monitor.OnHint -= OnHint;
            monitor.OnHintDenied -= OnHintDenied;
        }
        if (audioSource != null) audioSource.OnFinished -= OnLineFinished;
    }

    // ---------- What starts a line ----------

    private void OnPuzzleEvent(string puzzleId, PuzzleEvent evt)
    {
        if (clueTable == null) return;
        if (evt == PuzzleEvent.Solved) queue.Clear();     // a waiting hint is useless now
        Play(clueTable.Lookup(puzzleId, evt));
    }

    private void OnHint(HintEvent e)
    {
        if (e.Step != null) Play(e.Step.cue);
    }

    private void OnHintDenied(float secondsLeft)
    {
        Play(hintDeniedCue);
    }

    // ---------- Playback ----------

    public void Play(VoiceCue cue)
    {
        if (cue == null) return;
        if (cue == current || queue.Contains(cue)) return;

        if (ShouldInterrupt(cue)) Halt();

        Enqueue(cue);

        if (current == null) AdvanceOrIdle();
    }

    public void StopCurrent()
    {
        Halt();
        AdvanceOrIdle();
    }

    private bool ShouldInterrupt(VoiceCue cue) => current != null && cue.Priority > current.Priority;

    private void OnLineFinished()
    {
        if (subs != null) subs.Hide();
        current = null;
        AdvanceOrIdle();
    }

    // ---------- Internals ----------

    private void Enqueue(VoiceCue cue)
    {
        int index = queue.Count;
        for (int i = 0; i < queue.Count; i++)
        {
            if (queue[i].Priority < cue.Priority) { index = i; break; }
        }
        queue.Insert(index, cue);

        while (queue.Count > maxQueueSize)
            queue.RemoveAt(queue.Count - 1);
    }

    private void Halt()
    {
        if (audioSource != null) audioSource.Stop();
        if (subs != null) subs.Hide();
        current = null;
    }

    private void AdvanceOrIdle()
    {
        while (queue.Count > 0)
        {
            VoiceCue next = queue[0];
            queue.RemoveAt(0);

            if (next.Clip == null || audioSource == null)
            {
                Debug.LogWarning($"NarrationManager: cue '{next.name}' has no recording, skipped.", this);
                continue;
            }

            current = next;
            audioSource.Play(current.Clip);
            if (subs != null) subs.Show(current.Subtitle);
            if (monitor != null) monitor.SetNarrationBusy(true);
            return;
        }

        if (monitor != null) monitor.SetNarrationBusy(false);
    }
}