using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SaveSlotView : MonoBehaviour
{
    [Header("Texts")]

    [SerializeField] private TMP_Text _slotTitleText;
    [SerializeField] private TMP_Text _levelText;
    [SerializeField] private TMP_Text _playTimeText;
    [SerializeField] private TMP_Text _lastSavedText;
    [SerializeField] private TMP_Text _statusText;


    [Header("Buttons")]

    [SerializeField] private Button _loadButton;
    [SerializeField] private Button _newGameButton;
    [SerializeField] private Button _deleteButton;


    private SaveSlotPanel _owner;

    private int _slotIndex;

    private bool _listenersAdded;


    public Button FirstAvailableButton
    {
        get
        {
            if (_newGameButton != null &&
                _newGameButton.gameObject.activeInHierarchy)
                return _newGameButton;

            if (_loadButton != null &&
                _loadButton.gameObject.activeInHierarchy)
                return _loadButton;

            if (_deleteButton != null &&
                _deleteButton.gameObject.activeInHierarchy)
                return _deleteButton;

            return null;
        }
    }


    // =========================================
    // INITIALIZE
    // =========================================

    public void Initialize(SaveSlotPanel owner, int slotIndex)
    {
        _owner = owner;

        _slotIndex = slotIndex;

        if (_listenersAdded)
            return;


        if (_loadButton != null)
            _loadButton.onClick.AddListener(LoadClicked);

        if (_newGameButton != null)
            _newGameButton.onClick.AddListener(NewGameClicked);

        if (_deleteButton != null)
            _deleteButton.onClick.AddListener(DeleteClicked);


        _listenersAdded = true;
    }


    // =========================================
    // REFRESH
    // =========================================

    public void Refresh(SaveGameData data, bool newGameMode)
    {
        bool hasSave = data != null;


        if (_slotTitleText != null)
            _slotTitleText.text = $"SAVE SLOT {_slotIndex + 1}";


        if (hasSave)
        {
            if (_levelText != null)
                _levelText.text = data.levelName;


            if (_playTimeText != null)
            {
                _playTimeText.text =
                    "PLAY TIME: " +
                    FormatPlayTime(data.playTimeSeconds);
            }


            if (_lastSavedText != null)
            {
                _lastSavedText.text =
                    FormatSaveDate(data.lastSavedDate);
            }


            if (_statusText != null)
            {
                _statusText.text = newGameMode
                    ? "SLOT OCCUPIED"
                    : "SAVE DATA AVAILABLE";
            }
        }
        else
        {
            if (_levelText != null)
                _levelText.text = "EMPTY SLOT";

            if (_playTimeText != null)
                _playTimeText.text = "PLAY TIME: --:--:--";

            if (_lastSavedText != null)
                _lastSavedText.text = "";

            if (_statusText != null)
            {
                _statusText.text = newGameMode
                    ? "AVAILABLE FOR A NEW GAME"
                    : "NO SAVE DATA";
            }
        }


        // Загружать можно только существующее
        // сохранение в режиме Load Game.

        if (_loadButton != null)
        {
            _loadButton.gameObject.SetActive(
                hasSave && !newGameMode
            );
        }


        // Новая игра доступна только
        // для пустой ячейки в режиме New Game.

        if (_newGameButton != null)
        {
            _newGameButton.gameObject.SetActive(
                !hasSave && newGameMode
            );
        }


        // Удаление доступно для занятой ячейки.

        if (_deleteButton != null)
        {
            _deleteButton.gameObject.SetActive(hasSave);
        }
    }


    // =========================================
    // BUTTON EVENTS
    // =========================================

    private void LoadClicked()
    {
        _owner?.LoadSlot(_slotIndex);
    }


    private void NewGameClicked()
    {
        _owner?.CreateNewGame(_slotIndex);
    }


    private void DeleteClicked()
    {
        _owner?.RequestDeleteSlot(_slotIndex);
    }


    // =========================================
    // FORMATTING
    // =========================================

    private string FormatPlayTime(float seconds)
    {
        long totalSeconds = Math.Max(
            0,
            (long)seconds
        );

        long hours = totalSeconds / 3600;

        long minutes = (totalSeconds % 3600) / 60;

        long remainingSeconds = totalSeconds % 60;


        return $"{hours:00}:{minutes:00}:{remainingSeconds:00}";
    }


    private string FormatSaveDate(long ticks)
    {
        if (ticks <= 0)
            return "NOT SAVED YET";


        try
        {
            DateTime date = new DateTime(
                ticks,
                DateTimeKind.Utc
            ).ToLocalTime();


            return "LAST SAVED: " +
                   date.ToString("dd.MM.yyyy HH:mm");
        }
        catch
        {
            return "LAST SAVED: UNKNOWN";
        }
    }
}