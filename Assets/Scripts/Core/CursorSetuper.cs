using UnityEngine;

namespace Other
{
    public class CursorSetuper : MonoBehaviour
    {
        [SerializeField] private Texture2D _cursorTexture;

        private void Awake()
        {
            Cursor.SetCursor(_cursorTexture, Vector2.zero, CursorMode.ForceSoftware);
        }
    }
}