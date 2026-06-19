using LRT.Utility;
using LRT.Utility.Editor;
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LRT.Smith.Database.Editor
{
    public class DatabaseWindowDetail
    {
        public const int HEADER_HEIGHT = 30;
        public static readonly Color grayShade = new Color(0.2196079f, 0.2196079f, 0.2196079f);
        public static readonly Color blackShade = new Color(0.07843138f, 0.07843138f, 0.07843138f);

        public DatabaseWindow window;

        private Vector2 _scroll;

        public DatabaseWindowDetail(DatabaseWindow window)
        {
            this.window = window;
        }

        public void Draw(Rect rect)
        {
            if (window.Repository == null)
            {
                DrawEmptyState(rect, "No database selected");
                return;
            }

            EnsureIdFieldIsFirst();

            float viewWidth = CalcViewWidth(rect);
            float totalHeight = CalcTotalHeight();
            int[] flexRatios = GetFlexRatios();

            // Zone scrollable = tout sauf le header
            Rect scrollArea = rect.MoveY(HEADER_HEIGHT).ChangeHeight(-HEADER_HEIGHT);
            Rect contentRect = new Rect(0, 0, viewWidth, totalHeight);

            _scroll = GUI.BeginScrollView(scrollArea, _scroll, contentRect);
            DrawEntries(viewWidth, totalHeight, flexRatios);
            GUI.EndScrollView();

            // Header sticky dessiné PAR-DESSUS la scrollview, décalé horizontalement
            GUI.BeginGroup(rect.SetHeight(HEADER_HEIGHT));
            Rect headerRect = new Rect(-_scroll.x, 0, viewWidth, HEADER_HEIGHT);
            DrawHeader(headerRect, flexRatios);
            DrawSeparator(new Rect(0, 0, rect.width, HEADER_HEIGHT));
            GUI.EndGroup();
        }

        // ── Layout helpers ────────────────────────────────────────────────────

        private float CalcViewWidth(Rect rect)
        {
            float totalFlex = window.Repository.header.Sum(h => h.Flex);
            float totalWidth = totalFlex * window.ColumnWidth;
            return Mathf.Max(totalWidth, rect.width);
        }

        private float CalcTotalHeight() =>
            window.Repository.Entries.Count * window.RowHeight;

        private int[] GetFlexRatios() =>
            window.Repository.header.Select(h => h.Flex).ToArray();

        // ── Header ────────────────────────────────────────────────────────────

        private void EnsureIdFieldIsFirst()
        {
            if (window.Repository.header[0].Name == "id") return;

            var last = window.Repository.header[window.Repository.header.Count - 1];
            window.Repository.header.RemoveAt(window.Repository.header.Count - 1);
            window.Repository.header.Insert(0, last);
        }

        private void DrawHeader(Rect headerRect, int[] flexRatios)
        {
            EditorGUI.DrawRect(headerRect, new Color(0.18f, 0.18f, 0.18f));
            Rect[] columns = headerRect.Flex(flexRatios);
            for (int i = 0; i < window.Repository.header.Count; i++)
                EditorGUI.LabelField(columns[i],
                    ObjectNames.NicifyVariableName(window.Repository.header[i].Name),
                    EditorStyles.boldLabel);
        }

        private void DrawSeparator(Rect rect) =>
            EditorGUI.DrawRect(new Rect(rect.x, rect.y + HEADER_HEIGHT, rect.width, 1f), blackShade);

        // ── Entries ───────────────────────────────────────────────────────────

        private void DrawEntries(float viewWidth, float totalHeight, int[] flexRatios)
        {
            if (window.Repository.Entries.Count == 0)
            {
                DrawEmptyState(new Rect(0, 0, viewWidth, window.RowHeight), "No entries in this database");
                return;
            }

            Rect lineRect = new Rect(0, 0, viewWidth, window.RowHeight);

            for (int i = 0; i < window.Repository.Entries.Count; i++)
            {
                DrawEntryRow(lineRect, flexRatios, i);
                lineRect = lineRect.MoveY(window.RowHeight);
            }
        }

        private void DrawEntryRow(Rect lineRect, int[] flexRatios, int index)
        {
            var entry = window.Repository.Entries[index];

            DrawRowBackground(lineRect, index);

            if (lineRect.Clicked())
                ShowContextMenu(entry);

            Rect[] columns = lineRect.Flex(flexRatios);

            for (int j = 0; j < window.Repository.fieldsInfo.Count; j++)
            {
                object value = window.Repository.fieldsInfo[j].GetValue(entry);

                FieldDrawerRegistry.Display(columns[j], "", window.Repository.fieldsInfo[j].FieldType, value);

                if (EditorPrefs.GetBool(DatabaseGeneratorPrefsKeys.ShowTooltip))
                    columns[j].Tooltip(value);
            }
        }

        private void DrawRowBackground(Rect lineRect, int index)
        {
            if (index % 2 == 0)
                EditorGUI.DrawRect(lineRect, grayShade * 1.05f);
            if (lineRect.MouseHover())
                EditorGUI.DrawRect(lineRect, grayShade * 0.95f);
        }

        // ── Misc ──────────────────────────────────────────────────────────────

        private void DrawEmptyState(Rect rect, string message)
        {
            EditorGUI.LabelField(rect, message, CustomGUIStyle.Label(alignment: TextAnchor.MiddleCenter, fontStyle: FontStyle.Bold));
        }

        public void ShowContextMenu(object entry)
        {
            GenericMenu menu = new GenericMenu();

            menu.AddItem(new GUIContent("Update"), false, () => DatabaseEntryWizard.Open(window.Repository.dataType, entry, (updatedEntry) => window.Repository.Upsert(updatedEntry)));
            menu.AddItem(new GUIContent("Duplicate"), false, () =>  window.Repository.Duplicate(entry));
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Delete"), false, () => window.Repository.Delete((string)window.Repository.fieldsInfo[0].GetValue(entry)));

            menu.ShowAsContext();
        }
    }
}
