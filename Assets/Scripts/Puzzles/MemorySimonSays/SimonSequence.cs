using System.Collections.Generic;
using UnityEngine;

public class SimonSequence : MonoBehaviour
{
    [SerializeField] private List<SimonColour> Colours = new List<SimonColour>();

    public int Length => Colours.Count;

    public void AddRandom()
    {
        int count = System.Enum.GetValues(typeof(SimonColour)).Length;
        Colours.Add((SimonColour)Random.Range(0, count));
    }

    public SimonColour ColourAt(int i)
    {
        return Colours[i];
    }

    // Needed because this is a component: it is not recreated between games.
    public void Clear()
    {
        Colours.Clear();
    }
}