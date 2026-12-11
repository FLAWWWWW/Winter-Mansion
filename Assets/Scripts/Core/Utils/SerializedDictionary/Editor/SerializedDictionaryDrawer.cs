using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Инспектор для SerializedDictionary: таблица «ключ | значение»,
/// кнопки + / −, красная подсветка пустых и повторяющихся ключей.
/// </summary>
[CustomPropertyDrawer(typeof(SerializedDictionaryAttribute))]
[CustomPropertyDrawer(typeof(SerializedDictionaryBase), true)]
public class SerializedDictionaryDrawer : PropertyDrawer
{
    private const float RemoveButtonWidth = 22f;
    private const float Spacing = 2f;
    private const float KeyWidthFraction = 0.4f;

    private static readonly Color ErrorColor = new Color(1f, 0.3f, 0.3f, 0.35f);


    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float line = EditorGUIUtility.singleLineHeight;

        if (!property.isExpanded)
            return line;

        SerializedProperty entries = property.FindPropertyRelative(SerializedDictionaryBase.EntriesField);
        if (entries == null)
            return line * 2f;

        // Заголовок + шапка колонок + строки + кнопка «+».
        float height = line + Spacing + line + Spacing;

        for (int i = 0; i < entries.arraySize; i++)
            height += RowHeight(entries.GetArrayElementAtIndex(i)) + Spacing;

        height += line + Spacing;

        int problems = CountProblems(entries);
        if (problems > 0)
            height += HelpBoxHeight() + Spacing;

        return height;
    }


    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        SerializedProperty entries = property.FindPropertyRelative(SerializedDictionaryBase.EntriesField);
        float line = EditorGUIUtility.singleLineHeight;

        Rect r = new Rect(position.x, position.y, position.width, line);

        if (entries == null)
        {
            EditorGUI.LabelField(r, label.text, "SerializedDictionary: '_entries' not found");
            EditorGUI.EndProperty();
            return;
        }

        HashSet<int> badRows = FindBadRows(entries);

        // ---------- заголовок ----------
        string header = $"{label.text}  ({entries.arraySize})";
        if (badRows.Count > 0) header += "  ⚠";
        property.isExpanded = EditorGUI.Foldout(r, property.isExpanded, header, true);

        if (!property.isExpanded)
        {
            EditorGUI.EndProperty();
            return;
        }

        int indent = EditorGUI.indentLevel;
        EditorGUI.indentLevel = 0;

        float x = position.x + 14f;
        float width = position.width - 14f;

        // ---------- шапка колонок ----------
        r.y += line + Spacing;
        GetColumns(x, r.y, width, line, out Rect keyHead, out Rect valueHead, out _);

        SerializedDictionaryAttribute attr = attribute as SerializedDictionaryAttribute
                                             ?? (SerializedDictionaryAttribute)fieldInfo
                                                 .GetCustomAttributes(typeof(SerializedDictionaryAttribute), true)
                                                 .FirstOrDefaultSafe();

        EditorGUI.LabelField(keyHead, attr != null ? attr.KeyLabel : "Key", EditorStyles.miniBoldLabel);
        EditorGUI.LabelField(valueHead, attr != null ? attr.ValueLabel : "Value", EditorStyles.miniBoldLabel);

        r.y += line + Spacing;

        // ---------- строки ----------
        int removeIndex = -1;

        for (int i = 0; i < entries.arraySize; i++)
        {
            SerializedProperty element = entries.GetArrayElementAtIndex(i);
            SerializedProperty key = element.FindPropertyRelative(SerializedDictionaryBase.KeyField);
            SerializedProperty value = element.FindPropertyRelative(SerializedDictionaryBase.ValueField);

            float rowHeight = RowHeight(element);
            GetColumns(x, r.y, width, rowHeight, out Rect keyRect, out Rect valueRect, out Rect removeRect);

            if (badRows.Contains(i))
                EditorGUI.DrawRect(new Rect(x - 2f, r.y - 1f, width + 2f, rowHeight + 2f), ErrorColor);

            EditorGUI.PropertyField(keyRect, key, GUIContent.none, true);
            EditorGUI.PropertyField(valueRect, value, GUIContent.none, true);

            if (GUI.Button(new Rect(removeRect.x, removeRect.y, removeRect.width, line), "−"))
                removeIndex = i;

            r.y += rowHeight + Spacing;
        }

        if (removeIndex >= 0)
            entries.DeleteArrayElementAtIndex(removeIndex);

        // ---------- кнопка «+» ----------
        Rect addRect = new Rect(x + width - 60f, r.y, 60f, line);
        if (GUI.Button(addRect, "+ Add"))
        {
            entries.arraySize++;
            SerializedProperty added = entries.GetArrayElementAtIndex(entries.arraySize - 1);

            // Новая строка копирует предыдущую — очищаем ключ, чтобы не было дубликата.
            ResetToDefault(added.FindPropertyRelative(SerializedDictionaryBase.KeyField));
        }

        r.y += line + Spacing;

        // ---------- предупреждение ----------
        if (badRows.Count > 0)
        {
            Rect help = new Rect(x, r.y, width, HelpBoxHeight());
            EditorGUI.HelpBox(help,
                $"{badRows.Count} row(s) with an empty or duplicate key. " +
                "They are ignored at runtime (the first occurrence of a key is used).",
                MessageType.Warning);
        }

        EditorGUI.indentLevel = indent;
        EditorGUI.EndProperty();
    }


    // =========================================
    // HELPERS
    // =========================================

    private static void GetColumns(float x, float y, float width, float height,
        out Rect key, out Rect value, out Rect remove)
    {
        float usable = width - RemoveButtonWidth - Spacing * 2f;
        float keyWidth = usable * KeyWidthFraction;

        key = new Rect(x, y, keyWidth, height);
        value = new Rect(x + keyWidth + Spacing, y, usable - keyWidth, height);
        remove = new Rect(x + width - RemoveButtonWidth, y, RemoveButtonWidth, height);
    }

    private static float RowHeight(SerializedProperty element)
    {
        SerializedProperty key = element.FindPropertyRelative(SerializedDictionaryBase.KeyField);
        SerializedProperty value = element.FindPropertyRelative(SerializedDictionaryBase.ValueField);

        float k = key != null ? EditorGUI.GetPropertyHeight(key, GUIContent.none, true) : EditorGUIUtility.singleLineHeight;
        float v = value != null ? EditorGUI.GetPropertyHeight(value, GUIContent.none, true) : EditorGUIUtility.singleLineHeight;

        return Mathf.Max(k, v);
    }

    private static float HelpBoxHeight() => EditorGUIUtility.singleLineHeight * 2.2f;

    private static int CountProblems(SerializedProperty entries) => FindBadRows(entries).Count;

    private static HashSet<int> FindBadRows(SerializedProperty entries)
    {
        HashSet<int> bad = new HashSet<int>();
        Dictionary<string, int> firstIndex = new Dictionary<string, int>();

        for (int i = 0; i < entries.arraySize; i++)
        {
            SerializedProperty key = entries.GetArrayElementAtIndex(i)
                .FindPropertyRelative(SerializedDictionaryBase.KeyField);

            string id = KeyId(key);

            if (id == null)
            {
                bad.Add(i);
                continue;
            }

            if (firstIndex.TryGetValue(id, out int first))
            {
                bad.Add(first);
                bad.Add(i);
            }
            else
            {
                firstIndex.Add(id, i);
            }
        }

        return bad;
    }

    // Строковый «отпечаток» ключа для сравнения. null = пустой ключ.
    private static string KeyId(SerializedProperty key)
    {
        if (key == null) return null;

        switch (key.propertyType)
        {
            case SerializedPropertyType.String:
                return string.IsNullOrWhiteSpace(key.stringValue) ? null : "s:" + key.stringValue;

            case SerializedPropertyType.ObjectReference:
                return key.objectReferenceValue == null ? null : "o:" + key.objectReferenceInstanceIDValue;

            case SerializedPropertyType.Integer:
                return "i:" + key.longValue;

            case SerializedPropertyType.Enum:
                return "e:" + key.enumValueIndex;

            case SerializedPropertyType.Boolean:
                return "b:" + key.boolValue;

            case SerializedPropertyType.Float:
                return "f:" + key.doubleValue;

            default:
                object boxed = key.boxedValue;
                return boxed == null ? null : "x:" + boxed;
        }
    }

    private static void ResetToDefault(SerializedProperty key)
    {
        if (key == null) return;

        switch (key.propertyType)
        {
            case SerializedPropertyType.String: key.stringValue = string.Empty; break;
            case SerializedPropertyType.ObjectReference: key.objectReferenceValue = null; break;
            case SerializedPropertyType.Integer: key.longValue = 0; break;
            case SerializedPropertyType.Float: key.doubleValue = 0; break;
            case SerializedPropertyType.Boolean: key.boolValue = false; break;
            case SerializedPropertyType.Enum: key.enumValueIndex = 0; break;
        }
    }
}


internal static class SerializedDictionaryDrawerExtensions
{
    public static object FirstOrDefaultSafe(this object[] items)
    {
        return items != null && items.Length > 0 ? items[0] : null;
    }
}
