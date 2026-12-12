using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Триггер перехода на другую сцену (например, дыра под люком → Level_2).
///
/// Когда игрок наступает в зону:
///   - параллельно запускаются загрузка сцены (LoadSceneAsync, без активации)
///     и затемнение Blackout;
///   - когда ГОТОВО И ТО И ДРУГОЕ — сцена активируется.
///
/// Пока триггер не «взведён» (Arm), он ничего не делает —
/// иначе игрок мог бы провалиться в дыру, пока люк ещё закрыт.
/// </summary>
[RequireComponent(typeof(Collider))]
public class SceneTransitionTrigger : MonoBehaviour
{
    [Header("Scene")]
    [Tooltip("Имя сцены из Build Settings.")]
    [SerializeField] private string _sceneName = "Level_2";

    [Header("Fade")]
    //[Tooltip("Чёрный экран (UI/Canvas/Blackout).")]

    [Header("Trigger")]
    //[Tooltip("Работает сразу со старта. Выключи, если дыру открывает люк (ChestSlide → On Opened → Arm).")]
    [SerializeField] private bool _armedOnStart;
    [Tooltip("Высота зоны срабатывания над дырой (м) — чтобы игрок точно в неё попал.")]
    [SerializeField, Min(0.1f)] private float _triggerHeight = 1.5f;

    private bool _armed;
    private bool _transitioning;


    private void Awake()
    {
        _armed = _armedOnStart;
        SetupTrigger();
    }


    /// <summary>Разрешить переход (вызывается, когда люк открыт).</summary>
    public void Arm()
    {
        _armed = true;
        Debug.Log($"Hole armed: stepping in loads '{_sceneName}'.", this);
    }


    private void OnTriggerEnter(Collider other)
    {
        TryStart(other);
    }

    // Если игрок уже стоял в зоне в момент Arm — сработает на следующем кадре физики.
    private void OnTriggerStay(Collider other)
    {
        TryStart(other);
    }


    private void TryStart(Collider other)
    {
        if (!_armed || _transitioning)
            return;

        if (other.GetComponentInParent<PlayerController>() == null)
            return;

        StartCoroutine(TransitionRoutine());
    }


    // =========================================
    // LOAD + FADE
    // =========================================

    private IEnumerator TransitionRoutine()
    {
        _transitioning = true;

        if (!Application.CanStreamedLevelBeLoaded(_sceneName))
        {
            Debug.LogError(
                $"Scene '{_sceneName}' is missing from Build Settings.",
                this
            );

            _transitioning = false;

            yield break;
        }

        if (SceneLoader.Instance == null)
        {
            Debug.LogError(
                "SceneLoader was not found.",
                this
            );

            _transitioning = false;

            yield break;
        }

        // Блокируем управление.
        InputModeController.Instance?.SetMode(
            InputMode.Locked
        );

        SaveSystem.Instance?.SaveActiveSlot();
        // Запускаем переход на постоянном SceneLoader.
        SceneLoader.Instance.LoadScene(_sceneName);

        yield break;
    }
    
    

    // =========================================
    // TRIGGER SETUP
    // =========================================

    private void SetupTrigger()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;

        // Плоская дыра: растягиваем BoxCollider вверх, чтобы ноги игрока точно вошли в зону.
        if (col is BoxCollider box)
        {
            float scaleY = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y));
            float wantedLocal = _triggerHeight / scaleY;

            if (box.size.y < wantedLocal)
            {
                float bottom = box.center.y - box.size.y * 0.5f;

                Vector3 size = box.size;
                size.y = wantedLocal;
                box.size = size;

                Vector3 center = box.center;
                center.y = bottom + wantedLocal * 0.5f;
                box.center = center;
            }
        }
    }


#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.color = _armed || _armedOnStart ? new Color(0f, 1f, 0.4f, 0.35f) : new Color(1f, 0.5f, 0f, 0.35f);
        Bounds b = col.bounds;
        Gizmos.DrawCube(b.center, b.size);
    }
#endif
}
