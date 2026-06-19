using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LRT.Smith.Database.Editor
{
    [System.Serializable]
    public class FieldDefinition
    {
        public string name = "fieldName";
        public string type = "string";
        public int flex = 1;
    }

    public class DatabaseGeneratorWizard : ScriptableWizard
    {
        [Header("Data Settings")]
        public string dataName = "NewData";

        [Header("Output Folders")]
        public string dataFolder;
        public string databaseFolder;
        public string scriptableFolder;

        [Header("Options")]
        public string namespaceName;
        public bool openAfterGeneration;

        private List<FieldDefinition> _fields = new();
        private Vector2 _fieldsScroll;

        // ── derived, read-only ──────────────────────────────────────────
        private string DataClassName => $"{dataName}Data";
        private string DatabaseClassName => $"{dataName}Repository";
        private string DataFilePath => Path.Combine(dataFolder, $"{DataClassName}.cs");
        private string DatabaseFilePath => Path.Combine(databaseFolder, $"{DatabaseClassName}.cs");

        public static void Open()
        {
            var wizard = DisplayWizard<DatabaseGeneratorWizard>(
                "Database Generator", "Generate", "Cancel");
            wizard.minSize = new Vector2(480, 320);
        }

        private void OnEnable()
        {
            dataFolder = EditorPrefs.GetString(DatabaseGeneratorPrefsKeys.DataFolder, "Assets/Smiths/Database/");
            databaseFolder = EditorPrefs.GetString(DatabaseGeneratorPrefsKeys.DatabaseFolder, "Assets/Smiths/Database/");
            scriptableFolder = EditorPrefs.GetString(DatabaseGeneratorPrefsKeys.ScriptableFolder, "Assets/Smiths/Database/Resources");
            namespaceName = EditorPrefs.GetString(DatabaseGeneratorPrefsKeys.Namespace, "User.Database");
            openAfterGeneration = EditorPrefs.GetBool(DatabaseGeneratorPrefsKeys.OpenAfterGen, true);
        }

        // ── Validation ──────────────────────────────────────────────────
        private void OnWizardUpdate()
        {
            helpString = $"Will generate:\n  • {DataFilePath}\n  • {DatabaseFilePath}";

            isValid = !string.IsNullOrWhiteSpace(dataName)
                   && !string.IsNullOrWhiteSpace(dataFolder)
                   && !string.IsNullOrWhiteSpace(databaseFolder)
                   && IsValidClassName(dataName);

            errorString = isValid ? "" : "Data Name must be a valid C# class name.";
        }

        protected override bool DrawWizardGUI()
        {
            // Dessine les champs Unity serialisés normalement (dataName, folders, etc.)
            bool changed = base.DrawWizardGUI();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Fields", EditorStyles.boldLabel);

            if (GUILayout.Button("+ Add Field"))
                _fields.Add(new FieldDefinition());

            _fieldsScroll = EditorGUILayout.BeginScrollView(_fieldsScroll, GUILayout.MaxHeight(200));

            for (int i = 0; i < _fields.Count; i++)
            {
                FieldDefinition field = _fields[i];

                // Ligne 1 : Nom du field
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("FieldName", GUILayout.Width(70));
                field.name = EditorGUILayout.TextField(field.name);
                EditorGUILayout.EndHorizontal();

                // Ligne 2 : Type + Flex + bouton suppression
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("FieldType", GUILayout.Width(70));
                field.type = EditorGUILayout.TextField(field.type);
                EditorGUILayout.LabelField("Flex", GUILayout.Width(35));
                field.flex = EditorGUILayout.IntField(field.flex, GUILayout.Width(40));
                if (GUILayout.Button("✕", GUILayout.Width(24)))
                {
                    _fields.RemoveAt(i);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();

                EditorGUILayout.Space(2);
            }

            EditorGUILayout.EndScrollView();

            return changed;
        }

        // ── Generate ────────────────────────────────────────────────────
        private void OnWizardCreate()
        {
            Directory.CreateDirectory(dataFolder);
            Directory.CreateDirectory(databaseFolder);

            WriteFile(DataFilePath, GenerateDataClass());
            WriteFile(DatabaseFilePath, GenerateRepositoryClass());

            AssetDatabase.Refresh();

            if (openAfterGeneration)
            {
                OpenInIDE(DataFilePath);
                OpenInIDE(DatabaseFilePath);
            }

            Debug.Log($"[DatabaseGenerator] Generated {DataClassName} and {DatabaseClassName}.");
        }

        // ── Cancel ──────────────────────────────────────────────────────
        private void OnWizardOtherButton() => Close();

        // ── Templates ───────────────────────────────────────────────────
        private string GenerateDataClass()
        {
            var fields = string.Join("\n", _fields.Select(f =>
                $"        [Flex({f.flex})] public {f.type} {f.name};"));

            return
$@"using System;
using UnityEngine;
using LRT.Smith.Database;

namespace {namespaceName}
{{
    public partial class {DataClassName} : Data
    {{
{fields}
    }}
}}
";
        }


        private string GenerateRepositoryClass() =>
$@"using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using LRT.Smith.Database;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace {namespaceName}
{{
    [Repository]
    public partial class {DatabaseClassName} : LazySingletonScriptableObject<{DatabaseClassName}>, IRepository<{DataClassName}>
    {{
        private static string GetPath() => ""{scriptableFolder}""; //Called by reflection

        [SerializeField, Entries] private List<{DataClassName}> entries = new();

        // ── READ ────────────────────────────────────────────────────────────

        public {DataClassName}       GetById(string id)  => entries.Find(e => e.id == id);
        public List<{DataClassName}> GetByIds(params string[] ids) => entries.Where(e => ids.Contains(e.id)).ToList();
        public IReadOnlyList<{DataClassName}> GetAll()   => entries.AsReadOnly();
        public bool                  Exists(string id)   => entries.Any(e => e.id == id);

        // ── CREATE ──────────────────────────────────────────────────────────

        public {DataClassName} Create({DataClassName} entry)
        {{
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            if (Exists(entry.id))
                throw new Exception($""Entry with ID '{{entry.id}}' already exists."");

            entries.Add(entry);
            OnChange(entry);
            return entry;
        }}

        // ── UPDATE ──────────────────────────────────────────────────────────

        public {DataClassName} UpdateOne({DataClassName} updated)
        {{
            if (updated == null)
                throw new ArgumentNullException(nameof(updated));

            int index = entries.FindIndex(e => e.id == updated.id);

            if (index < 0)
                throw new Exception($""Entry with ID '{{updated.id}}' not found."");

            entries[index] = updated;
            OnChange();
            return updated;
        }}

        // ── UPSERT ──────────────────────────────────────────────────────────

        public {DataClassName} Upsert({DataClassName} entry)
        {{
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            int index = entries.FindIndex(e => e.id == entry.id);

            if (index >= 0)
                entries[index] = entry;
            else
                entries.Add(entry);

            OnChange();
            return entry;
        }}

        // ── DELETE ──────────────────────────────────────────────────────────

        public bool Delete(string id)
        {{
            int index = entries.FindIndex(e => e.id == id);

            if (index < 0)
                throw new Exception($""Entry with ID '{{id}}' not found."");

            var toDelete = entries[index];

            entries.RemoveAt(index);
            OnChange(toDelete, true);
            return true;
        }}

        private void OnChange({DataClassName} data = null, bool delete = false)
        {{
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);

            if (data != null)
            {{
                if (delete)
                {{
                    AssetDatabase.RemoveObjectFromAsset(data);
                    UnityEngine.Object.DestroyImmediate(data);
                }}
                else
                    AssetDatabase.AddObjectToAsset(data, this);
            }}

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
#endif
        }}
    }}
}}
";

        // ── Helpers ─────────────────────────────────────────────────────
        private static void WriteFile(string path, string content)
        {
            if (File.Exists(path) &&
                !EditorUtility.DisplayDialog("File exists",
                    $"{path}\nalready exists. Overwrite?", "Yes", "No"))
                return;

            File.WriteAllText(path, content);
        }

        private static void OpenInIDE(string path) =>
            AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<MonoScript>(path));

        private static bool IsValidClassName(string name) =>
            !string.IsNullOrEmpty(name) && name != "Data" && name != "Repository" &&
            System.Text.RegularExpressions.Regex.IsMatch(name, @"^[A-Za-z_][A-Za-z0-9_]*$");
    }
}