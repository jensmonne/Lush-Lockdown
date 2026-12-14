using System.Collections;
using Unity.Scripting.LifecycleManagement;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// The game loop of the escape room:
///   Start   - fade in from black and start the clock (counts up, no time limit).
///   Play    - every solved puzzle is a checkpoint: where the player stood (or the puzzle's Respawn Point).
///   Death   - blackout, fade, respawn at the last checkpoint with all puzzle progress kept. The clock keeps
///             running, so dying costs time but never resets the room.
///   Win     - when the PuzzleSequenceManager completes (the vault opens): show the escape time,
///             then fade out and go back to the main menu.
/// Put one in the scene (Systems). Everything it needs is found automatically.
/// </summary>
[AutoStaticsCleanup]
public partial class GameLoop : MonoBehaviour
{
    public enum State { Playing, Respawning, Won }

    [Header("Links (found automatically if empty)")]
    [SerializeField] private PuzzleSequenceManager puzzleSequence;
    [SerializeField] private XROrigin player;
    [Tooltip("Optional: without a HealthScript the player can't die, so there are no respawns.")]
    [SerializeField] private HealthScript health;

    [Header("Win")]
    [SerializeField] private string menuSceneName = "MainMenu";
    [Tooltip("Seconds between the last puzzle being solved and the win message, so the vault can swing open.")]
    [SerializeField] private float winMessageDelay = 3f;
    [Tooltip("How long the win message stays up before going back to the menu.")]
    [SerializeField] private float winMessageSeconds = 5f;

    [Header("Death & respawn")]
    [Tooltip("Seconds of death blackout before the respawn fade starts.")]
    [SerializeField] private float deathPause = 2f;

    [Header("Fades")]
    [SerializeField] private float fadeSeconds = 1f;

    [Header("Events")]
    public UnityEvent onWin;
    public UnityEvent onRespawn;

    private ScreenFader fader;
    private float startTime;
    private float endTime = -1f;
    private Vector3 checkpointFloor;
    private Vector3 checkpointForward;

    public State CurrentState { get; private set; } = State.Playing;
    public float ElapsedSeconds => (endTime >= 0f ? endTime : Time.time) - startTime;

    private static GameLoop current;
    /// <summary>The GameLoop of the running scene, or null.</summary>
    public static GameLoop Current => current;

    private void Awake()
    {
        current = this;
        if (puzzleSequence == null) puzzleSequence = FindAnyObjectByType<PuzzleSequenceManager>();
        if (player == null) player = FindAnyObjectByType<XROrigin>();
        if (health == null) health = FindAnyObjectByType<HealthScript>();

        if (puzzleSequence == null) Debug.LogWarning("[GameLoop] No PuzzleSequenceManager, the game can't be won.", this);
        if (player == null) Debug.LogWarning("[GameLoop] No XR Origin, respawning won't move the player.", this);
    }

    private void OnEnable()
    {
        if (puzzleSequence != null)
        {
            puzzleSequence.onComplete.AddListener(Win);
            puzzleSequence.onPuzzleSolved.AddListener(SaveCheckpoint);
        }
        if (health != null) health.Died += OnPlayerDied;
    }

    private void OnDisable()
    {
        if (puzzleSequence != null)
        {
            puzzleSequence.onComplete.RemoveListener(Win);
            puzzleSequence.onPuzzleSolved.RemoveListener(SaveCheckpoint);
        }
        if (health != null) health.Died -= OnPlayerDied;
        if (current == this) current = null;
    }

    private IEnumerator Start()
    {
        Camera cam = player != null && player.Camera != null ? player.Camera : Camera.main;
        if (cam != null)
        {
            fader = ScreenFader.Create(cam);
            fader.SetBlack(true);
        }

        // Wait a frame so head tracking has put the camera where the player really is.
        yield return null;
        SaveCheckpointHere();
        startTime = Time.time;

        if (fader != null) yield return fader.Fade(false, fadeSeconds);
    }

    // ---------- Checkpoints ----------

    private void SaveCheckpoint(Puzzle solved)
    {
        if (solved != null && solved.RespawnPoint != null)
        {
            checkpointFloor = solved.RespawnPoint.position;
            checkpointForward = solved.RespawnPoint.forward;
        }
        else
        {
            SaveCheckpointHere();
        }
        Debug.Log($"[GameLoop] Checkpoint saved after '{(solved != null ? solved.PuzzleName : "?")}' at {checkpointFloor}.", this);
    }

    // The spot on the floor under the player's head, facing where they look.
    private void SaveCheckpointHere()
    {
        if (player == null || player.Camera == null) return;

        Transform head = player.Camera.transform;
        checkpointFloor = new Vector3(head.position.x, player.transform.position.y, head.position.z);
        checkpointForward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (checkpointForward.sqrMagnitude < 0.001f) checkpointForward = player.transform.forward;
    }

    // ---------- Death ----------

    private void OnPlayerDied()
    {
        if (CurrentState != State.Playing) return;
        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        CurrentState = State.Respawning;
        yield return new WaitForSeconds(deathPause);           // the HealthScript's blackout plays

        if (fader != null) yield return fader.Fade(true, fadeSeconds);

        MovePlayerToCheckpoint();
        if (health != null) health.Revive();
        Debug.Log($"[GameLoop] Player respawned at the last checkpoint ({FormatTime(ElapsedSeconds)}).", this);
        onRespawn.Invoke();

        CurrentState = State.Playing;
        if (fader != null) yield return fader.Fade(false, fadeSeconds);
    }

    private void MovePlayerToCheckpoint()
    {
        if (player == null) return;

        // The CharacterController would undo a direct move, so switch it off while teleporting.
        var controller = player.GetComponent<CharacterController>();
        bool controllerWasOn = controller != null && controller.enabled;
        if (controllerWasOn) controller.enabled = false;

        player.MatchOriginUpCameraForward(Vector3.up, checkpointForward);
        player.MoveCameraToWorldLocation(checkpointFloor + Vector3.up * player.CameraInOriginSpaceHeight);

        if (controllerWasOn) controller.enabled = true;
    }

    // ---------- Win ----------

    public void Win()
    {
        if (CurrentState == State.Won) return;
        StopAllCoroutines();   // a respawn can't interrupt the ending
        CurrentState = State.Won;
        endTime = Time.time;
        Debug.Log($"[GameLoop] Player escaped in {FormatTime(ElapsedSeconds)}.", this);
        onWin.Invoke();
        StartCoroutine(WinRoutine());
    }

    private IEnumerator WinRoutine()
    {
        yield return new WaitForSeconds(winMessageDelay);

        if (fader != null)
        {
            fader.ShowMessage($"You escaped!\n<size=70%>Time: {FormatTime(ElapsedSeconds)}</size>");
            yield return new WaitForSeconds(winMessageSeconds);
            yield return fader.Fade(true, fadeSeconds);
        }

        SceneManager.LoadScene(menuSceneName);
    }

    /// <summary>Seconds as m:ss, or h:mm:ss past an hour.</summary>
    public static string FormatTime(float seconds)
    {
        var t = System.TimeSpan.FromSeconds(Mathf.Max(0f, seconds));
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes}:{t.Seconds:00}";
    }
}
