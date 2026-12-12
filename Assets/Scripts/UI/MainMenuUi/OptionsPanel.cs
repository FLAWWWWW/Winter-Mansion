
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class OptionsPanel : MonoBehaviour
{
    //Stranica
    [SerializeField] private GameObject _pageRoot;

    //Knopka nazad
    [SerializeField] private Button _backButton;

    //audio polzunok
    [SerializeField] private Slider _masterVolumeSlider;
    [SerializeField] private Slider _musicVolumeSlider;
    [SerializeField] private Slider _sfxVolumeSlider;

    //Molcat
    [SerializeField] private Toggle _muteAllToggle;


    public bool IsVisible =>
        _pageRoot != null && _pageRoot.activeSelf;


    public void Show()
    {
        if (_pageRoot == null)
        {
            Debug.LogError("OptionsPanel: Page Root is missing.", this);
            return;
        }

        _pageRoot.SetActive(true);

        SyncAudioSettingsUI();

        MenuBracketButton.UseNavigationMode();
    }


    public void Hide()
    {
        ResetVisuals();

        if (_pageRoot != null)
            _pageRoot.SetActive(false);
    }


    public void SelectBackButton()
    {
        if (_backButton == null || EventSystem.current == null)
            return;

        EventSystem.current.SetSelectedGameObject(null);

        EventSystem.current.SetSelectedGameObject(
            _backButton.gameObject
        );
    }


    public void SetMasterVolume(float value)
    {
        AudioSystem.Instance?.SetMasterVolume(value);
    }


    public void SetMusicVolume(float value)
    {
        AudioSystem.Instance?.SetMusicVolume(value);
    }


    public void SetSfxVolume(float value)
    {
        AudioSystem.Instance?.SetSfxVolume(value);
    }


    public void SetMuteAll(bool muted)
    {
        AudioSystem.Instance?.SetMuteAll(muted);
    }


    public void SyncAudioSettingsUI()
    {
        AudioSystem audio = AudioSystem.Instance;

        if (audio == null)
        {
            Debug.LogWarning("OptionsPanel: AudioSystem was not found.");
            return;
        }

        if (_masterVolumeSlider != null)
            _masterVolumeSlider.SetValueWithoutNotify(audio.MasterVolume);

        if (_musicVolumeSlider != null)
            _musicVolumeSlider.SetValueWithoutNotify(audio.MusicVolume);

        if (_sfxVolumeSlider != null)
            _sfxVolumeSlider.SetValueWithoutNotify(audio.SfxVolume);

        if (_muteAllToggle != null)
            _muteAllToggle.SetIsOnWithoutNotify(audio.IsMuted);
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
}
