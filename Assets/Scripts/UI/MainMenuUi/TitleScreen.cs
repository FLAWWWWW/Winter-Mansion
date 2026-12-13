using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TitleScreen : MonoBehaviour
{
    //Pages
    [SerializeField] private GameObject _pageRoot;
    //Knopki
    [SerializeField] private Button _firstButton;

    public bool IsVisible => _pageRoot != null && _pageRoot.activeSelf;

    public void Show()
    {
        if (_pageRoot == null)
        {
            Debug.LogError("TitleScreen: Page is poteryan", this);
            return;
        }
        
        _pageRoot.SetActive(true);
        MenuBracketButton.UsePointerMode();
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
        {
            return;
        }
        
        EventSystem.current.SetSelectedGameObject(null);
        
        EventSystem.current.SetSelectedGameObject(_firstButton.gameObject);
    }

    public void ResetVisuals()
    {
        if (_pageRoot == null)
            return;

        MenuBracketButton[] buttons = _pageRoot.GetComponentsInChildren<MenuBracketButton>(true);

        foreach (MenuBracketButton button in buttons)
        {
            if (button != null)
                button.ResetVisualState();
        }
    }
}
