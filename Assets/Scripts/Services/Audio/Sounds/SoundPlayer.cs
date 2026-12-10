using UnityEngine;

namespace Assets.Scripts.Audio.Sounds
{
    public class SoundPlayer : MonoBehaviour
    {
        [SerializeField] private string _soundID;

        // Раньше: [Inject] protected readonly AudioSystem audioSystem;
        protected AudioSystem audioSystem => AudioSystem.Instance;

        public virtual void Play()
        {
            if (audioSystem == null)
            {
                Debug.LogWarning("SoundPlayer: AudioSystem is not in the scene.", this);
                return;
            }

            audioSystem.PlaySound(_soundID);
        }
    }
}
