using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class PokeCapFollower : MonoBehaviour
{
    [Header("Wiring")]
    [SerializeField] private XRBaseInteractable interactable;
    [SerializeField] private Transform cap;

    [Header("Feel")]
    [Tooltip("Height of the cap's top surface above its pivot, in the cap parent's local units.")]
    [SerializeField] private float capTopOffset = 0.01f;
    [Tooltip("How far the cap can be pushed down, in the cap parent's local units.")]
    [SerializeField] private float maxDepth = 0.04f;
    [Tooltip("How fast the cap springs back up when released.")]
    [SerializeField] private float returnSpeed = 0.3f;

    private Vector3 restLocal;

    private void Awake()
    {
        if (interactable == null) interactable = GetComponent<XRBaseInteractable>();
        if (cap == null)
        {
            Debug.LogError("PokeCapFollower: assign the 'cap' child.", this);
            enabled = false;
            return;
        }
        restLocal = cap.localPosition;
    }

    private void OnDisable()
    {
        if (cap != null) cap.localPosition = restLocal;
    }

    private void Update()
    {
        float targetY = restLocal.y - GetPressDepth();
        Vector3 p = cap.localPosition;
        // Follow the finger down instantly, ease back up when it lets go.
        p.y = targetY < p.y ? targetY : Mathf.MoveTowards(p.y, targetY, returnSpeed * Time.deltaTime);
        p.x = restLocal.x;
        p.z = restLocal.z;
        cap.localPosition = p;
    }

    // How far below the cap's resting top surface the deepest poking fingertip is, clamped to [0, maxDepth].
    private float GetPressDepth()
    {
        if (interactable == null || !interactable.isHovered) return 0f;

        Transform space = cap.parent;
        float capTopY = restLocal.y + capTopOffset;
        float depth = 0f;

        foreach (var hovering in interactable.interactorsHovering)
        {
            if (hovering is not XRPokeInteractor poke) continue;

            Vector3 tip = poke.attachTransform.position;
            float tipY = space != null ? space.InverseTransformPoint(tip).y : tip.y;
            depth = Mathf.Max(depth, capTopY - tipY);
        }

        return Mathf.Clamp(depth, 0f, maxDepth);
    }
}
