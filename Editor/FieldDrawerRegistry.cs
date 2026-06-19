using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace LRT.Utility
{
    public static class FieldDrawerRegistry
    {
        public readonly struct DrawerEntry
        {
            public readonly Action<string, object> LayoutDisplay;
            public readonly Action<Rect, string, object> FixedDisplay;

            public DrawerEntry(Action<string, object> layoutDisplay, Action<Rect, string, object> fixedDisplay)
            {
                LayoutDisplay = layoutDisplay;
                FixedDisplay = fixedDisplay;
            }
        }

        private static readonly Dictionary<Type, DrawerEntry> _drawers = new();
        private static readonly List<DrawerEntryFallbackStruct> _fallbacks = new();
        private static readonly Dictionary<IList, (ReorderableList List, Vector2 Scroll)> _listCache = new();

        private static GUIStyle centeredField = new GUIStyle(EditorStyles.wordWrappedLabel) { alignment = TextAnchor.MiddleLeft };

        static FieldDrawerRegistry() => RegisterDefaults();

        // ─── Registration ────────────────────────────────────────────────────────

        public static void Register<T>(Action<string, T> layoutDisplay, Action<Rect, string, T> fixedDisplay)
        {
            _drawers[typeof(T)] = new DrawerEntry(
                (label, value) => layoutDisplay(label, value is T t ? t : default),
                (rect, label, value) => fixedDisplay(rect, label, value is T t ? t : default)
            );
        }

        public static void RegisterFallback(Predicate<Type> matches, Action<string, Type, object> layoutDisplay, Action<Rect, string, Type, object> fixedDisplay)
        {
            _fallbacks.Add(new DrawerEntryFallbackStruct(matches, layoutDisplay, fixedDisplay));
        }

        // ─── Display ─────────────────────────────────────────────────────────────

        public static void Display(string label, Type type, object value)
        {
            string niceName = ObjectNames.NicifyVariableName(label);
            if (TryGetEntry(type, out var entry))
                entry.LayoutDisplay(niceName, value);
            else
                UnsupportedDisplay(niceName, type, value);
        }

        public static void Display(Rect rect, string label, Type type, object value)
        {
            string niceName = ObjectNames.NicifyVariableName(label);
            if (TryGetEntry(type, out var entry))
                entry.FixedDisplay(rect, niceName, value);
            else
                UnsupportedDisplay(rect, niceName, type, value);
        }

        // ─── Internals ───────────────────────────────────────────────────────────

        private static bool TryGetEntry(Type type, out DrawerEntry entry)
        {
            if (_drawers.TryGetValue(type, out entry))
                return true;

            foreach (var (matches, layoutDisplay, fixedDisplay) in _fallbacks)
            {
                if (!matches(type)) continue;

                entry = new DrawerEntry(
                    (label, value) => layoutDisplay(label, type, value),
                    (rect, label, value) => fixedDisplay(rect, label, type, value)
                );
                return true;
            }

            entry = default;
            return false;
        }

        private static void UnsupportedDisplay(string label, Type type, object value)
        {
            EditorGUILayout.LabelField(label, value?.ToString() ?? "No Value");
        }

        private static void UnsupportedDisplay(Rect rect, string label, Type type, object value)
        {
            EditorGUI.LabelField(rect, label, value?.ToString() ?? "No Value");
        }

        // ─── Defaults ────────────────────────────────────────────────────────────

        private static void RegisterDefaults()
        {
            #region Primitives CSharp Types
            Register<string>(
                (label, v) => EditorGUILayout.LabelField(label, v ?? "", centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v ?? "", centeredField));

            Register<int>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<float>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<bool>(
                (label, v) => EditorGUILayout.LabelField(label, v ? "True" : "False"),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v ? "True" : "False"));

            Register<byte>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<sbyte>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<short>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<ushort>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<uint>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<ulong>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<char>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<decimal>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));
            #endregion

            #region Unity Types
            Register<Color>(
                (label, v) => { EditorGUI.BeginDisabledGroup(true); EditorGUILayout.ColorField(label, v); EditorGUI.EndDisabledGroup(); },
                (rect, label, v) => { EditorGUI.BeginDisabledGroup(true); EditorGUI.ColorField(rect.Shrink(0, rect.height * 0.2f), label, v); EditorGUI.EndDisabledGroup(); });

            Register<Vector2>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<Vector3>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<Rect>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<Bounds>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<Vector2Int>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<Vector3Int>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<RectInt>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<BoundsInt>(
                (label, v) => EditorGUILayout.LabelField(label, v.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.ToString(), centeredField));

            Register<Quaternion>(
                (label, v) => EditorGUILayout.LabelField(label, v.eulerAngles.ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, v.eulerAngles.ToString(), centeredField));

            Register<AnimationCurve>(
                (label, v) => { EditorGUI.BeginDisabledGroup(true); EditorGUILayout.CurveField(label, v ?? new AnimationCurve()); EditorGUI.EndDisabledGroup(); },
                (rect, label, v) => { EditorGUI.BeginDisabledGroup(true); EditorGUI.CurveField(rect, label, v ?? new AnimationCurve()); EditorGUI.EndDisabledGroup(); });

            Register<Gradient>(
                (label, v) => { EditorGUI.BeginDisabledGroup(true); EditorGUILayout.GradientField(label, v ?? new Gradient()); EditorGUI.EndDisabledGroup(); },
                (rect, label, v) => { EditorGUI.BeginDisabledGroup(true); EditorGUI.GradientField(rect, label, v ?? new Gradient()); EditorGUI.EndDisabledGroup(); });

            Register<LayerMask>(
                (label, v) => EditorGUILayout.LabelField(label, ((LayerMask)v).ToString(), centeredField),
                (rect, label, v) => EditorGUI.LabelField(rect, label, ((LayerMask)v).ToString(), centeredField));

            RegisterFallback(
                t => t.IsEnum,
                (label, type, value) => EditorGUILayout.LabelField(label, value?.ToString() ?? "", centeredField),
                (rect, label, type, value) => EditorGUI.LabelField(rect, label, value?.ToString() ?? "", centeredField));

            RegisterFallback(
                t => typeof(IList).IsAssignableFrom(t),
                (label, type, value) => GUIListLayout(value),
                (rect, label, type, value) => GUIList(rect, value));

            RegisterFallback(
                t => typeof(UnityEngine.Object).IsAssignableFrom(t),
                (label, type, value) => { EditorGUI.BeginDisabledGroup(true); EditorGUILayout.ObjectField(label, value as UnityEngine.Object, type, false); EditorGUI.EndDisabledGroup(); },
                (rect, label, type, value) => { EditorGUI.BeginDisabledGroup(true); EditorGUI.ObjectField(rect, label, value as UnityEngine.Object, type, false); EditorGUI.EndDisabledGroup(); });
            #endregion
        }

        private static void GUIList(Rect rect, object value)
        {
            if (value is not IList list) 
                return;

            if (!_listCache.TryGetValue(list, out var cached))
            {
                var elementType = list.GetType().GetGenericArguments().FirstOrDefault() ?? typeof(object);

                cached.List = new ReorderableList(
                    list,
                    elementType,
                    draggable: false,
                    displayHeader: false,
                    displayAddButton: false,
                    displayRemoveButton: false);

                cached.List.onSelectCallback = _ => { _.index = -1; };
                cached.List.drawElementCallback = (rect, index, isActive, isFocused) =>
                {
                        EditorGUI.LabelField(rect, $"[{index}] " + list[index]?.ToString() ?? "");
                };

                cached.Scroll = Vector2.zero;
                _listCache[list] = cached;
            }

            Rect paddedRect = rect.MoveY(5).ChangeHeight(-10);

            var listHeight = cached.List.GetHeight();
            var scrollRect = paddedRect;
            var viewRect = new Rect(0, 0, paddedRect.width - 15f, cached.List.GetHeight() - EditorGUIUtility.singleLineHeight);

            cached.Scroll = GUI.BeginScrollView(scrollRect, cached.Scroll, viewRect);
            cached.List.DoList(new Rect(0, 0, paddedRect.width - 15f, listHeight - EditorGUIUtility.singleLineHeight));
            GUI.EndScrollView();
            
            _listCache[list] = cached;
        }

        private static void GUIListLayout(object value)
        {
            if (value is not IList list) 
                return;

            if (!_listCache.TryGetValue(list, out var cached))
            {
                var elementType = list.GetType().GetGenericArguments().FirstOrDefault() ?? typeof(object);

                cached.List = new ReorderableList(
                    list,
                    elementType,
                    draggable: false,
                    displayHeader: false,
                    displayAddButton: false,
                    displayRemoveButton: false);

                cached.List.onSelectCallback = _ => { _.index = -1; };
                cached.List.drawElementCallback = (rect, index, isActive, isFocused) =>
                {
                        EditorGUI.LabelField(rect, $"[{index}] " + list[index]?.ToString() ?? "");
                };

                cached.Scroll = Vector2.zero;
                _listCache[list] = cached;
            }

            float height = Mathf.Min(list.Count * EditorGUIUtility.singleLineHeight, 120f);

            cached.Scroll = GUILayout.BeginScrollView(cached.Scroll, GUILayout.Height(height));
            cached.List.DoLayoutList();
            GUILayout.EndScrollView();

            _listCache[list] = cached;
        }
    }

    internal struct DrawerEntryFallbackStruct
    {
        public Predicate<Type> matches;
        public Action<string, Type, object> displayLayout;
        public Action<Rect, string, Type, object> displayFixed;

        public DrawerEntryFallbackStruct(Predicate<Type> matches, Action<string, Type, object> displayLayout, Action<Rect, string, Type, object> displayFixed)
        {
            this.matches = matches;
            this.displayLayout = displayLayout;
            this.displayFixed = displayFixed;
        }

        public void Deconstruct(out Predicate<Type> item1, out Action<string, Type, object> item2, out Action<Rect, string, Type, object> item3)
        {
            item1 = matches;
            item2 = displayLayout;
            item3 = displayFixed;
        }
    }
}