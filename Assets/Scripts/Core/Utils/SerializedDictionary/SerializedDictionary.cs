using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Нетиповая база — нужна, чтобы PropertyDrawer работал для всех SerializedDictionary&lt;,&gt;.
/// </summary>
[Serializable]
public abstract class SerializedDictionaryBase
{
    public const string EntriesField = "_entries";
    public const string KeyField = "Key";
    public const string ValueField = "Value";
}


/// <summary>
/// Словарь, который Unity умеет сериализовать и показывать в инспекторе.
///
/// Внутри хранится список пар ключ-значение (это и видит Unity),
/// а для чтения строится обычный Dictionary.
///
/// Валидация: пустые (null / "") и повторяющиеся ключи не попадают в словарь,
/// подсвечиваются в инспекторе и перечисляются методом Validate().
/// </summary>
[Serializable]
public class SerializedDictionary<TKey, TValue> :
    SerializedDictionaryBase,
    IReadOnlyDictionary<TKey, TValue>,
    ISerializationCallbackReceiver
{
    [Serializable]
    public struct Entry
    {
        public TKey Key;
        public TValue Value;

        public Entry(TKey key, TValue value)
        {
            Key = key;
            Value = value;
        }
    }

    // Имя поля должно совпадать с SerializedDictionaryBase.EntriesField.
    [SerializeField] private List<Entry> _entries = new List<Entry>();

    private Dictionary<TKey, TValue> _lookup;
    private bool _dirty = true;


    // =========================================
    // READ
    // =========================================

    public TValue this[TKey key]
    {
        get
        {
            if (TryGetValue(key, out TValue value))
                return value;

            throw new KeyNotFoundException($"SerializedDictionary: key '{key}' not found.");
        }
        set => Set(key, value);
    }

    public int Count => Lookup.Count;
    public IEnumerable<TKey> Keys => Lookup.Keys;
    public IEnumerable<TValue> Values => Lookup.Values;

    public bool ContainsKey(TKey key) => key != null && Lookup.ContainsKey(key);

    public bool TryGetValue(TKey key, out TValue value)
    {
        if (key == null)
        {
            value = default;
            return false;
        }

        return Lookup.TryGetValue(key, out value);
    }

    public TValue GetValueOrDefault(TKey key, TValue defaultValue = default)
    {
        return TryGetValue(key, out TValue value) ? value : defaultValue;
    }


    // =========================================
    // WRITE (в рантайме; в список тоже пишется, чтобы инспектор видел изменения)
    // =========================================

    public void Set(TKey key, TValue value)
    {
        if (IsEmptyKey(key))
            throw new ArgumentException("SerializedDictionary: key cannot be null or empty.");

        int index = _entries.FindIndex(e => EqualityComparer<TKey>.Default.Equals(e.Key, key));

        if (index >= 0)
            _entries[index] = new Entry(key, value);
        else
            _entries.Add(new Entry(key, value));

        _dirty = true;
    }

    public bool Remove(TKey key)
    {
        int removed = _entries.RemoveAll(e => EqualityComparer<TKey>.Default.Equals(e.Key, key));
        _dirty = true;
        return removed > 0;
    }

    public void Clear()
    {
        _entries.Clear();
        _dirty = true;
    }


    // =========================================
    // VALIDATION
    // =========================================

    /// <summary>
    /// Список проблем: пустые и повторяющиеся ключи.
    /// Удобно вызывать из OnValidate владельца.
    /// </summary>
    public List<string> Validate()
    {
        List<string> problems = new List<string>();
        HashSet<TKey> seen = new HashSet<TKey>();

        for (int i = 0; i < _entries.Count; i++)
        {
            TKey key = _entries[i].Key;

            if (IsEmptyKey(key))
            {
                problems.Add($"Element {i}: empty key.");
                continue;
            }

            if (!seen.Add(key))
                problems.Add($"Element {i}: duplicate key '{key}' (ignored, the first one is used).");
        }

        return problems;
    }

    /// <summary>Вывести проблемы в консоль (context — объект-владелец, для клика в консоли).</summary>
    public bool LogValidation(UnityEngine.Object context, string fieldName)
    {
        List<string> problems = Validate();

        foreach (string p in problems)
            Debug.LogWarning($"[{fieldName}] {p}", context);

        return problems.Count == 0;
    }


    // =========================================
    // INTERNAL
    // =========================================

    private Dictionary<TKey, TValue> Lookup
    {
        get
        {
            if (_dirty || _lookup == null)
                Rebuild();

            return _lookup;
        }
    }

    private void Rebuild()
    {
        _lookup = new Dictionary<TKey, TValue>(_entries.Count);

        foreach (Entry entry in _entries)
        {
            // Пустые и повторяющиеся ключи пропускаем (берётся первый).
            if (IsEmptyKey(entry.Key) || _lookup.ContainsKey(entry.Key))
                continue;

            _lookup.Add(entry.Key, entry.Value);
        }

        _dirty = false;
    }

    private static bool IsEmptyKey(TKey key)
    {
        if (key == null) return true;
        if (key is string s) return string.IsNullOrWhiteSpace(s);
        if (key is UnityEngine.Object o) return o == null;
        return false;
    }

    void ISerializationCallbackReceiver.OnBeforeSerialize() { }

    void ISerializationCallbackReceiver.OnAfterDeserialize()
    {
        // Данные пришли из инспектора / с диска — словарь пересоберём при первом обращении.
        _dirty = true;
    }

    public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => Lookup.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
