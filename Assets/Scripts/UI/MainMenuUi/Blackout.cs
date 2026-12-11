using System.Collections;
using UnityEngine;

namespace UI.MainMenuUi
{
    [RequireComponent(typeof(CanvasGroup))]
    public class Blackout : MonoBehaviour
    {
        [SerializeField] private float _duration = 0.35f;

        private CanvasGroup _canvasGroup;

        private CanvasGroup Group =>
            _canvasGroup != null ? _canvasGroup : (_canvasGroup = GetComponent<CanvasGroup>());

        public IEnumerator FadeIn()
        {
            yield return Fade(0f, 1f);
        }

        public IEnumerator FadeOut()
        {
            yield return Fade(1f, 0f);
        }

        private IEnumerator Fade(float from, float to)
        {
            Group.blocksRaycasts = true;

            float elapsed = 0f;
            while (elapsed < _duration)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 24f);
                Group.alpha = Mathf.Lerp(from, to, elapsed / _duration);
                Debug.Log(Group.alpha);
                yield return null;
            }

            Group.alpha = to;
            Group.blocksRaycasts = to > 0f;
        }

        public void ResetAlpha()
        {
            Group.alpha = 0f;
            Group.blocksRaycasts = false;
        }
    }
}