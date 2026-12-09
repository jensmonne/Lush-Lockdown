using UnityEngine;

public class CreditsButton : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private GameObject creditsButton;
    [SerializeField] private GameObject startButton;
    [SerializeField] private GameObject ReturnButton;

    [Header("Text")]
    [SerializeField] private GameObject DevText;
    [SerializeField] private GameObject ArtText;

    private void Awake()
    {
        PressReturn();
    }

    public void PressCredits() => ShowCredits(true);

    public void PressReturn() => ShowCredits(false);

    // Credits and the menu buttons are never visible at the same time.
    private void ShowCredits(bool show)
    {
        creditsButton.SetActive(!show);
        startButton.SetActive(!show);

        ReturnButton.SetActive(show);
        DevText.SetActive(show);
        ArtText.SetActive(show);
    }
}
