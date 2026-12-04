using System.Collections.Generic;
using UnityEngine;
using static PuzzelEvent;

public delegate void PuzzleHandler(string puzzleId, PuzzleEvent evt);

public class GameEventBus : MonoBehaviour
{
    private struct Pending
    {
        public string PuzzleId;
        public PuzzleEvent Evt;
    }

    private readonly List<PuzzleHandler> handlers = new List<PuzzleHandler>();
    private readonly Queue<Pending> queue = new Queue<Pending>();

    public void Subscribe(PuzzleHandler handler)
    {
        if (handler == null || handlers.Contains(handler)) return;
        handlers.Add(handler);
    }

    public void Unsubscribe(PuzzleHandler handler)
    {
        handlers.Remove(handler);
    }

    public void Publish(string puzzleId, PuzzleEvent evt)
    {
        queue.Enqueue(new Pending { PuzzleId = puzzleId, Evt = evt });
    }

    private void Update()
    {
        int count = queue.Count;
        for (int i = 0; i < count; i++)
        {
            Pending p = queue.Dequeue();

            PuzzleHandler[] snapshot = handlers.ToArray();
            foreach (PuzzleHandler handler in snapshot)
            {
                try { handler(p.PuzzleId, p.Evt); }
                catch (System.Exception e) { Debug.LogException(e, this); }
            }
        }
    }
}