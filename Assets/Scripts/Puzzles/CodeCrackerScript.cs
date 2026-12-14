using UnityEngine;

public class CodeCrackerScript : MonoBehaviour
{
    [SerializeField] private GameObject codeCanvas;
    [Tooltip("Only used when this code cracker is NOT in a puzzle sequence. In the sequence, " +
             "the PuzzleSequenceManager opens the vault when every puzzle is solved (its On Complete).")]
    [SerializeField] private VaultDoor vaultDoor;
    [Tooltip("Optional. Links this code cracker to the PuzzleSequenceManager. Found on this GameObject if left empty.")]
    [SerializeField] private Puzzle puzzle;
    public int Code;

    public bool AcceptsInput => puzzle == null || (puzzle.IsUnlocked && !puzzle.IsSolved);
    public bool IsLocked => puzzle != null && !puzzle.IsUnlocked;

    private void Awake()
    {
        if (puzzle == null) puzzle = GetComponent<Puzzle>();
        if (vaultDoor == null) vaultDoor = FindAnyObjectByType<VaultDoor>();

        GenerateRandomCode();
    }

    public int GenerateRandomCode()
    {
        Code = UnityEngine.Random.Range(0, 10000);
        Debug.Log($"[CodeCrackerScript] Vault code: {Code:D4}", this);
        return Code;

    }

    public void CodeCracked()
    {
        if (puzzle == null)
        {
            OpenVault();
            return;
        }

        puzzle.Complete();
    }

    private void OpenVault()
    {
        if (vaultDoor != null) vaultDoor.OpenVault();
        else Debug.LogWarning("[CodeCrackerScript] No VaultDoor assigned, nothing to open.", this);
    }
}