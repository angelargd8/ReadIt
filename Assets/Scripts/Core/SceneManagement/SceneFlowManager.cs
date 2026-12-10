using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneFlowManager : MonoBehaviour
{
    private Scene currentContentScene;

    public bool CanLoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return false;

        if (sceneName == gameObject.scene.name)
            return false;

        return Application.CanStreamedLevelBeLoaded(
            sceneName);
    }

    public IEnumerator LoadScene(string sceneName)
    {
        Debug.Log($"[SceneFlow] Loading {sceneName}");

        SceneManager.SetActiveScene(gameObject.scene);

        if (currentContentScene.IsValid() &&
            currentContentScene.isLoaded)
        {
            yield return SceneManager.UnloadSceneAsync(
                currentContentScene);
        }

        yield return SceneManager.LoadSceneAsync(
            sceneName,
            LoadSceneMode.Additive);

        currentContentScene =
            SceneManager.GetSceneByName(sceneName);

        SceneManager.SetActiveScene(
            currentContentScene);

        Debug.Log($"[SceneFlow] Loaded {sceneName}");
    }
}
