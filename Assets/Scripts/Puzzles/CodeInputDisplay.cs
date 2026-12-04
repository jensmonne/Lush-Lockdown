using UnityEngine;
using TMPro;

public class CodeInputDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI inputText;

    [SerializeField] private CodeButtonManager codeButtonManager;

    [Tooltip("Shown while the puzzle sequence hasn't reached the keypad yet.")]
    [SerializeField] private string lockedText = "LOCKED";

    void Update()
    {
        inputText.text = codeButtonManager.IsLocked ? lockedText : codeButtonManager.currentInput;
    }
}
