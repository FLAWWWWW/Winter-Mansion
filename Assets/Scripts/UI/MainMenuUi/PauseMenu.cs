using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
public class PauseMenu : MonoBehaviour
{
    //Stranica
    [SerializeField] private GameObject _pageRoot;
    
    //Knopki
    [SerializeField] private Button _firstButton;
    
    //Restart
    [SerializeField] private TMP_Text _restartButtonLabel;
    [SerializeField] private string _restartGameText = "Restart";
    [SerializeField] private string _restartTutorialText = "Restart Tutorial";

    public bool IsVisible => _pageRoot != null && _pageRoot.activeSelf;

    public void Show()
    {
        if (_pageRoot == null)
        {
            Debug.LogError("PauseMenu: Page is missing");
            return;
        }
        
        _pageRoot.SetActive(true);

        ClearVisualStatus();
        
        MenuBracketButton.UseNavigationMode();
    }

    public void Hide()
    {
        ResetVisuals();

        if (_pageRoot != null)
        {
            _pageRoot.SetActive(false);
        }
    }
    public void SelectFirstButton()
    {
        if (_firstButton == null || EventSystem.current == null)
            return;

        EventSystem.current.SetSelectedGameObject(null);

        EventSystem.current.SetSelectedGameObject(
            _firstButton.gameObject
        );
    }


    public void UpdateRestartLabel(bool tutorialRunning)
    {
        if (_restartButtonLabel == null)
            return;

        _restartButtonLabel.text = tutorialRunning
            ? _restartTutorialText
            : _restartGameText;
    }


    public void ResetVisuals()
    {
        if (_pageRoot == null)
            return;

        MenuBracketButton[] buttons =
            _pageRoot.GetComponentsInChildren<MenuBracketButton>(true);

        foreach (MenuBracketButton button in buttons)
        {
            if (button != null)
                button.ResetVisualState();
        }
    }


    private void ClearVisualStatus()
    {
        ResetVisuals();
    }
    
}
