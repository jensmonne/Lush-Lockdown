using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class AnimationManager : MonoBehaviour
{
    [SerializeField] private static AnimationManager instance;
    [SerializeField] private List<AnimationEntry> entries;
    private Dictionary<string, AnimationEntry> Lookup = new Dictionary<string, AnimationEntry>();
    public static void Play(string Name) 
    {
        if (!TryGetEntry(Name, out AnimationEntry entry)) return;
        entry.animator.Play(entry.state, 0, 0f);
    }
    public static void Stop(string Name) 
    {
        if (!TryGetEntry(Name, out AnimationEntry entry)) return;
        entry.animator.Rebind();
        entry.animator.Update(0f);
    }
    private static bool TryGetEntry(string Name, out AnimationEntry entry)
    {
        entry = null;

        if (instance == null)
        {
            Debug.LogWarning($"AnimationManager: no manager in the scene, can't find '{Name}'.");
            return false;
        }

        if (!instance.Lookup.TryGetValue(Name, out entry))
        {
            Debug.LogWarning($"AnimationManager: no animation called '{Name}'.", instance);
            return false;
        }

        if (entry.animator == null)
        {
            Debug.LogWarning($"AnimationManager: '{Name}' has no Animator assigned.", instance);
            return false;
        }

        return true;
    }
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning("AnimationManager: there is already a manager in the scene, ignoring this one.", this);
            return;
        }
        instance = this;

        Lookup.Clear();
        foreach (AnimationEntry entry in entries)
        {
            if (string.IsNullOrEmpty(entry.name))
            {
                Debug.LogWarning("AnimationManager: an entry has no name, skipping it.", this);
                continue;
            }

            if (Lookup.ContainsKey(entry.name))
            {
                Debug.LogWarning($"AnimationManager: '{entry.name}' is used twice, keeping the first one.", this);
                continue;
            }

            Lookup.Add(entry.name, entry);
        }
    }
}
