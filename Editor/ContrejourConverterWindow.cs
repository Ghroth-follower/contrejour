using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Ghroth.Contrejour.ContrejourConverter;
using static Ghroth.Contrejour.ContrejourText;
using Object = UnityEngine.Object;

namespace Ghroth.Contrejour
{
    /// <summary>Options, one-click menus and the report of the lilToon converter</summary>
    internal class ContrejourConverterWindow : EditorWindow
    {
        private const string OptionsKey = "com.ghroth.contrejour.converter";

        [SerializeField] private Options options = new();
        [SerializeField] private List<Object> targets = new();
        [SerializeField] private Report report = new();
        [SerializeField] private Vector2 scroll;
        [SerializeField] private bool[] opened = {false, true, true, false};

        [MenuItem("Tools/Contrejour/lilToon 转换器", false, 20)]
        private static void Open() => Show(Selection.objects.Where(IsTarget));

        [MenuItem("Assets/Contrejour/一键转换 lilToon 材质", false, 1100)]
        private static void ConvertAssets()
        {
            var window = Show(Selection.objects.Where(IsTarget));
            window.Run();
        }

        [MenuItem("Assets/Contrejour/一键转换 lilToon 材质", true)]
        private static bool CanConvertAssets() => Selection.objects.Any(IsTarget);

        [MenuItem("GameObject/Contrejour/一键转换 lilToon（整个 Avatar）", false, 20)]
        private static void ConvertObjects(MenuCommand command)
        {
            if (ContrejourPlus.Repeated(command)) return;
            var roots = new HashSet<Object>();
            foreach (var selected in Selection.gameObjects)
            {
                var root = AvatarOf(selected);
                if (root != selected && !EditorUtility.DisplayDialog("Contrejour", T($"\"{selected.name}\" 属于 Avatar \"{root.name}\"。\n转换整个 Avatar 才能同时处理切换材质的动画。",
                    $"\"{selected.name}\" belongs to \"{root.name}\". Material swap animations are only handled when the whole avatar is converted."), T("转换整个 Avatar", "Whole avatar"), T("只转换选中的物体", "Selection only")))
                    root = selected;
                roots.Add(root);
            }
            if (roots.Count > 0) Show(roots).Run();
        }

        [MenuItem("GameObject/Contrejour/还原为转换前的材质", false, 21)]
        private static void RestoreObjects(MenuCommand command)
        {
            if (ContrejourPlus.Repeated(command)) return;
            int count = Selection.gameObjects.Sum(o => Restore(AvatarOf(o)));
            EditorUtility.DisplayDialog("Contrejour", count > 0
                ? T($"已还原 {count} 处引用。转换出来的文件还在项目里，再次转换会直接沿用。", $"Restored {count} reference(s). The converted files are kept.")
                : T("没有找到可以还原的内容。", "Nothing to restore."), "OK");
        }

        /// <summary>Closest parent with an avatar descriptor, else the outermost one with an Animator, else the object itself</summary>
        private static GameObject AvatarOf(GameObject go)
        {
            GameObject animator = null;
            for (var t = go.transform; t; t = t.parent)
            {
                foreach (var component in t.GetComponents<Component>())
                    if (component && component.GetType().Name == "VRCAvatarDescriptor") return t.gameObject;
                if (t.GetComponent<Animator>()) animator = t.gameObject;
            }
            return animator ? animator : go;
        }

        private static bool IsTarget(Object o) =>
            o is Material || o is GameObject go && go.scene.IsValid() || o && AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(o));

        private static ContrejourConverterWindow Show(IEnumerable<Object> targets)
        {
            var window = GetWindow<ContrejourConverterWindow>();
            window.titleContent = new GUIContent(T("lilToon 转换器", "lilToon Converter"));
            window.minSize = new Vector2(420, 360);
            var list = targets.ToList();
            if (list.Count > 0) window.targets = list;
            return window;
        }

        private void OnEnable() => JsonUtility.FromJsonOverwrite(EditorPrefs.GetString(OptionsKey, "{}"), options);

        private void Run()
        {
            report = new Report();
            try
            {
                var materials = targets.OfType<Material>().ToList();
                foreach (var target in targets.Where(t => t && !(t is Material) && !(t is GameObject)))
                    materials.AddRange(AssetDatabase.FindAssets("t:Material", new[] {AssetDatabase.GetAssetPath(target)})
                        .Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).Where(IsLilToon));
                if (materials.Count > 0) report.entries.AddRange(ConvertMaterials(materials, options).entries);

                for (int i = 0; i < targets.Count; i++)
                {
                    if (!(targets[i] is GameObject root)) continue;
                    report.entries.AddRange(ConvertObject(root, options, out var result).entries);
                    targets[i] = result;
                }
                if (report.entries.Count == 0) report.Add(Level.Notice, "Contrejour", null, T("选中的内容里没有 lilToon 材质。", "The selection contains no lilToon material."));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                report.Add(Level.Warning, T("转换中断", "Interrupted"), null, T("出错了，详细信息在 Console。原文件没有被修改，场景可以用 Ctrl+Z 撤销。\n", "Stopped by an error, see the Console. Original files are untouched.\n") + e.Message);
            }
            Repaint();
        }

        private void OnGUI()
        {
            DrawTargets();
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.Space();
            options.lilStyle = EditorGUILayout.Popup(T("转换后的风格", "Style"), options.lilStyle ? 1 : 0, new[] {T("Contrejour（推荐）", "Contrejour"), T("lilToon（与原版一致）", "lilToon (same as before)")}) == 1;
            options.copyObject = EditorGUILayout.ToggleLeft(T("复制一个 Avatar 再转换，原来的隐藏保留", "Convert a duplicate of the avatar and hide the original"), options.copyObject);
            options.extraSlots = EditorGUILayout.ToggleLeft(T("开启额外插槽（MatCap×2、自发光×2、闪粉×1）", "Enable extra slots (2 matcaps, 2 emissions, 1 glitter)"), options.extraSlots);
            options.overwrite = EditorGUILayout.ToggleLeft(T("重新转换以前转过的材质（会丢掉在新材质上的调整）", "Redo materials that were converted before (discards your changes)"), options.overwrite);
            if (EditorGUI.EndChangeCheck()) EditorPrefs.SetString(OptionsKey, JsonUtility.ToJson(options));

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(!targets.Any(t => t)))
                if (GUILayout.Button(T("开始转换", "Convert"), GUILayout.Height(28)))
                {
                    Run();
                    GUIUtility.ExitGUI();
                }
            DrawReport();
        }

        private void DrawTargets()
        {
            EditorGUILayout.LabelField(T("转换对象（场景里的 Avatar、材质或文件夹，可以拖进来）", "Avatars in the scene, materials or folders. Drop them here."), EditorStyles.boldLabel);
            for (int i = 0; i < targets.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                targets[i] = EditorGUILayout.ObjectField(targets[i], typeof(Object), true);
                bool remove = GUILayout.Button("×", GUILayout.Width(22));
                EditorGUILayout.EndHorizontal();
                if (remove) targets.RemoveAt(i--);
                else if (targets[i] && !IsTarget(targets[i])) EditorGUILayout.HelpBox(T("预制体请先拖进场景再转换。", "Put prefabs into the scene first."), MessageType.Warning);
            }
            var added = EditorGUILayout.ObjectField(null, typeof(Object), true);
            if (added && !targets.Contains(added)) targets.Add(added);

            var current = Event.current;
            if (current.type != EventType.DragUpdated && current.type != EventType.DragPerform) return;
            var dropped = DragAndDrop.objectReferences.Where(IsTarget).ToList();
            if (dropped.Count == 0) return;
            DragAndDrop.visualMode = DragAndDropVisualMode.Link;
            if (current.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                targets.AddRange(dropped.Where(o => !targets.Contains(o)));
            }
            current.Use();
        }

        private void DrawReport()
        {
            if (report.entries.Count == 0) return;
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(T("转换报告", "Report"), EditorStyles.boldLabel);
            var pairs = report.entries.Where(e => e.source is Material && e.result is Material).Select(e => ((Material)e.source, (Material)e.result)).Distinct().ToList();
            using (new EditorGUI.DisabledScope(pairs.Count == 0))
                if (GUILayout.Button(T("新旧对比", "Compare"), GUILayout.Width(90))) ContrejourCompare.Show(pairs);
            if (GUILayout.Button(T("复制文字", "Copy text"), GUILayout.Width(90))) EditorGUIUtility.systemCopyBuffer = AsText();
            EditorGUILayout.EndHorizontal();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var level in new[] {Level.Warning, Level.Skipped, Level.Notice, Level.Converted})
            {
                var entries = report.entries.Where(e => e.level == level).ToList();
                if (entries.Count == 0) continue;
                opened[(int)level] = EditorGUILayout.Foldout(opened[(int)level], $"{Title(level)}（{entries.Count}）", true);
                if (!opened[(int)level]) continue;
                foreach (var entry in entries)
                {
                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                    EditorGUILayout.BeginHorizontal();
                    if (entry.source) EditorGUILayout.ObjectField(entry.source, typeof(Object), true);
                    else EditorGUILayout.LabelField(entry.title);
                    if (entry.result) EditorGUILayout.ObjectField(entry.result, typeof(Object), true);
                    EditorGUILayout.EndHorizontal();
                    foreach (var note in entry.notes) EditorGUILayout.LabelField(note, EditorStyles.wordWrappedMiniLabel);
                    EditorGUILayout.EndVertical();
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private static string Title(Level level) => level switch
        {
            Level.Converted => T("已转换", "Converted"),
            Level.Notice => T("已转换，有默认关闭的功能或提示", "Converted, with features that are off by default"),
            Level.Warning => T("需要留意", "Needs attention"),
            _ => T("没有转换", "Not converted"),
        };

        private string AsText() => string.Join("\n", report.entries.OrderByDescending(e => e.level)
            .Select(e => $"[{Title(e.level)}] {e.title}" + string.Concat(e.notes.Select(n => "\n    " + n))));
    }
}
