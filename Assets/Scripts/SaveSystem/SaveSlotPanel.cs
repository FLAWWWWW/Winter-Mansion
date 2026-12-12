using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SaveSlotPanel : MonoBehaviour
{
    private enum PanelMode
    {
        NewGame,
        LoadGame
    }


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


    private PanelMode _currentMode;

    private int _pendingDeleteSlot = -1;

    private bool _initialized;


    public bool IsVisible =>
        _pageRoot != null && _pageRoot.activeSelf;


    // =========================================
    // INITIALIZATION
    // =========================================

    private void Awake()
    {
        Initialize();
    }


    private void Initialize()
    {
        if (_initialized)
            return;


        if (_pageRoot == null)
            _pageRoot = gameObject;


        if (_slotViews == null ||
            _slotViews.Length != SaveSystem.SlotCount)
        {
            Debug.LogError(
                "SaveSlotPanel: Assign exactly 3 SaveSlotView objects.",
                this
            );

            return;
        }


        for (int i = 0; i < _slotViews.Length; i++)
        {
            if (_slotViews[i] == null)
            {
                Debug.LogError(
                    $"SaveSlotPanel: Slot {i + 1} is missing.",
                    this
                );

                return;
            }


            _slotViews[i].Initialize(this, i);
        }


        if (_backButton != null)
            _backButton.onClick.AddListener(Close);


        if (_confirmDeleteButton != null)
        {
            _confirmDeleteButton.onClick.AddListener(
                ConfirmDelete
            );
        }


        if (_cancelDeleteButton != null)
        {
            _cancelDeleteButton.onClick.AddListener(
                CancelDelete
            );
        }


        if (_deleteConfirmationRoot != null)
            _deleteConfirmationRoot.SetActive(false);


        _initialized = true;

        _pageRoot.SetActive(false);
    }


    // =========================================
    // OPEN
    // =========================================

    public void OpenForNewGame()
    {
        Open(PanelMode.NewGame);
    }


    public void OpenForLoadGame()
    {
        Open(PanelMode.LoadGame);
    }


    private void Open(PanelMode mode)
    {
        Initialize();

        if (!_initialized)
            return;


        if (SaveSystem.Instance == null)
        {
            Debug.LogError(
                "SaveSlotPanel: SaveSystem was not found."
            );

            return;
        }


        _currentMode = mode;


        if (_headerText != null)
        {
            _headerText.text =
                mode == PanelMode.NewGame
                ? "SELECT SAVE SLOT"
                : "LOAD GAME";
        }


        _pageRoot.SetActive(true);

        RefreshSlots();

        MenuBracketButton.UseNavigationMode();

        SelectFirstAvailableButton();
    }


    // =========================================
    // REFRESH SLOTS
    // =========================================

    public void RefreshSlots()
    {
        if (!_initialized || SaveSystem.Instance == null)
            return;


        for (int i = 0; i < _slotViews.Length; i++)
        {
            SaveGameData data =
                SaveSystem.Instance.GetSlotData(i);


            _slotViews[i].Refresh(
                data,
                _currentMode == PanelMode.NewGame
            );
        }
    }


    // =========================================
    // SELECT FIRST BUTTON
    // =========================================

    private void SelectFirstAvailableButton()
    {
        if (EventSystem.current == null)
            return;


        foreach (SaveSlotView slot in _slotViews)
        {
            Button button = slot.FirstAvailableButton;

            if (button == null || !button.interactable)
                continue;


            EventSystem.current.SetSelectedGameObject(
                button.gameObject
            );

            return;
        }
    }


    // =========================================
    // LOAD SLOT
    // =========================================

    public void LoadSlot(int slotIndex)
    {
        if (_currentMode != PanelMode.LoadGame)
            return;


        if (_menuController != null)
            _menuController.LoadSaveSlot(slotIndex);
    }


    // =========================================
    // CREATE NEW GAME
    // =========================================

    public void CreateNewGame(int slotIndex)
    {
        if (_currentMode != PanelMode.NewGame)
            return;


        if (_menuController != null)
        {
            _menuController.StartNewGameInSlot(slotIndex);
        }
    }


    // =========================================
    // DELETE REQUEST
    // =========================================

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
                "SaveSlotPanel: Confirmation panel is missing.",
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


    // =========================================
    // CONFIRM DELETE
    // =========================================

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
            _deleteConfirmationRoot.SetActive(false);


        RefreshSlots();
    }


    // =========================================
    // CANCEL DELETE
    // =========================================

    private void CancelDelete()
    {
        _pendingDeleteSlot = -1;


        if (_deleteConfirmationRoot != null)
            _deleteConfirmationRoot.SetActive(false);
    }


    // =========================================
    // CLOSE
    // =========================================

    public void Close()
    {
        HideWithoutReturn();

        if (_menuController != null)
            _menuController.CloseSaveSlots();
    }


    public void HideWithoutReturn()
    {
        _pendingDeleteSlot = -1;


        if (_deleteConfirmationRoot != null)
            _deleteConfirmationRoot.SetActive(false);


        if (_pageRoot != null)
            _pageRoot.SetActive(false);
    }
}