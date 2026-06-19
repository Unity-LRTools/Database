using LRT.Utility;
using LRT.Utility.Editor;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LRT.Smith.Database.Editor
{
    public class DatabaseWindowToolbar
    {
        private DatabaseWindow window;
        private GUIStyle labelStyle;

        public Dictionary<string, Action> toolbarStrings = new Dictionary<string, Action>();

        private const float MIN_FLEX_SIZE = 50f;
        private const float MAX_FLEX_SIZE = 300f;
        private const float MIN_HEIGHT_SIZE = 18f;
        private const float MAX_HEIGHT_SIZE = 120f;

        public DatabaseWindowToolbar(DatabaseWindow database)
        {
            this.window = database;

            toolbarStrings.Add("Preferences", OpenPreferences);
        }

        //public void Draw(Rect rect)
        //{
        //    EditorGUI.DrawRect(rect, new Color(0.2352941f, 0.2352941f, 0.2352941f));
        //    float x = rect.x;

        //    foreach (var kvp in toolbarStrings)
        //    {
        //        float width = EditorStyles.label.CalcSize(new GUIContent(kvp.Key)).x + 10;
        //        Rect btnRect = new Rect(x, rect.y, width, DatabaseWindow.TOP_SIZEBAR);
        //        labelStyle ??= CustomGUIStyle.Label(alignment: TextAnchor.MiddleCenter);

        //        if (btnRect.MouseHover())
        //            EditorGUI.DrawRect(btnRect, Color.white * 0.35f);

        //        if (GUI.Button(btnRect, kvp.Key, labelStyle))
        //        {
        //            kvp.Value();
        //        }

        //        x += width;
        //    }

        //    Rect sliderRectW = new Rect(rect.xMax - 150, rect.y, 140, DatabaseWindow.TOP_SIZEBAR);
        //    Rect labelRectW = sliderRectW.MoveX(-40).SetWidth(40);
        //    window.ColumnWidth = GUI.HorizontalSlider(sliderRectW.MoveY(3), window.ColumnWidth, MIN_FLEX_SIZE, MAX_FLEX_SIZE);
        //    EditorGUI.LabelField(labelRectW, "Width");

        //    Rect sliderRectH = sliderRectW.MoveX(-sliderRectW.width - 40);
        //    Rect labelRectH = sliderRectH.MoveX(-40).SetWidth(40);
        //    window.RowHeight = GUI.HorizontalSlider(sliderRectH.MoveY(3), window.RowHeight, MIN_HEIGHT_SIZE, MAX_HEIGHT_SIZE);
        //    EditorGUI.LabelField(labelRectH, "Height");
        //}

        public void Draw(Rect rect)
        {
            EditorGUI.DrawRect(rect, new Color(0.2352941f, 0.2352941f, 0.2352941f));

            Rect remaining = rect;

            // ── Droite → Gauche ──────────────────────────────────────────────
            if (window.Repository != null)
            {
                DrawButton(TakeFromRight(ref remaining, 80), "Create", OpenCreateWizard);
                DrawSlider(TakeFromRight(ref remaining, 120), "Width", () => window.ColumnWidth, (value) => window.ColumnWidth = value, MIN_FLEX_SIZE, MAX_FLEX_SIZE);
                DrawSlider(TakeFromRight(ref remaining, 120), "Height", () => window.RowHeight, (value) => window.RowHeight = value, MIN_HEIGHT_SIZE, MAX_HEIGHT_SIZE);
            }

            // ── Gauche → Droite ──────────────────────────────────────────────
            foreach (var kvp in toolbarStrings)
            {
                float width = EditorStyles.label.CalcSize(new GUIContent(kvp.Key)).x + 10;
                DrawButton(TakeFromLeft(ref remaining, width), kvp.Key, kvp.Value);
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private void DrawButton(Rect rect, string label, Action onClick)
        {
            labelStyle ??= CustomGUIStyle.Label(alignment: TextAnchor.MiddleCenter);

            if (rect.MouseHover())
                EditorGUI.DrawRect(rect, Color.white * 0.35f);

            if (GUI.Button(rect, label, labelStyle))
                onClick?.Invoke();
        }

        private void DrawSlider(Rect rect, string label, Func<float> getValue, Action<float> setValue, float min, float max)
        {
            Rect labelRect = TakeFromLeft(ref rect, 40);
            Rect sliderRect = rect;

            EditorGUI.LabelField(labelRect, label);
            setValue(GUI.HorizontalSlider(sliderRect.MoveY(3), getValue(), min, max));
        }

        private static Rect TakeFromLeft(ref Rect rect, float width)
        {
            Rect taken = new Rect(rect.x, rect.y, width, rect.height);
            rect = new Rect(rect.x + width, rect.y, rect.width - width, rect.height);
            return taken;
        }

        private static Rect TakeFromRight(ref Rect rect, float width)
        {
            Rect taken = new Rect(rect.xMax - width, rect.y, width, rect.height);
            rect = new Rect(rect.x, rect.y, rect.width - width, rect.height);
            return taken;
        }

        public void OpenPreferences()
        {
            DatabaseGeneratorPreferencesWizard.Open();
        }

        public void OpenCreateWizard()
        {
            DatabaseEntryWizard.Open(window.Repository.dataType, null, newEntry => window.Repository.Create(newEntry));
        }
    }
}
