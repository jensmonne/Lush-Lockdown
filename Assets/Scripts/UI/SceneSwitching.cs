using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneSwitching : MonoBehaviour
{
    [Tooltip("Scene loaded by the Start button. Must be in File > Build Profiles > Scene List.")]
    [SerializeField] private string gameSceneName = "MainGame";

    public void StartGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }
}
