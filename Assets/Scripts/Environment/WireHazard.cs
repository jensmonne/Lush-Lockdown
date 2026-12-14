using UnityEngine;

/// <summary>
/// A live wire: the first touch hurts the player, the second one kills them.
/// </summary>
public class WireHazard : MonoBehaviour
{
    [Tooltip("Found in the scene if left empty.")]
    [SerializeField] private HealthScript healthScript;
    [SerializeField] private AudioClip shockSFX;
    [SerializeField] private string playerTag = "Player";
    [Tooltip("Touches that are allowed before the next one kills the player.")]
    [SerializeField] private int hitsBeforeDeath = 1;

    private int hitCounter;

    private void Awake()
    {
        if (healthScript == null) healthScript = FindAnyObjectByType<HealthScript>();
        if (healthScript == null) Debug.LogWarning("[WireHazard] No HealthScript in the scene, touching the wire does nothing.", this);
        else healthScript.Revived += ResetHits;
    }

    private void OnDestroy()
    {
        if (healthScript != null) healthScript.Revived -= ResetHits;
    }

    // After a respawn the player gets their warning touch again.
    private void ResetHits() => hitCounter = 0;

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag(playerTag)) HitWire();
    }

    private void HitWire()
    {
        if (healthScript == null) return;

        hitCounter++;
        if (hitCounter > hitsBeforeDeath)
        {
            healthScript.Death();
            return;
        }

        if (shockSFX != null) AudioSource.PlayClipAtPoint(shockSFX, transform.position);
        healthScript.Hurt();
    }
}
