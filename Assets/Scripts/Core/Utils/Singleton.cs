using UnityEngine;

/// <summary>
/// Базовый класс для MonoBehaviour-синглтонов (замена Zenject-инъекции).
///
///     public class AudioSystem : Singleton&lt;AudioSystem&gt; { ... }
///     AudioSystem.Instance.PlaySound("click");
///
/// - Экземпляр берётся со сцены (его нужно поставить на сцену вручную).
/// - Второй экземпляр уничтожается с предупреждением.
/// - Persist Between Scenes = DontDestroyOnLoad.
/// - Наследник, которому нужен свой Awake/OnDestroy, переопределяет их и вызывает base.
/// </summary>
public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>
{
    [Header("Singleton")]
    [Tooltip("Не уничтожать при загрузке другой сцены (DontDestroyOnLoad).")]
    [SerializeField] private bool _persistBetweenScenes;

    private static T _instance;

    /// <summary>Текущий экземпляр. Если ещё не зарегистрирован — ищется на сцене.</summary>
    public static T Instance
    {
        get
        {
            if (_instance == null)
                _instance = FindFirstObjectByType<T>();

            return _instance;
        }
    }

    public static bool HasInstance => _instance != null || FindFirstObjectByType<T>() != null;

    protected virtual void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Debug.LogWarning(
                $"[Singleton] Second instance of {typeof(T).Name} on '{name}' destroyed. " +
                $"Existing one: '{_instance.name}'.", this);

            Destroy(gameObject);
            return;
        }

        _instance = (T)this;

        if (_persistBetweenScenes)
        {
            // DontDestroyOnLoad работает только для корневых объектов.
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }
    }

    protected virtual void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    // Сброс при входе в Play Mode (если Domain Reload выключен).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        _instance = null;
    }
}
