using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.Audio.Sounds
{
    [RequireComponent(typeof(Button))]
    public class ButtonSoundPlayer : SoundPlayer
    {
        private Button _currentButton;

        private void Awake()
        {
            _currentButton = GetComponent<Button>();
        }
        private void OnEnable()
        {
            _currentButton.onClick.AddListener(Play);
        }
        private void OnDisable()
        {
            _currentButton.onClick.RemoveListener(Play);
        }
    }
}