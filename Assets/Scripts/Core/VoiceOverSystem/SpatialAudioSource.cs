using System;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SpatialAudioSource : MonoBehaviour
{
    [SerializeField] private AudioSource source;      // found automatically if empty
    [SerializeField] private Transform narrator;      // where the voice comes from (optional)

    public bool IsPlaying => source != null && source.isPlaying;
    public event Action OnFinished;                   // a clip played to the end (Stop() does not fire it)

    private bool playing;

    private void Awake()
    {
        if (source == null) source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f;                     // 1 = fully 3D
    }

    public void Play(AudioClip clip)
    {
        if (clip == null) return;
        Follow();
        source.clip = clip;
        source.Play();
        playing = true;
    }

    public void Stop()
    {
        playing = false;
        source.Stop();
    }

    private void Update()
    {
        Follow();

        if (playing && !source.isPlaying)
        {
            playing = false;
            OnFinished?.Invoke();
        }
    }

    private void Follow()
    {
        if (narrator != null) transform.position = narrator.position;
    }
}