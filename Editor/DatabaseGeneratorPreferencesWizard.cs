using UnityEditor;
using UnityEngine;

namespace LRT.Smith.Database.Editor
{
    public static class DatabaseGeneratorPrefsKeys
    {
        public const string DataFolder = "Smiths.DatabaseGenerator.DataFolder";
        public const string DatabaseFolder = "Smiths.DatabaseGenerator.DatabaseFolder";
        public const string ScriptableFolder = "Smiths.DatabaseGenerator.ScriptableFolder";
        public const string Namespace = "Smiths.DatabaseGenerator.Namespace";
        public const string OpenAfterGen = "Smiths.DatabaseGenerator.OpenAfterGeneration";
        public const string ShowTooltip = "Smiths.DatabaseGenerator.ShowTooltip";
        public const string RepositoryIndex = "Smiths.DatabaseGenerator.RepositoryIndex";
        public const string ColumnWidth = "Smiths.DatabaseGenerator.ColumnWidth";
        public const string RowHeight = "Smiths.DatabaseGenerator.RowHeight";
    }

    public class DatabaseGeneratorPreferencesWizard : ScriptableWizard
    {
        public string defaultDataFolder = "Assets/Smiths/Database/";
        public string defaultDatabaseFolder = "Assets/Smiths/Database/";
        public string defaultScriptableFolder = "Assets/Smiths/Database/Resources";
        public string defaultNamespace = "User.Database";
        public bool defaultOpenAfterGen = true;
        public bool defaultShowTooltip = false;
        public int defaultRepositoryIndex = 0;
        public float defaultColumnWidth = 100f;
        public float defaultRowHeight = 20f;

        public static void Open()
        {
            var wizard = DisplayWizard<DatabaseGeneratorPreferencesWizard>(
                "Database Generator — Preferences", "Save", "Reset to defaults");
            wizard.minSize = new Vector2(480, 220);
            wizard.LoadFromPrefs();
        }

        private void LoadFromPrefs()
        {
            defaultDataFolder = EditorPrefs.GetString(DatabaseGeneratorPrefsKeys.DataFolder, "Assets/Smiths/Database/");
            defaultDatabaseFolder = EditorPrefs.GetString(DatabaseGeneratorPrefsKeys.DatabaseFolder, "Assets/Smiths/Database/");
            defaultScriptableFolder = EditorPrefs.GetString(DatabaseGeneratorPrefsKeys.ScriptableFolder, "Assets/Smiths/Database/Resources");
            defaultNamespace = EditorPrefs.GetString(DatabaseGeneratorPrefsKeys.Namespace, "User.Database");
            defaultOpenAfterGen = EditorPrefs.GetBool(DatabaseGeneratorPrefsKeys.OpenAfterGen, true);
            defaultShowTooltip = EditorPrefs.GetBool(DatabaseGeneratorPrefsKeys.ShowTooltip, false);
            defaultRepositoryIndex = EditorPrefs.GetInt(DatabaseGeneratorPrefsKeys.RepositoryIndex, 0);
            defaultColumnWidth = EditorPrefs.GetFloat(DatabaseGeneratorPrefsKeys.ColumnWidth, 100f);
            defaultRowHeight = EditorPrefs.GetFloat(DatabaseGeneratorPrefsKeys.RowHeight, 20f);
        }

        private void OnWizardCreate() // "Save"
        {
            EditorPrefs.SetString(DatabaseGeneratorPrefsKeys.DataFolder, defaultDataFolder);
            EditorPrefs.SetString(DatabaseGeneratorPrefsKeys.DatabaseFolder, defaultDatabaseFolder);
            EditorPrefs.SetString(DatabaseGeneratorPrefsKeys.ScriptableFolder, defaultScriptableFolder);
            EditorPrefs.SetString(DatabaseGeneratorPrefsKeys.Namespace, defaultNamespace);
            EditorPrefs.SetBool(DatabaseGeneratorPrefsKeys.OpenAfterGen, defaultOpenAfterGen);
            EditorPrefs.SetBool(DatabaseGeneratorPrefsKeys.ShowTooltip, defaultShowTooltip);
            EditorPrefs.SetInt(DatabaseGeneratorPrefsKeys.RepositoryIndex, defaultRepositoryIndex);
            EditorPrefs.SetFloat(DatabaseGeneratorPrefsKeys.ColumnWidth, defaultColumnWidth);
            EditorPrefs.SetFloat(DatabaseGeneratorPrefsKeys.RowHeight, defaultRowHeight);

            Debug.Log("[DatabaseGenerator] Preferences saved.");
        }

        private void OnWizardOtherButton() // "Reset to defaults"
        {
            EditorPrefs.DeleteKey(DatabaseGeneratorPrefsKeys.DataFolder);
            EditorPrefs.DeleteKey(DatabaseGeneratorPrefsKeys.DatabaseFolder);
            EditorPrefs.DeleteKey(DatabaseGeneratorPrefsKeys.ScriptableFolder);
            EditorPrefs.DeleteKey(DatabaseGeneratorPrefsKeys.Namespace);
            EditorPrefs.DeleteKey(DatabaseGeneratorPrefsKeys.OpenAfterGen);
            EditorPrefs.DeleteKey(DatabaseGeneratorPrefsKeys.ShowTooltip);
            EditorPrefs.DeleteKey(DatabaseGeneratorPrefsKeys.RepositoryIndex);
            EditorPrefs.DeleteKey(DatabaseGeneratorPrefsKeys.ColumnWidth);
            EditorPrefs.DeleteKey(DatabaseGeneratorPrefsKeys.RowHeight);

            LoadFromPrefs(); // recharge les valeurs hardcodées
            Debug.Log("[DatabaseGenerator] Preferences reset.");
        }
    }
}