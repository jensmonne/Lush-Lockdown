using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneSwitching : MonoBehaviour
{
    [Tooltip("Scene loaded by the Start button. Must be in File > Build Profiles > Scene List.")]
    [SerializeField] private string gameSceneName = "MainGame";

    // In MainGame the menu is part of the room: Start begins the game in place.
    // In a separate menu scene it loads the game scene.
    public void StartGame()
    {
        if (GameLoop.Current != null) GameLoop.Current.StartGame();
        else SceneManager.LoadScene(gameSceneName);
    }
}
