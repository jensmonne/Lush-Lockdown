using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class CodeButtonManager : MonoBehaviour
{
    [Header("Code Settings")]
    [SerializeField] private CodeCrackerScript codeCrackerScript;
    public string currentInput = "";
    [SerializeField] private MonitorAudio monitorAudio;

    [Header("Events")]
    public UnityEvent OnCodeCorrect;
    public UnityEvent OnCodeWrong;

    /// True while the puzzle sequence hasn't reached the code cracker yet.
    public bool IsLocked => codeCrackerScript != null && codeCrackerScript.IsLocked;

    [Tooltip("Hook up child buttons named 0-9, Enter and Backspace in code when they have no OnClick set in the Inspector.")]
    [SerializeField] private bool autoWireButtons = true;

    private void Awake()
    {
        if (codeCrackerScript == null) codeCrackerScript = FindAnyObjectByType<CodeCrackerScript>();
        if (codeCrackerScript == null) Debug.LogError("CodeButtonManager: no CodeCrackerScript in the scene.", this);

        if (monitorAudio == null) monitorAudio = GetComponentInParent<MonitorAudio>();

        if (autoWireButtons) WireButtons();
    }

    private void WireButtons()
    {
        foreach (Button btn in GetComponentsInChildren<Button>(true))
        {
            if (btn.onClick.GetPersistentEventCount() > 0) continue; // wired in the Inspector

            string buttonName = btn.name.Trim();
            if (buttonName.Length == 1 && char.IsDigit(buttonName[0]))
                btn.onClick.AddListener(() => PressNumber(buttonName));
            else if (buttonName == "Enter")
                btn.onClick.AddListener(EnterInput);
            else if (buttonName == "Backspace")
                btn.onClick.AddListener(BackspaceInput);
        }
    }

    public void PressNumber(string digit)
    {
        if (codeCrackerScript == null || !codeCrackerScript.AcceptsInput) return;
        if (currentInput.Length >= 4) return;

        if (monitorAudio != null) monitorAudio.PressSound();
        currentInput += digit;
        Debug.Log("Current Input: " + currentInput);
    }

    public void EnterInput()
    {
        if (codeCrackerScript == null || !codeCrackerScript.AcceptsInput) return;

        {
            if (currentInput == codeCrackerScript.Code.ToString("D4"))
            {
                Debug.Log("Access Granted!");
                // Nothing wired in the Inspector (e.g. the Monitor prefab): do the default reaction.
                if (OnCodeCorrect.GetPersistentEventCount() == 0)
                {
                    if (monitorAudio != null) monitorAudio.CorrectSound();
                    codeCrackerScript.CodeCracked();
                }
                OnCodeCorrect.Invoke();
                Button[] btns = gameObject.GetComponentsInChildren<Button>();
                foreach (Button btn in btns)
                    btn.enabled = false;
            }
            else
            {
                Debug.Log("Wrong Code! Resetting...");
                if (OnCodeWrong.GetPersistentEventCount() == 0 && monitorAudio != null) monitorAudio.WrongSound();
                PlayerHaptics.Error();
                OnCodeWrong.Invoke();
                ResetInput();
            }
        }
    }

    public void ResetInput()
    {
        currentInput = "";
    }

    public void BackspaceInput()
    {
        if (codeCrackerScript != null && !codeCrackerScript.AcceptsInput) return;

        if (currentInput.Length >= 1)
        {
            if (monitorAudio != null) monitorAudio.PressSound();
            currentInput = currentInput.Substring(0, currentInput.Length - 1);
            Debug.Log("Current Input: " + currentInput);
        }
    }
}