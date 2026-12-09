using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Адаптивная музыка боя.
/// Два трека одинаковой длины играют одновременно и синхронно.
/// Слышен всегда только один (или плавный переход между ними):
///  - общая тема боя (ход врагов, начало боя)
///  - тема игрока (ход игрока)
/// Переключение — плавное изменение громкости, поэтому музыка не прерывается.
/// Повесь на любой объект сцены, где есть CombatManager.
/// </summary>
public class CombatMusicController : MonoBehaviour
{
    [Header("Треки (одинаковая длина и темп!)")]
    [SerializeField] private AudioClip combatClip;   // общая боевая тема (id 4)
    [SerializeField] private AudioClip playerClip;   // тема игрока (id 5)

    [Header("Звук")]
    [SerializeField] private AudioMixerGroup outputGroup;       // можно оставить пустым
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.8f;
    [SerializeField] private float crossfadeTime = 0.6f;        // переход между темами
    [SerializeField] private float fadeInTime = 0.5f;           // старт боя
    [SerializeField] private float fadeOutTime = 1.5f;          // конец боя

    private AudioSource combatSource;
    private AudioSource playerSource;

    // Текущие "веса" (0..1) и к чему они стремятся
    private float combatWeight, playerWeight, masterWeight;
    private float combatTarget, playerTarget, masterTarget;
    private float combatSpeed, playerSpeed, masterSpeed;

    private bool playing;

    void Awake()
    {
        combatSource = CreateSource(combatClip);
        playerSource = CreateSource(playerClip);
    }

    private AudioSource CreateSource(AudioClip clip)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.playOnAwake = false;
        s.volume = 0f;
        s.spatialBlend = 0f;               // 2D звук
        if (outputGroup != null) s.outputAudioMixerGroup = outputGroup;
        return s;
    }

    void Start()
    {
        CombatManager cm = CombatManager.Instance;
        if (cm == null) return;

        cm.OnCombatStarted += HandleCombatStarted;
        cm.OnCombatEnded += HandleCombatEnded;
        cm.OnTurnStarted += HandleTurnStarted;
    }

    void OnDestroy()
    {
        CombatManager cm = CombatManager.Instance;
        if (cm == null) return;

        cm.OnCombatStarted -= HandleCombatStarted;
        cm.OnCombatEnded -= HandleCombatEnded;
        cm.OnTurnStarted -= HandleTurnStarted;
    }

    // ---------- СОБЫТИЯ БОЯ ----------

    private void HandleCombatStarted(System.Collections.Generic.IReadOnlyList<Combatant> _)
    {
        StartBothTracksInSync();

        // Начинаем всегда с общей темы
        SetTargets(combat: 1f, player: 0f, master: 1f, masterTime: fadeInTime);
        combatWeight = 1f;
        playerWeight = 0f;
    }

    private void HandleTurnStarted(Combatant c)
    {
        if (!playing) return;

        if (c.isPlayer)
            SetTargets(combat: 0f, player: 1f, master: 1f, masterTime: fadeInTime);
        else
            SetTargets(combat: 1f, player: 0f, master: 1f, masterTime: fadeInTime);
    }

    private void HandleCombatEnded()
    {
        // Всё затихает, потом треки останавливаются
        masterTarget = 0f;
        masterSpeed = 1f / Mathf.Max(0.01f, fadeOutTime);
    }

    // ---------- СИНХРОНИЗАЦИЯ ----------

    private void StartBothTracksInSync()
    {
        if (playing) return;
        if (combatClip == null || playerClip == null)
        {
            Debug.LogError("CombatMusicController: не назначены треки.", this);
            return;
        }

        // Запускаем оба в один и тот же момент по аудио-часам
        double startTime = AudioSettings.dspTime + 0.1;
        combatSource.PlayScheduled(startTime);
        playerSource.PlayScheduled(startTime);

        masterWeight = 0f;
        playing = true;
    }

    private void StopBoth()
    {
        combatSource.Stop();
        playerSource.Stop();
        combatSource.volume = 0f;
        playerSource.volume = 0f;
        masterWeight = 0f;
        playing = false;
    }

    // ---------- ГРОМКОСТЬ ----------

    private void SetTargets(float combat, float player, float master, float masterTime)
    {
        combatTarget = combat;
        playerTarget = player;
        masterTarget = master;

        float cross = 1f / Mathf.Max(0.01f, crossfadeTime);
        combatSpeed = cross;
        playerSpeed = cross;
        masterSpeed = 1f / Mathf.Max(0.01f, masterTime);
    }

    void Update()
    {
        if (!playing) return;

        float dt = Time.unscaledDeltaTime;

        combatWeight = Mathf.MoveTowards(combatWeight, combatTarget, combatSpeed * dt);
        playerWeight = Mathf.MoveTowards(playerWeight, playerTarget, playerSpeed * dt);
        masterWeight = Mathf.MoveTowards(masterWeight, masterTarget, masterSpeed * dt);

        float globalMusicVolume = AudioSystem.Instance != null ? AudioSystem.Instance.MusicVolume : 1f;
        
        combatSource.volume = combatWeight * masterWeight * musicVolume * globalMusicVolume;
        playerSource.volume = playerWeight * masterWeight * musicVolume * globalMusicVolume;

        // Бой закончился и музыка полностью затихла
        if (masterTarget <= 0f && masterWeight <= 0f)
            StopBoth();
    }
}