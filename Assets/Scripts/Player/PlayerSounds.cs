using UnityEngine;

public class PlayerSounds : MonoBehaviour
{
    [SerializeField] private AudioClip deathSFX;
    [SerializeField] private AudioClip hurtSFX;
    [SerializeField] private AudioClip respawnSFX;

    public void DeathSFX() => Play(deathSFX);
    public void HurtSFX() => Play(hurtSFX);
    public void RespawnSFX() => Play(respawnSFX);

    private void Play(AudioClip clip)
    {
        if (clip == null) return;

        AudioSource tempSource = gameObject.AddComponent<AudioSource>();
        tempSource.clip = clip;
        tempSource.Play();
        Destroy(tempSource, clip.length);
    }
}
