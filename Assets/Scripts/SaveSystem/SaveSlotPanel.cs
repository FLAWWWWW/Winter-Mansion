using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SaveSlotPanel : MonoBehaviour
{
    [Header("Main Panel")]

    [SerializeField] private GameObject _pageRoot;

    [SerializeField] private TMP_Text _headerText;

    [SerializeField] private SaveSlotView[] _slotViews;


    [Header("Navigation")]

    [SerializeField] private Button _backButton;


    [Header("Delete Confirmation")]

    [SerializeField] private GameObject _deleteConfirmationRoot;

    [SerializeField] private TMP_Text _deleteConfirmationText;

    [SerializeField] private Button _confirmDeleteButton;

    [SerializeField] private Button _cancelDeleteButton;


    [Header("Menu Controller")]

    [SerializeField] private WinterMansionMenuController _menuController;


    private int _pendingDeleteSlot = -1;

    private bool _initialized;


    public bool IsVisible =>
        _pageRoot != null &&
        _pageRoot.activeSelf;



    // INITIALIZATION


    private bool Initialize()
    {
        if (_initialized)
            return true;


        if (_pageRoot == null)
            _pageRoot = gameObject;


        if (_slotViews == null ||
            _slotViews.Length != SaveSystem.SlotCount)
        {
            Debug.LogError(
                "SaveSlotPanel: Exactly 3 slots are required.",
                this
            );

            return false;
        }


        for (int i = 0; i < _slotViews.Length; i++)
        {
            if (_slotViews[i] == null)
            {
                Debug.LogError(
                    $"SaveSlotPanel: Slot {i + 1} is missing.",
                    this
                );

                return false;
            }


            _slotViews[i].Initialize(this, i);
        }


        if (_backButton != null)
        {
            _backButton.onClick.RemoveListener(Close);

            _backButton.onClick.AddListener(Close);
        }


        if (_confirmDeleteButton != null)
        {
            _confirmDeleteButton.onClick.RemoveListener(ConfirmDelete);

            _confirmDeleteButton.onClick.AddListener(ConfirmDelete);
        }


        if (_cancelDeleteButton != null)
        {
            _cancelDeleteButton.onClick.RemoveListener(CancelDelete);

            _cancelDeleteButton.onClick.AddListener(CancelDelete);
        }


        _initialized = true;

        return true;
    }



    // OPEN SAVE SELECTION


    public void OpenSelection()
    {
        if (!Initialize())
            return;


        if (SaveSystem.Instance == null)
        {
            Debug.LogError(
                "SaveSlotPanel: SaveSystem was not found.",
                this
            );

            return;
        }


        if (_headerText != null)
        {
            _headerText.text =
                "SELECT YOUR SAVE";
        }


        if (_deleteConfirmationRoot != null)
        {
            _deleteConfirmationRoot.SetActive(false);
        }


        _pageRoot.SetActive(true);


        RefreshSlots();


        MenuBracketButton.UseNavigationMode();


        SelectFirstAvailableSlot();
    }



    // REFRESH SLOTS


    public void RefreshSlots()
    {
        if (!_initialized || SaveSystem.Instance == null)
            return;


        for (int i = 0; i < _slotViews.Length; i++)
        {
            SaveGameData data =
                SaveSystem.Instance.GetSlotData(i);


            _slotViews[i].Refresh(data);
        }
    }



    // SELECT SLOT


    public void SelectSlot(int slotIndex)
    {
        if (SaveSystem.Instance == null ||
            _menuController == null)
        {
            Debug.LogError(
                "SaveSlotPanel: SaveSystem or MenuController is missing.",
                this
            );

            return;
        }


        SaveGameData data =
            SaveSystem.Instance.GetSlotData(slotIndex);


        // Пустая ячейка — новая игра.

        if (data == null)
        {
            _menuController.StartNewGameInSlot(slotIndex);
            return;
        }


        // Занятая ячейка — загрузка существующей игры.

        _menuController.LoadSaveSlot(slotIndex);
    }



    // SELECT FIRST SLOT


    private void SelectFirstAvailableSlot()
    {
        if (EventSystem.current == null)
            return;


        foreach (SaveSlotView slot in _slotViews)
        {
            Button button = slot.SelectableButton;


            if (button == null || !button.interactable)
                continue;


            EventSystem.current.SetSelectedGameObject(
                button.gameObject
            );

            return;
        }
    }



    // DELETE REQUEST


    public void RequestDeleteSlot(int slotIndex)
    {
        if (SaveSystem.Instance == null)
            return;


        if (!SaveSystem.Instance.HasSave(slotIndex))
            return;


        _pendingDeleteSlot = slotIndex;


        if (_deleteConfirmationRoot == null)
        {
            Debug.LogError(
                "SaveSlotPanel: Delete Confirmation Root is missing.",
                this
            );

            return;
        }


        if (_deleteConfirmationText != null)
        {
            _deleteConfirmationText.text =
                $"DELETE SAVE SLOT {slotIndex + 1}?\n" +
                "THIS ACTION CANNOT BE UNDONE.";
        }


        _deleteConfirmationRoot.SetActive(true);
    }



    // CONFIRM DELETE


    private void ConfirmDelete()
    {
        if (_pendingDeleteSlot < 0)
            return;


        if (SaveSystem.Instance != null)
        {
            SaveSystem.Instance.DeleteSave(
                _pendingDeleteSlot
            );
        }


        _pendingDeleteSlot = -1;


        if (_deleteConfirmationRoot != null)
        {
            _deleteConfirmationRoot.SetActive(false);
        }


        RefreshSlots();


        SelectFirstAvailableSlot();
    }



    // CANCEL DELETE


    private void CancelDelete()
    {
        _pendingDeleteSlot = -1;


        if (_deleteConfirmationRoot != null)
        {
            _deleteConfirmationRoot.SetActive(false);
        }
    }



    // CLOSE


    public void Close()
    {
        HideWithoutReturn();


        if (_menuController != null)
        {
            _menuController.CloseSaveSlots();
        }
    }


    public void HideWithoutReturn()
    {
        _pendingDeleteSlot = -1;


        if (_deleteConfirmationRoot != null)
        {
            _deleteConfirmationRoot.SetActive(false);
        }


        if (_pageRoot != null)
        {
            _pageRoot.SetActive(false);
        }
    }
}