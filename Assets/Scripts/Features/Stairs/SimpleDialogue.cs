using UnityEngine;

public class SimpleDialogue : MonoBehaviour
{
    [SerializeField] private DialogueBubble bubblePrefab;
    [SerializeField] private RectTransform canvasRoot;   // твой Canvas
    [SerializeField] private Vector2 position = new Vector2(960, 200);
    [SerializeField] private float charsPerSecond = 30f;
    [SerializeField] private float showTime = 2.5f;

    private DialogueBubble current;
    private float hideAt;

    public void ShowNpc(string text)    { Spawn(text, DialogueSpeakerType.NPC); }
    public void ShowPlayer(string text) { Spawn(text, DialogueSpeakerType.Player); }

    void Spawn(string text, DialogueSpeakerType who)
    {
        if (current != null) Destroy(current.gameObject);
        current = Instantiate(bubblePrefab, canvasRoot);
        current.Show(text, charsPerSecond, who);
        hideAt = Time.time + showTime + text.Length / charsPerSecond;
    }

    void Update()
    {
        if (current == null) return;
        current.SetPosition(position);
        current.Tick(Time.deltaTime);
        if (Time.time >= hideAt) current.Dismiss();
        if (current.IsFinished) { Destroy(current.gameObject); current = null; }
    }
}