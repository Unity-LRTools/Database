using System;
using UnityEditor;
using UnityEngine;

public class DatabaseEntryWizard : EditorWindow
{
    private bool _isCreateMode;
    private Action<object> _onConfirm;

    private ScriptableObject _originalEntry;
    private ScriptableObject _entry;
    private SerializedObject _serializedEntry;

    public static void Open(Type entryType, object entry, Action<object> onConfirm)
    {
        var wizard = GetWindow<DatabaseEntryWizard>(true, entry == null ? "Create Entry" : "Update Entry");
        wizard._isCreateMode = entry == null;
        wizard._onConfirm = onConfirm;

        if (entry != null)
        {
            wizard._entry = ScriptableObject.CreateInstance(entryType);
            EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(entry), wizard._entry);
        }
        else
        {
            wizard._entry = ScriptableObject.CreateInstance(entryType);
        }

        wizard._entry.name = entryType.Name + "_" + GUID.Generate().ToString().Substring(0, 8); // unique name temporaire

        wizard._originalEntry = (ScriptableObject)entry; // null si création
        wizard._serializedEntry = new SerializedObject(wizard._entry);

        wizard.minSize = new Vector2(400, 300);
        wizard.ShowUtility();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField(_isCreateMode ? "Create Entry" : "Update Entry", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        _serializedEntry.Update();

        SerializedProperty prop = _serializedEntry.GetIterator();
        prop.NextVisible(true); // skip m_Script
        while (prop.NextVisible(false))
            EditorGUILayout.PropertyField(prop, true);

        _serializedEntry.ApplyModifiedProperties();

        GUILayout.FlexibleSpace();
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Cancel"))
        {
            DestroyImmediate(_entry); // dans les deux cas, c'est toujours une copie
            Close();
        }

        GUI.backgroundColor = _isCreateMode ? Color.green : Color.cyan;
        if (GUILayout.Button(_isCreateMode ? "Create" : "Update"))
            Confirm();

        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();
    }

    private void Confirm()
    {
        if (_isCreateMode)
        {
            _onConfirm?.Invoke(_entry);
        }
        else
        {
            // Applique la copie sur l'original
            EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(_entry), _originalEntry);
            DestroyImmediate(_entry);
            _onConfirm?.Invoke(_originalEntry);
        }

        Close();
    }
}