using UnityEngine;

public class VaultAudio : MonoBehaviour
{
    [SerializeField] private AudioClip vaultSFX;
    [Tooltip("Found on this GameObject if left empty.")]
    [SerializeField] private AudioSource audioSource;

    private void Awake()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    public void OpeningVault()
    {
        if (audioSource != null && vaultSFX != null) audioSource.PlayOneShot(vaultSFX);
    }
}
