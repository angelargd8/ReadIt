using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneFlowManager : MonoBehaviour
{
    public const string LoadingScene = "Loading";
    [SerializeField, Min(0f)] private float minimumLoadingSeconds = 0.5f;

    private Scene currentContentScene;
    private Scene loading;
    private float visibleUntil;
    public string PreviousContentSceneName { get; private set; }

    public bool CanLoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return false;

        if (sceneName == gameObject.scene.name || sceneName == LoadingScene)
            return false;

        return Application.CanStreamedLevelBeLoaded(LoadingScene)
            && Application.CanStreamedLevelBeLoaded(sceneName);
    }

    public IEnumerator ShowLoading()
    {
        yield return SceneManager.LoadSceneAsync(LoadingScene, LoadSceneMode.Additive);
        loading = SceneManager.GetSceneByName(LoadingScene);
        SceneManager.SetActiveScene(loading);
        visibleUntil = Time.realtimeSinceStartup + minimumLoadingSeconds;
        yield return null;
    }

    public IEnumerator LoadScene(string sceneName)
    {
        Debug.Log($"[SceneFlow] Loading {sceneName}");
        PreviousContentSceneName = currentContentScene.IsValid() ? currentContentScene.name : null;
        if (!loading.IsValid() || !loading.isLoaded)
            yield return ShowLoading();

        if (currentContentScene.IsValid() &&
            currentContentScene.isLoaded)
        {
            yield return SceneManager.UnloadSceneAsync(
                currentContentScene);
        }

        AsyncOperation destination = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        destination.allowSceneActivation = false;
        while (Time.realtimeSinceStartup < visibleUntil)
            yield return null;
        destination.allowSceneActivation = true;
        yield return destination;

        currentContentScene =
            SceneManager.GetSceneByName(sceneName);

        SceneManager.SetActiveScene(
            currentContentScene);
        yield return SceneManager.UnloadSceneAsync(loading);

        Debug.Log($"[SceneFlow] Loaded {sceneName}");
    }

    // Also support playing a content scene directly in the Editor, without Bootstrap.
    public static void LoadStandalone(string sceneName)
    {
        if (FindFirstObjectByType<SceneFlowManager>() != null)
            return;

        Scene previous = SceneManager.GetActiveScene();
        var host = new GameObject(nameof(SceneFlowManager));
        DontDestroyOnLoad(host);
        var flow = host.AddComponent<SceneFlowManager>();
        flow.currentContentScene = previous;
        flow.StartCoroutine(flow.LoadStandaloneAndFinish(sceneName));
    }

    public static bool CanStartStandalone(string sceneName) =>
        FindFirstObjectByType<SceneFlowManager>() == null &&
        Application.CanStreamedLevelBeLoaded(LoadingScene) &&
        Application.CanStreamedLevelBeLoaded(sceneName);

    private IEnumerator LoadStandaloneAndFinish(string sceneName)
    {
        if (CanLoadScene(sceneName))
            yield return LoadScene(sceneName);
        else
            Debug.LogError($"[SceneFlow] Cannot load {LoadingScene} or {sceneName}.");

        Destroy(gameObject);
    }
}
