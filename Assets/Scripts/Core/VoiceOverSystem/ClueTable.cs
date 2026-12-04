using System;
using System.Collections.Generic;
using UnityEngine;
using static PuzzelEvent;

[CreateAssetMenu(menuName = "Narration/Clue Table")]
public class ClueTable : ScriptableObject
{
    [Serializable]
    public class EventCue
    {
        public string puzzleId;       // empty = any puzzle
        public PuzzleEvent evt;
        public VoiceCue cue;
    }

    [SerializeField] private List<EventCue> events = new List<EventCue>();

    public VoiceCue Lookup(string puzzleId, PuzzleEvent evt)
    {
        foreach (EventCue e in events)
            if (e.evt == evt && e.puzzleId == puzzleId) return e.cue;

        foreach (EventCue e in events)
            if (e.evt == evt && string.IsNullOrEmpty(e.puzzleId)) return e.cue;

        return null;
    }
}