using UnityEngine;

/// <summary>
/// One-shot sounds for the player: hurt, choking and death.
/// </summary>
public class PlayerSounds : MonoBehaviour
{
    [SerializeField] private AudioClip deathSFX;
    [SerializeField] private AudioClip hurtSFX;
    [SerializeField] private AudioClip chokingSFX;

    public void DeathSFX() => Play(deathSFX);
    public void HurtSFX() => Play(hurtSFX);
    public void ChokingSFX() => Play(chokingSFX);

    // A temporary AudioSource per sound, so sounds can overlap and each one cleans itself up.
    private void Play(AudioClip clip)
    {
        if (clip == null) return;

        AudioSource tempSource = gameObject.AddComponent<AudioSource>();
        tempSource.clip = clip;
        tempSource.Play();
        Destroy(tempSource, clip.length);
    }
}
