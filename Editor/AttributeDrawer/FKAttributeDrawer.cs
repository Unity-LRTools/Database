using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LRT.Smith.Database.Editor
{
    [CustomPropertyDrawer(typeof(FKAttribute))]
    public class FKAttributeDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            FKAttribute fk = attribute as FKAttribute;

            IReadOnlyRepository<Data> repository = ReflectionUtility.GetRepository(fk.RepositoryType);

            List<string> ids = repository.GetAll().Select(e => e.id).ToList();
            int currentIndex = ids.FindIndex(id => id == property.stringValue);

            EditorGUI.BeginProperty(position, label, property);
            int selected = EditorGUI.Popup(position, label.text, currentIndex, ids.ToArray());
            property.stringValue = selected == -1 ? "" : ids[selected];
            EditorGUI.EndProperty();
        }
    }
}