using UnityEngine;

[CreateAssetMenu(menuName = "Narration/Voice Cue")]
public class VoiceCue : ScriptableObject
{
    [SerializeField] private AudioClip clip;
    [TextArea(1, 3)]
    [SerializeField] private string subtitle;
    [SerializeField] private int priority = 1;

    public AudioClip Clip => clip;
    public string Subtitle => subtitle;
    public int Priority => priority;
}