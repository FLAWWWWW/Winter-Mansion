using UnityEngine;

/// <summary>
/// Подписи колонок для SerializedDictionary в инспекторе:
///     [SerializeField, SerializedDictionary("Sound ID", "Audio Clip")]
///     private SerializedDictionary&lt;string, AudioClip&gt; _sounds;
/// </summary>
public class SerializedDictionaryAttribute : PropertyAttribute
{
    public readonly string KeyLabel;
    public readonly string ValueLabel;

    public SerializedDictionaryAttribute(string keyLabel = "Key", string valueLabel = "Value")
    {
        KeyLabel = keyLabel;
        ValueLabel = valueLabel;
    }
}
