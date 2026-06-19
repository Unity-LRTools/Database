using LRT.Utility;
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace LRT.Smith.Database.Editor
{
    public class DatabaseWindow : EditorWindow
    {
        public static int TOP_SIZEBAR => 18 + PADDING;
        private const int LEFT_SIZEBAR = 150;
        private const int PADDING = 5;

        private DatabaseWindowToolbar toolbar;
        private DatabaseWindowMaster master;
        private DatabaseWindowDetail detail;

        public RepositoryData Repository { get; private set; }

        public float ColumnWidth
        {
            get => EditorPrefs.GetFloat(DatabaseGeneratorPrefsKeys.ColumnWidth);
            set => EditorPrefs.SetFloat(DatabaseGeneratorPrefsKeys.ColumnWidth, value);
        }
        public float RowHeight
        {
            get => EditorPrefs.GetFloat(DatabaseGeneratorPrefsKeys.RowHeight);
            set => EditorPrefs.SetFloat(DatabaseGeneratorPrefsKeys.RowHeight, value);
        }

        [MenuItem("Smith/Database")]
        public static void ShowWindow()
        {
            DatabaseWindow wizard = GetWindow<DatabaseWindow>("Database");
            wizard.titleContent = new GUIContent("Database", EditorGUIUtility.IconContent("d_PreMatCylinder").image);
        }

        public void SelectRepository(RepositoryData repo, int index)
        {
            Repository = repo;
            EditorPrefs.SetInt(DatabaseGeneratorPrefsKeys.RepositoryIndex, index);
        }

        void OnEnable()
        {
            toolbar = new DatabaseWindowToolbar(this);
            master = new DatabaseWindowMaster(this);
            detail = new DatabaseWindowDetail(this);
        }

        void OnGUI()
        {
            Rect start = position.SetPos(PADDING, PADDING);
            Rect startArea = start.MoveY(TOP_SIZEBAR - PADDING).ChangeHeight(-TOP_SIZEBAR - PADDING);

            Rect top = start.ChangeWidth(2).Move(-PADDING, -PADDING).SetHeight(TOP_SIZEBAR);
            Rect left = startArea.SetWidth(LEFT_SIZEBAR);
            Rect middle = startArea.SetWidth(1).MoveX(LEFT_SIZEBAR + 10);
            Rect right = startArea.MoveX(LEFT_SIZEBAR + 20).ChangeWidth(-LEFT_SIZEBAR - 30 - PADDING);

            toolbar.Draw(top);
            master.Draw(left);
            EditorGUI.DrawRect(middle, new Color(0.07843138f, 0.07843138f, 0.07843138f));
            detail.Draw(right);

            Repaint();
        }
    }

    public static class RectExtension
    {
        public static bool MouseHover(this Rect rect)
        {
            return rect.Contains(Event.current.mousePosition);
        }

        public static bool Clicked(this Rect rect)
        {
            return Event.current.type == EventType.MouseDown && rect.MouseHover();
        }

        public static Rect[] Flex(this Rect rect, params int[] weights)
        {
            float total = weights.Sum();
            float x = rect.x;

            return weights.Select(w =>
            {
                float width = rect.width * (w / total);
                Rect r = rect.SetWidth(width).MoveX(x - rect.x);
                x += width;
                return r;
            }).ToArray();
        }
    }

    public static class ReflectionUtility
    {
        public static Assembly[] GetGameAssemblies()
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Where(a =>
                {
                    var name = a.GetName().Name;
                    return !name.StartsWith("Unity") &&
                           !name.StartsWith("UnityEngine") &&
                           !name.StartsWith("UnityEditor") &&
                           !name.StartsWith("System") &&
                           !name.StartsWith("mscorlib") &&
                           !name.StartsWith("Mono.") &&
                           !name.StartsWith("netstandard");
                })
                .ToArray();
        }

        public static Type[] GetTypesWithAttribute<T>() where T : Attribute
        {
            return GetGameAssemblies()
                .SelectMany(assembly => assembly.GetTypes())
                .Where(type => type.IsDefined(typeof(T), true))
                .ToArray();
        }

        //public static IRepository<Data> GetInstanceProperty(Type type)
        //{
        //    if (type == null)
        //        throw new ArgumentNullException(nameof(type));

        //    PropertyInfo? property = null;
        //    var current = type;

        //    while (current != null)
        //    {
        //        // Recherche de la property statique "Instance"
        //        property = current.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);

        //        if (property != null) 
        //            break;

        //        current = current.BaseType;
        //    }

        //    if (property == null)
        //        throw new InvalidOperationException($"The static property 'Instance' does not exist on type {type.FullName}");

        //    // Lecture de la valeur de la property statique
        //    return property.GetValue(null);
        //}

        public static IReadOnlyRepository<Data> GetRepository(Type repositoryType)
        {
            if (repositoryType == null)
                throw new ArgumentNullException(nameof(repositoryType));

            // 1. Trouver la PropertyInfo "Instance" en remontant la hiérarchie
#nullable enable
            PropertyInfo? property = null;
#nullable disable
            var current = repositoryType;

            while (current != null)
            {
                property = current.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);

                if (property != null) 
                    break;
                
                current = current.BaseType;
            }

            if (property == null)
                throw new InvalidOperationException(
                    $"No static 'Instance' property found on {repositoryType.FullName}");

            // 2. Récupérer l'instance brute
            var instance = property.GetValue(null);

            if (instance == null)
                throw new InvalidOperationException($"'Instance' returned null for {repositoryType.FullName}");

            // 3. Vérifier que le type implémente bien IRepository<T> avec T : Data
            var repoInterface = instance.GetType().GetInterfaces()
                .FirstOrDefault(i =>
                    i.IsGenericType &&
                    i.GetGenericTypeDefinition() == typeof(IRepository<>) &&
                    typeof(Data).IsAssignableFrom(i.GetGenericArguments()[0])
                );

            if (repoInterface == null)
                throw new InvalidOperationException($"{repositoryType.FullName} does not implement IRepository<T> where T : Data");

            // 4. Cast possible grâce à la covariance (`out T`)
            return (IReadOnlyRepository<Data>)instance;
        }
    }

    public static class TextUtility
    {
        public static string NicifyName(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;

            // Retire le préfixe underscore/m_ commun en C#
            name = System.Text.RegularExpressions.Regex.Replace(name, @"^(m_|_)", "");

            // Insère un espace avant chaque majuscule (camelCase / PascalCase)
            name = System.Text.RegularExpressions.Regex.Replace(name, @"(?<=[a-z])(?=[A-Z])", " ");

            // Première lettre en majuscule
            return char.ToUpper(name[0]) + name.Substring(1);
        }
    }
}