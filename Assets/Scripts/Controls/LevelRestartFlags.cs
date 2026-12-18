using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Флаги, которые переживают перезагрузку сцены при рестарте
/// (из меню паузы или с экрана смерти).
///
/// SkipIntro    — не показывать вступительную катсцену (лестница в Level_2).
/// SkipTutorial — туториал уже пройден, не запускать его снова.
///
/// Флаги действуют только в той же сцене, которую перезапускали:
/// если после рестарта загрузить другой уровень, они игнорируются.
/// Каждый флаг сбрасывает тот, кто его использует.
/// </summary>
public static class LevelRestartFlags
{
    private static string _sceneName;
    private static bool _skipIntro;
    private static bool _skipTutorial;

    public static bool SkipIntro
    {
        get => _skipIntro && IsSameScene();
        set => _skipIntro = value;
    }

    public static bool SkipTutorial
    {
        get => _skipTutorial && IsSameScene();
        set => _skipTutorial = value;
    }

    /// <summary>Вызвать прямо перед SceneManager.LoadScene при рестарте уровня.</summary>
    public static void PrepareRestart()
    {
        DialogueFlags.ClearAll();
        _sceneName = SceneManager.GetActiveScene().name;
        _skipIntro = true;

        // Туториал пропускаем, только если он уже был пройден.
        TutorialController tutorial = Object.FindObjectOfType<TutorialController>(true);
        _skipTutorial = tutorial != null && tutorial.IsCompleted;
    }

    private static bool IsSameScene()
    {
        return !string.IsNullOrEmpty(_sceneName) &&
               SceneManager.GetActiveScene().name == _sceneName;
    }

    // Сброс при запуске Play Mode (на случай выключенного Domain Reload).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        _sceneName = null;
        _skipIntro = false;
        _skipTutorial = false;
    }
}
