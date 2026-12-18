using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : Singleton<SceneLoader>
{
    private bool _isLoading;

    public bool IsLoading => _isLoading;
    
    public IEnumerator LoadSceneRoutine(
        string sceneName,
        bool fadeOutAfterLoad = true)
    {
        if (_isLoading)
        {
            Debug.LogWarning(
                "SceneLoader: another scene is loading.",
                this
            );

            yield break;
        }


        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                $"SceneLoader: scene '{sceneName}' " +
                "is missing from Build Settings.",
                this
            );

            yield break;
        }


        _isLoading = true;


        ScreenFade fade = ScreenFade.Instance;


        // =====================================
        // 1. FADE TO BLACK
        // =====================================

        if (fade != null)
        {
            bool fadeCompleted = false;


            fade.FadeToBlack(() =>
            {
                fadeCompleted = true;
            });


            while (!fadeCompleted)
            {
                yield return null;
            }


            // Обязательно показываем полностью чёрный кадр
            // ДО активации новой сцены.

            yield return new WaitForEndOfFrame();
        }
        else
        {
            Debug.LogError(
                "SceneLoader: ScreenFade service not found! " +
                "Scene loading was cancelled to prevent visual flash.",
                this
            );

            _isLoading = false;

            yield break;
        }


        // =====================================
        // 2. START LOADING
        // =====================================

        AsyncOperation operation =
            SceneManager.LoadSceneAsync(sceneName);


        if (operation == null)
        {
            Debug.LogError(
                "SceneLoader: failed to start scene loading.",
                this
            );

            _isLoading = false;
            yield break;
        }


        // Сначала загружаем сцену,
        // но не показываем её.

        operation.allowSceneActivation = false;


        // Ждём полной готовности к активации.

        while (operation.progress < 0.9f)
        {
            yield return null;
        }


        // Восстанавливаем обычное время.

        Time.timeScale = 1f;


        // =====================================
        // 3. ACTIVATE SCENE
        // =====================================

        operation.allowSceneActivation = true;


        while (!operation.isDone)
        {
            yield return null;
        }


        // =====================================
        // 4. SCENE INITIALIZATION
        // =====================================

        // Даём Unity завершить Awake / OnEnable / Start.

        yield return null;

        yield return new WaitForEndOfFrame();

        yield return null;

        yield return new WaitForEndOfFrame();


        // Всё это время экран остаётся чёрным.


        // =====================================
        // 5. FADE OUT
        // =====================================

        if (fadeOutAfterLoad && fade != null)
        {
            bool fadeOutCompleted = false;


            fade.FadeOut(() =>
            {
                fadeOutCompleted = true;
            });


            while (!fadeOutCompleted)
            {
                yield return null;
            }
        }


        _isLoading = false;


        Debug.Log(
            $"SceneLoader: loaded '{sceneName}'.",
            this
        );
    }


    // =========================================
    // SIMPLE LOAD
    // =========================================

    public void LoadScene(string sceneName)
    {
        if (_isLoading)
            return;


        StartCoroutine(
            LoadSceneRoutine(sceneName)
        );
    }
}