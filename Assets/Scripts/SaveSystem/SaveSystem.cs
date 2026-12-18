using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-900)]
public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }

    public const int SlotCount = 3;

    private const float AutoSaveInterval = 20f;


    private int _activeSlotIndex = -1;

    private SaveGameData _activeData;

    private float _autoSaveTimer;

    private bool _pendingPlayerRestore;


    public int ActiveSlotIndex => _activeSlotIndex;

    public SaveGameData ActiveSaveData => _activeData;
    
    public bool IsRestoringPlayer { get; private set; }
    public bool IsPreparingScene { get; private set; }

    // =========================================
    // INITIALIZATION
    // =========================================

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        SceneManager.sceneLoaded += HandleSceneLoaded;

        Directory.CreateDirectory(GetSaveDirectory());

        Debug.Log(
            "SaveSystem initialized. Save folder: " +
            GetSaveDirectory()
        );
    }


    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;

        if (Instance == this)
        {
            Instance = null;
        }
    }


    // =========================================
    // PLAYTIME AND AUTOSAVE
    // =========================================

    private void Update()
    {
        if (_activeData == null)
            return;

        string currentScene =
            SceneManager.GetActiveScene().name;

        // Считаем время только на игровых уровнях.

        if (!IsGameplayScene(currentScene))
            return;

        // Во время паузы время не увеличивается.

        if (Time.timeScale <= 0f)
            return;


        _activeData.playTimeSeconds +=
            Time.unscaledDeltaTime;

        _autoSaveTimer += Time.unscaledDeltaTime;


        if (_autoSaveTimer >= AutoSaveInterval)
        {
            _autoSaveTimer = 0f;

            SaveActiveSlot();
        }
    }


    // =========================================
    // GET SAVE DATA
    // =========================================

    public SaveGameData GetSlotData(int slotIndex)
    {
        if (!IsValidSlot(slotIndex))
            return null;

        return ReadSlot(slotIndex);
    }


    public bool HasSave(int slotIndex)
    {
        return GetSlotData(slotIndex) != null;
    }


    // =========================================
    // CREATE NEW SAVE
    // =========================================

    public bool CreateNewSave(int slotIndex)
    {
        if (!IsValidSlot(slotIndex))
        {
            Debug.LogError("SaveSystem: Invalid slot number.");
            return false;
        }

        // Не разрешаем случайно перезаписывать
        // существующее сохранение.

        if (File.Exists(GetSlotPath(slotIndex)))
        {
            Debug.LogWarning(
                $"Save slot {slotIndex + 1} is already occupied."
            );

            return false;
        }


        _activeSlotIndex = slotIndex;

        _activeData = new SaveGameData
        {
            slotIndex = slotIndex,

            sceneName = "Level_1",

            levelName = GetLevelDisplayName("Level_1"),

            playTimeSeconds = 0f,

            lastSavedDate = DateTime.UtcNow.Ticks,

            hasPlayerPosition = false,

            playerPosition = Vector3.zero,

            playerRotation = Quaternion.identity
        };


        _pendingPlayerRestore = false;
        IsPreparingScene = false;
        IsRestoringPlayer = false;

        _autoSaveTimer = 0f;


        WriteSlot(_activeData);

        Debug.Log(
            $"New save created in slot {slotIndex + 1}."
        );

        return true;
    }


    // =========================================
    // SELECT EXISTING SAVE
    // =========================================

    public bool SelectSaveSlot(int slotIndex)
    {
        if (!IsValidSlot(slotIndex))
            return false;


        SaveGameData data = ReadSlot(slotIndex);

        if (data == null)
        {
            Debug.LogWarning(
                $"Save slot {slotIndex + 1} is empty."
            );

            return false;
        }


        _activeSlotIndex = slotIndex;

        _activeData = data;

        _pendingPlayerRestore = data.hasPlayerPosition;
        IsPreparingScene = false;
        IsRestoringPlayer = false;

        _autoSaveTimer = 0f;


        Debug.Log(
            $"Selected save slot {slotIndex + 1}."
        );

        return true;
    }


    // =========================================
    // MOST RECENT SAVE
    // =========================================

    public int GetMostRecentSlotIndex()
    {
        int mostRecentSlot = -1;

        long newestTime = 0;


        for (int i = 0; i < SlotCount; i++)
        {
            SaveGameData data = ReadSlot(i);

            if (data == null)
                continue;


            if (data.lastSavedDate > newestTime)
            {
                newestTime = data.lastSavedDate;

                mostRecentSlot = i;
            }
        }


        return mostRecentSlot;
    }


    // =========================================
    // DELETE SAVE
    // =========================================

    public bool DeleteSave(int slotIndex)
    {
        if (!IsValidSlot(slotIndex))
            return false;


        string path = GetSlotPath(slotIndex);

        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }


            if (_activeSlotIndex == slotIndex)
            {
                _activeSlotIndex = -1;

                _activeData = null;

                _pendingPlayerRestore = false;
            }


            Debug.Log(
                $"Save slot {slotIndex + 1} deleted."
            );

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "SaveSystem: Failed to delete save. " +
                exception.Message
            );

            return false;
        }
    }


    // =========================================
    // SAVE ACTIVE SLOT
    // =========================================

    public void SaveActiveSlot()
    {
        if (_activeData == null || _activeSlotIndex < 0)
            return;


        string sceneName =
            SceneManager.GetActiveScene().name;


        if (IsGameplayScene(sceneName))
        {
            _activeData.sceneName = sceneName;

            _activeData.levelName =
                GetLevelDisplayName(sceneName);


            PlayerController player =
                FindObjectOfType<PlayerController>();


            if (player != null)
            {
                Rigidbody playerBody =
                    player.GetComponent<Rigidbody>();

                if (playerBody != null)
                {
                    _activeData.playerPosition =
                        playerBody.position;

                    _activeData.playerRotation =
                        playerBody.rotation;
                }
                else
                {
                    _activeData.playerPosition =
                        player.transform.position;

                    _activeData.playerRotation =
                        player.transform.rotation;
                }

                _activeData.hasPlayerPosition = true;
            }
        }


        _activeData.lastSavedDate =
            DateTime.UtcNow.Ticks;


        WriteSlot(_activeData);
    }


    // =========================================
    // SCENE LOADING
    // =========================================

    private void HandleSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        if (_activeData == null)
            return;

        if (!IsGameplayScene(scene.name))
            return;
        IsPreparingScene = true;
        if (_pendingPlayerRestore)
        {
            IsRestoringPlayer = true;
            StartCoroutine(
                RestorePlayerAfterLoad(scene.name)
            );
        }
        else
        {
            IsRestoringPlayer = false;

            StartCoroutine(
                CaptureNewScene(scene.name)
            );
        }
    }


    // =========================================
    // RESTORE PLAYER
    // =========================================

    private IEnumerator RestorePlayerAfterLoad(
        string sceneName)
    {
        PlayerController player = null;


        // Ждём появления игрока и завершения Start.

        for (int i = 0; i < 10; i++)
        {
            yield return null;

            player = FindObjectOfType<PlayerController>();

            if (player != null)
                break;
        }


        if (player == null)
        {
            Debug.LogError(
                "SaveSystem: Player was not found after loading."
            );

            _pendingPlayerRestore = false;

            IsRestoringPlayer = false;

            IsPreparingScene = false;

            yield break;
        }


        // Дополнительно ждём физический кадр.

        yield return new WaitForFixedUpdate();


        Rigidbody playerBody =
            player.GetComponent<Rigidbody>();


        if (playerBody != null)
        {
            playerBody.position =
                _activeData.playerPosition;

            playerBody.rotation =
                _activeData.playerRotation;
        }


        player.transform.SetPositionAndRotation(
            _activeData.playerPosition,
            _activeData.playerRotation
        );


        Debug.Log(
            "Player position restored from save."
        );


        _pendingPlayerRestore = false;
        
        SaveActiveSlot();

        IsRestoringPlayer = false;
        IsPreparingScene = false;
    }


    // =========================================
    // CAPTURE NEW LEVEL
    // =========================================

    private IEnumerator CaptureNewScene(string sceneName)
    {
        // Ждём создания игрока и инициализации сцены.

        PlayerController player = null;


        for (int i = 0; i < 20; i++)
        {
            yield return null;

            player = FindObjectOfType<PlayerController>();

            if (player != null)
                break;
        }


        // Ждём физический кадр.

        yield return new WaitForFixedUpdate();


        if (_activeData == null)
        {
            IsPreparingScene = false;
            yield break;
        }


        _activeData.sceneName = sceneName;

        _activeData.levelName =
            GetLevelDisplayName(sceneName);


        _activeData.hasPlayerPosition = false;


        if (player != null)
        {
            _activeData.playerPosition =
                player.transform.position;

            _activeData.playerRotation =
                player.transform.rotation;

            _activeData.hasPlayerPosition = true;
        }
        else
        {
            Debug.LogWarning(
                "[SaveSystem] Player wasn't found during new scene capture."
            );
        }


        // Записываем новые данные.

        SaveActiveSlot();


        // Сцена теперь подготовлена.

        IsPreparingScene = false;
    }


    // =========================================
    // APPLICATION EVENTS
    // =========================================

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            SaveActiveSlot();
        }
    }


    private void OnApplicationQuit()
    {
        SaveActiveSlot();
    }


    // =========================================
    // FILE OPERATIONS
    // =========================================

    private void WriteSlot(SaveGameData data)
    {
        if (data == null)
            return;


        try
        {
            Directory.CreateDirectory(GetSaveDirectory());

            string json = JsonUtility.ToJson(data, true);

            string path = GetSlotPath(data.slotIndex);

            string temporaryPath = path + ".tmp";


            File.WriteAllText(temporaryPath, json);


            if (File.Exists(path))
            {
                File.Delete(path);
            }


            File.Move(temporaryPath, path);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "SaveSystem: Failed to write save. " +
                exception.Message
            );
        }
    }


    private SaveGameData ReadSlot(int slotIndex)
    {
        if (!IsValidSlot(slotIndex))
            return null;


        string path = GetSlotPath(slotIndex);

        if (!File.Exists(path))
            return null;


        try
        {
            string json = File.ReadAllText(path);

            SaveGameData data =
                JsonUtility.FromJson<SaveGameData>(json);


            if (data == null || string.IsNullOrEmpty(data.sceneName))
                return null;


            return data;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"SaveSystem: Could not read slot {slotIndex + 1}. " +
                exception.Message
            );

            return null;
        }
    }


    // =========================================
    // PATHS
    // =========================================

    private string GetSaveDirectory()
    {
        return Path.Combine(
            Application.persistentDataPath,
            "WinterMansionSaves"
        );
    }


    private string GetSlotPath(int slotIndex)
    {
        return Path.Combine(
            GetSaveDirectory(),
            $"slot_{slotIndex + 1}.json"
        );
    }


    // =========================================
    // HELPERS
    // =========================================

    private bool IsValidSlot(int slotIndex)
    {
        return slotIndex >= 0 && slotIndex < SlotCount;
    }


    private bool IsGameplayScene(string sceneName)
    {
        return sceneName == "Level_1" ||
               sceneName == "Level_2";
    }


    private string GetLevelDisplayName(string sceneName)
    {
        switch (sceneName)
        {
            case "Level_1":
                return "Level 1";

            case "Level_2":
                return "Level 2";

            default:
                return sceneName;
        }
    }
}