using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelCompletion : MonoBehaviour
{
    [SerializeField] private int levelNumber = 1;
    [SerializeField] private string menuScene = "Menu";

    public void CompleteLevelAndReturnToMenu()
    {
        GameProgression.CompleteLevel(levelNumber);

        if (!Application.CanStreamedLevelBeLoaded(menuScene))
        {
            Debug.LogError("La escena del menú '" + menuScene + "' no está incluida en Build Settings.");
            return;
        }

        LoadingScreen.Show();
        SceneManager.LoadScene(menuScene);
    }
}
