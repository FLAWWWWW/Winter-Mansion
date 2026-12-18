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

    // Кнопкой является вся карточка SAVE SLOT.

    [SerializeField] private Button _slotButton;

    // Удаление остаётся отдельной маленькой кнопкой.

    [SerializeField] private Button _deleteButton;


    private SaveSlotPanel _owner;

    private int _slotIndex;

    private bool _initialized;



    // PUBLIC REFERENCES


    public Button SelectableButton => _slotButton;



    // INITIALIZATION


    public void Initialize(
        SaveSlotPanel owner,
        int slotIndex)
    {
        _owner = owner;

        _slotIndex = slotIndex;


        if (_initialized)
            return;


        if (_slotButton == null)
            _slotButton = GetComponent<Button>();


        if (_slotButton == null)
        {
            Debug.LogError(
                $"SaveSlotView {slotIndex + 1}: " +
                "Slot Button is missing!",
                this
            );

            return;
        }


        // Удаляем старые подписки, если они уже были.

        _slotButton.onClick.RemoveListener(SlotClicked);

        _slotButton.onClick.AddListener(SlotClicked);


        if (_deleteButton != null)
        {
            _deleteButton.onClick.RemoveListener(DeleteClicked);

            _deleteButton.onClick.AddListener(DeleteClicked);
        }


        _initialized = true;
    }



    // REFRESH SLOT


    public void Refresh(SaveGameData data)
    {
        bool hasSave = data != null;


        if (_slotTitleText != null)
        {
            _slotTitleText.text =
                $"SAVE SLOT {_slotIndex + 1}";
        }


        if (hasSave)
        {
            if (_levelText != null)
            {
                _levelText.text =
                    data.levelName;
            }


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
                _statusText.text =
                    "SELECT TO CONTINUE";
            }
        }
        else
        {
            if (_levelText != null)
            {
                _levelText.text =
                    "NEW GAME";
            }


            if (_playTimeText != null)
            {
                _playTimeText.text =
                    "EMPTY PROFILE";
            }


            if (_lastSavedText != null)
            {
                _lastSavedText.text = "";
            }


            if (_statusText != null)
            {
                _statusText.text =
                    "SELECT TO BEGIN A NEW ADVENTURE";
            }
        }


        // Карточка всегда остаётся кликабельной.

        if (_slotButton != null)
        {
            _slotButton.interactable = true;
        }


        // Удаление доступно только для существующего сохранения.

        if (_deleteButton != null)
        {
            _deleteButton.gameObject.SetActive(hasSave);
        }
    }



    // SLOT BUTTON


    private void SlotClicked()
    {
        if (_owner == null)
            return;


        _owner.SelectSlot(_slotIndex);
    }



    // DELETE BUTTON


    private void DeleteClicked()
    {
        if (_owner == null)
            return;


        _owner.RequestDeleteSlot(_slotIndex);
    }



    // FORMATTING


    private string FormatPlayTime(float seconds)
    {
        long totalSeconds = Math.Max(
            0,
            (long)seconds
        );


        long hours = totalSeconds / 3600;

        long minutes = (totalSeconds % 3600) / 60;

        long remainingSeconds = totalSeconds % 60;


        return
            $"{hours:00}:" +
            $"{minutes:00}:" +
            $"{remainingSeconds:00}";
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


            return
                "LAST SAVED: " +
                date.ToString("dd.MM.yyyy HH:mm");
        }
        catch
        {
            return "LAST SAVED: UNKNOWN";
        }
    }
    // CLEANUP
    private void OnDestroy()
    {
        if (_slotButton != null)
            _slotButton.onClick.RemoveListener(SlotClicked);


        if (_deleteButton != null)
            _deleteButton.onClick.RemoveListener(DeleteClicked);
    }
}