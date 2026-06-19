using LRT.Utility;
using LRT.Utility.Editor;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace LRT.Smith.Database.Editor
{
    public class DatabaseWindowMaster
    {
        private DatabaseWindow window;

        private List<RepositoryData> repositories = new List<RepositoryData>();

        public DatabaseWindowMaster(DatabaseWindow window)
        {
            this.window = window;
            FetchAllRepository();
            TrySelectLastRepository(window);
        }

        private void TrySelectLastRepository(DatabaseWindow window)
        {
            int index = EditorPrefs.GetInt(DatabaseGeneratorPrefsKeys.RepositoryIndex);
            RepositoryData repository = index < repositories.Count ? repositories[index] : null;
            window.SelectRepository(repository, index);
        }

        private void FetchAllRepository()
        {
            Type[] types = ReflectionUtility.GetTypesWithAttribute<RepositoryAttribute>();

            foreach (Type t in types)
            {
                try
                {
                    repositories.Add(BuildRepositoryData(t));
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        public void Draw(Rect rect)
        {
            rect = rect.SetHeight(EditorGUIUtility.singleLineHeight);
            GUI.Label(rect, "  DATABASE", CustomGUIStyle.Label(fontStyle: FontStyle.Bold));

            rect = rect.MoveY(EditorGUIUtility.singleLineHeight);

            foreach (RepositoryData repository in repositories)
            {
                if (rect.MouseHover())
                    EditorGUI.DrawRect(rect, Color.white * 0.35f);
                else if (window.Repository == repository)
                    EditorGUI.DrawRect(rect, Color.black * 0.35f);

                if (GUI.Button(rect, repository.name, GUI.skin.label))
                {
                    window.SelectRepository(repository, repositories.IndexOf(repository));
                    GUI.FocusControl(null);
                }

                rect = rect.MoveY(EditorGUIUtility.singleLineHeight);
            }

            if (GUI.Button(rect, "Create"))
            {
                DatabaseGeneratorWizard.Open();
            }
        }

        public static RepositoryData BuildRepositoryData(Type repositoryType)
        {
            var data = new RepositoryData(repositoryType);
            data.header = new List<RepositoryData.Header>();

            if (!InheritsFromLazySingleton(repositoryType))
                throw new InvalidRepositoryBaseClassException(repositoryType);

            // 1. Chercher le field marqué [Entries]
            FieldInfo entriesField = Array.Find(
                repositoryType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance),
                f => f.IsDefined(typeof(EntriesAttribute), true)
            );

            data.dataType = entriesField.FieldType.GetGenericArguments()[0];

            if (entriesField == null)
                throw new EntriesNotFoundException(repositoryType);

            // 2. Vérifier que c'est bien une List<T>
            if (!entriesField.FieldType.IsGenericType || entriesField.FieldType.GetGenericTypeDefinition() != typeof(List<>))
                throw new InvalidEntriesTypeException(repositoryType, entriesField.FieldType);

            // Récupérer le type des entrées
            Type entryType = entriesField.FieldType.GetGenericArguments()[0];

            // 3. Construire les headers en filtrant [HideInDatabase]
            foreach (FieldInfo field in entryType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (field.IsDefined(typeof(HideInDatabaseAttribute), true))
                    continue;

                data.header.Add(new RepositoryData.Header
                {
                    Name = field.Name,
                    DataType = field.FieldType,
                    Flex = field.GetCustomAttribute<FlexAttribute>()?.Weight ?? 1
                });
            }

            // 4. Garde fou : aucun header visible
            if (data.header.Count == 0)
                throw new EmptyHeaderDataException(repositoryType, entryType);

            // 5. Stocker les FieldInfo pour un accès rapide lors du dessin
            data.fieldsInfo = entryType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
               .Where(f => !f.IsDefined(typeof(HideInDatabaseAttribute), true))
               .ToList();

            var idField = data.fieldsInfo[data.fieldsInfo.Count - 1];
            data.fieldsInfo.RemoveAt(data.fieldsInfo.Count - 1);
            data.fieldsInfo.Insert(0, idField);

            return data;

            bool InheritsFromLazySingleton(Type repositoryType)
            {
                Type current = repositoryType.BaseType;

                while (current != null)
                {
                    if (current.IsGenericType &&
                        current.GetGenericTypeDefinition() == typeof(LazySingletonScriptableObject<>) &&
                        current.GetGenericArguments()[0] == repositoryType)
                        return true;

                    current = current.BaseType;
                }

                return false;
            }
        }
    }

    public class RepositoryData
    {
        public Type repositoryType;
        public Type dataType;
        public string name;
        public List<Header> header;
        public IList Entries => GetEntries();
        public List<FieldInfo> fieldsInfo = new List<FieldInfo>();

        private object _repositoryInstance;
        private FieldInfo _entriesField;
        private MethodInfo _createMethod;
        private MethodInfo _upsertMethod;
        private MethodInfo _deleteMethod;

        public RepositoryData(Type type)
        {
            repositoryType = type;
            name = type.Name.EndsWith("Repository") ? type.Name.Remove(type.Name.Length - "Repository".Length) : type.Name;
        }

        public class Header
        {
            public string Name { get; set; }
            public int Flex { get; set; }
            public Type DataType { get; set; }
        }

        private IList GetEntries()
        {
            // Résolution lazy de l'instance singleton
            if (_repositoryInstance == null)
                _repositoryInstance = ResolveSingletonInstance();

            // Résolution lazy du field [Entries]
            if (_entriesField == null)
                _entriesField = Array.Find(
                    repositoryType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance),
                    f => f.IsDefined(typeof(EntriesAttribute), true)
                );

            return _entriesField?.GetValue(_repositoryInstance) as IList;
        }

        private object ResolveSingletonInstance()
        {
            PropertyInfo instanceField = typeof(LazySingletonScriptableObject<>).MakeGenericType(repositoryType)
                .GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);

            if (instanceField == null)
                throw new MissingSingletonInstanceException(repositoryType);

            object instance = instanceField.GetValue(null);

            if (instance == null)
                throw new NullSingletonInstanceException(repositoryType);

            return instance;
        }

        private MethodInfo GetMethod(ref MethodInfo cache, string methodName)
        {
            return cache ??= _repositoryInstance.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance);
        }

        public object Create(object entry) => GetMethod(ref _createMethod, "Create").Invoke(_repositoryInstance, new[] { entry });

        public object Duplicate(object entry)
        {
            object newEntry = ScriptableObject.CreateInstance(entry.GetType());
            fieldsInfo[0].SetValue(newEntry, fieldsInfo[0].GetValue(entry) + "_Copy");
            for(int i = 1; i < fieldsInfo.Count; i++)
            {
                fieldsInfo[i].SetValue(newEntry, fieldsInfo[i].GetValue(entry));
            }
            return GetMethod(ref _createMethod, "Create").Invoke(_repositoryInstance, new[] { newEntry });
        }

        public object Upsert(object entry) => GetMethod(ref _upsertMethod, "Upsert").Invoke(_repositoryInstance, new[] { entry });

        public bool Delete(string id) => (bool)GetMethod(ref _deleteMethod, "Delete").Invoke(_repositoryInstance, new object[] { id });
    }
}

