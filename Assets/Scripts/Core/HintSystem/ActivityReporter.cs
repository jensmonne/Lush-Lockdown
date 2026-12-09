using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;   // XR Interaction Toolkit 3.x. Delete this line on 2.x if it errors.

/// <summary>
/// Put this on anything the player can grab in a mini game (a ring, a lever, a piece).
/// Grabbing or letting go counts as activity, so the player is not given a hint
/// while they are busy. No changes to the game script are needed.
/// </summary>
[RequireComponent(typeof(XRBaseInteractable))]
public class ActivityReporter : MonoBehaviour
{
    private XRBaseInteractable grab;
    private MiniGame game;

    private void Awake()
    {
        grab = GetComponent<XRBaseInteractable>();
        game = GetComponentInParent<MiniGame>();   // works when the piece sits under the game object
    }

    /// <summary>For pieces spawned elsewhere (for example by a generator): hand them their game.</summary>
    public void SetGame(MiniGame owner) => game = owner;

    private void OnEnable()
    {
        grab.selectEntered.AddListener(OnSelect);
        grab.selectExited.AddListener(OnDeselect);
    }

    private void OnDisable()
    {
        grab.selectEntered.RemoveListener(OnSelect);
        grab.selectExited.RemoveListener(OnDeselect);
    }

    private void OnSelect(SelectEnterEventArgs args) => Report();
    private void OnDeselect(SelectExitEventArgs args) => Report();

    private void Report()
    {
        if (game != null) game.ReportActivity();
    }
}