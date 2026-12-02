using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
// XRI 3.x: also add  using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class SimonButton : MonoBehaviour
{
    [Header("Wiring")]
    [SerializeField] private SimonColour colour;
    [SerializeField] private XRBaseInteractable interactable;
    [SerializeField] private Transform cap;
    [SerializeField] private Renderer glow;
    [SerializeField] private AudioSource sfx;

    [Header("Feel")]
    [SerializeField] private Vector3 pressOffset = new Vector3(0f, -0.015f, 0f); // local space
    [SerializeField] private Color litColour = Color.white;
    [SerializeField] private float litIntensity = 2f;
    [SerializeField] private float pressFlashMs = 250f;

    public event Action<SimonColour> OnPressed;
    public SimonColour Colour => colour;

    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    private Material mat;
    private Vector3 restPosition;
    private Coroutine flashRoutine;

    private void Awake()
    {
        if (interactable == null) interactable = GetComponent<XRBaseInteractable>();
        if (cap == null) cap = transform;                       // quick-test setup: the cube is the cap
        if (glow == null) glow = cap.GetComponent<Renderer>();  // ...and the glow
        restPosition = cap.localPosition;

        if (glow == null)
        {
            Debug.LogError("SimonButton: no Renderer found. Assign 'glow'.", this);
            return;
        }

        mat = glow.material; // instance, so buttons don't share glow
        if (!mat.HasProperty(EmissionId))
        {
            Debug.LogWarning($"SimonButton: material '{mat.name}' has no _EmissionColor. Use a Lit shader.", this);
        }
        mat.EnableKeyword("_EMISSION");
        SetLit(false);
    }

    private void OnEnable()
    {
        if (interactable != null) interactable.selectEntered.AddListener(HandleSelect);
    }

    private void OnDisable()
    {
        if (interactable != null) interactable.selectEntered.RemoveListener(HandleSelect);
    }

    private void OnDestroy()
    {
        if (mat != null) Destroy(mat);
    }

    public void SetInteractable(bool on)
    {
        if (interactable != null) interactable.enabled = on;
    }

    // Light up, push the cap down and play the tone for the given time.
    public void Flash(float ms, bool playSound = true)
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine(ms / 1000f, playSound));
    }

    // Right-click the component header in Play mode -> "Test flash".
    [ContextMenu("Test flash")]
    private void TestFlash()
    {
        Flash(1000f);
    }

    private IEnumerator FlashRoutine(float seconds, bool playSound)
    {
        SetLit(true);
        cap.localPosition = restPosition + pressOffset;
        if (playSound && sfx != null) sfx.Play();

        yield return new WaitForSeconds(seconds);

        SetLit(false);
        cap.localPosition = restPosition;
        flashRoutine = null;
    }

    private void SetLit(bool on)
    {
        if (mat == null) return;
        mat.SetColor(EmissionId, on ? litColour * litIntensity : Color.black);
    }

    private void HandleSelect(SelectEnterEventArgs args)
    {
        OnPressed?.Invoke(colour);
        Flash(pressFlashMs);
    }
}