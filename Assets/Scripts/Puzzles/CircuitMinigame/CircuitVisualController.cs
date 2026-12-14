using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

/// <summary>
/// Visual feedback for the circuit puzzle: glowing cables when powered, sparks on success, a shock effect on a mistake.
/// </summary>
[NoAutoStaticsCleanup]
public class CircuitVisualController : MonoBehaviour
{
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private const string EmissionKeyword = "_EMISSION";

    [Header("UML Attributes - Materials & Colors")]
    [SerializeField] private List<Material> cableMaterials = new List<Material>();
    [SerializeField] private Color emissionColorActive = Color.cyan;
    [SerializeField] private Color emissionColorInactive = Color.gray;
    [Header("UML Attributes - Particle Effects")]
    [SerializeField] private ParticleSystem sparkParticles;
    [SerializeField] private ParticleSystem shockVFX;

    // The cable materials are shared assets: changing them in Play mode would stick after Play mode ends,
    // so remember how they looked and put that back when this object is destroyed.
    private readonly List<(Material mat, bool emission, Color color)> originals = new List<(Material, bool, Color)>();

    private void Awake()
    {
        foreach (Material mat in cableMaterials)
        {
            if (mat == null) continue;
            Color color = mat.HasProperty(EmissionColorId) ? mat.GetColor(EmissionColorId) : Color.black;
            originals.Add((mat, mat.IsKeywordEnabled(EmissionKeyword), color));
        }
    }

    private void OnDestroy()
    {
        foreach (var (mat, emission, color) in originals)
        {
            if (mat == null) continue;
            if (mat.HasProperty(EmissionColorId)) mat.SetColor(EmissionColorId, color);
            if (emission) mat.EnableKeyword(EmissionKeyword);
            else mat.DisableKeyword(EmissionKeyword);
        }
    }

    public void SetPowerActive(bool active)
    {
        Color targetColor = active ? emissionColorActive : emissionColorInactive;
        foreach (Material mat in cableMaterials)
        {
            if (mat == null) continue;

            // Turn emission on and set its colour.
            mat.EnableKeyword(EmissionKeyword);
            mat.SetColor(EmissionColorId, targetColor);
        }
    }

    public void PlaySparkEffect()
    {
        if (sparkParticles != null) sparkParticles.Play();
    }

    public void PlayElectricShockEffect()
    {
        if (shockVFX != null) shockVFX.Play();
    }
}
