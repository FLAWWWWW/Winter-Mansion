using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : Singleton<SceneLoader>
{
    private bool _isLoading;

    public bool IsLoading => _isLoading;


    // =========================================
    // LOAD SCENE
    // =========================================

    public IEnumerator LoadSceneRoutine(
        string sceneName,
        bool fadeOutAfterLoad = true)
    {
        if (_isLoading)
        {
            Debug.LogWarning(
                "SceneLoader: another scene is loading."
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

        bool fadeCompleted = fade == null;

        // Начинаем затемнение.
        if (fade != null)
        {
            fade.FadeToBlack(() =>
            {
                fadeCompleted = true;
            });
        }

        // Загружаем новую сцену.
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

        // Не активируем сцену раньше времени.
        operation.allowSceneActivation = false;

        // Ждём и загрузки, и затемнения.
        while (operation.progress < 0.9f || !fadeCompleted)
        {
            yield return null;
        }

        Time.timeScale = 1f;

        // Активируем сцену.
        operation.allowSceneActivation = true;

        while (!operation.isDone)
        {
            yield return null;
        }

        // Даём новой сцене завершить Awake/OnEnable.
        yield return null;

        // Убираем затемнение, если этого хочет вызывающий код.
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
            $"SceneLoader: loaded '{sceneName}'."
        );
    }


    // Упрощённый вызов из Button OnClick.
    public void LoadScene(string sceneName)
    {
        if (_isLoading)
            return;

        StartCoroutine(
            LoadSceneRoutine(sceneName)
        );
    }
}