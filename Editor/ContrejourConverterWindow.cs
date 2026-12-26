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

        [MenuItem(ContrejourMenu.Tools + ContrejourMenu.Converter, false, 20)]
        private static void Open() => Show(Selection.objects.Where(IsTarget));

        [MenuItem(ContrejourMenu.Assets + ContrejourMenu.ConvertMaterials, false, 1100)]
        private static void ConvertAssets()
        {
            var window = Show(Selection.objects.Where(IsTarget));
            window.Run();
        }

        [MenuItem(ContrejourMenu.Assets + ContrejourMenu.ConvertMaterials, true)]
        private static bool CanConvertAssets() => Selection.objects.Any(IsTarget);

        [MenuItem(ContrejourMenu.Object + ContrejourMenu.ConvertAvatar, false, 20)]
        private static void ConvertObjects(MenuCommand command)
        {
            if (ContrejourPlus.Repeated(command)) return;
            var roots = new HashSet<Object>();
            foreach (var selected in Selection.gameObjects)
            {
                var root = AvatarOf(selected);
                if (root != selected && !EditorUtility.DisplayDialog("Contrejour", T($"\"{selected.name}\" 属于 Avatar \"{root.name}\"。\n转换整个 Avatar 才能同时处理切换材质的动画。", $"\"{selected.name}\" belongs to the avatar \"{root.name}\".\nAnimations that swap materials are only handled when the whole avatar is converted.", $"\"{selected.name}\" はアバター \"{root.name}\" の一部です。\nマテリアルを切り替えるアニメーションは、アバター全体を変換したときだけ処理されます。"), T("转换整个 Avatar", "Whole avatar", "アバター全体を変換"), T("只转换选中的物体", "Selection only", "選択したものだけ")))
                    root = selected;
                roots.Add(root);
            }
            if (roots.Count > 0) Show(roots).Run();
        }

        [MenuItem(ContrejourMenu.Object + ContrejourMenu.Restore, false, 21)]
        private static void RestoreObjects(MenuCommand command)
        {
            if (ContrejourPlus.Repeated(command)) return;
            int count = Selection.gameObjects.Sum(o => Restore(AvatarOf(o)));
            EditorUtility.DisplayDialog("Contrejour", count > 0
                ? T($"已还原 {count} 处引用。转换出来的文件还在项目里，再次转换会直接沿用。", $"Restored {count} reference(s). The converted files are kept and will be reused if you convert again.", $"{count} か所の参照を戻しました。変換後のファイルは残っており、再変換時にそのまま使われます。")
                : T("没有找到可以还原的内容。", "Nothing to restore.", "元に戻せるものはありませんでした。"), "OK");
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
            window.titleContent = new GUIContent(T("lilToon 转换器", "lilToon Converter", "lilToon 変換ツール"));
            window.minSize = new Vector2(420, 360);
            var list = targets.ToList();
            if (list.Count > 0) window.targets = list;
            return window;
        }

        private void OnEnable() => JsonUtility.FromJsonOverwrite(EditorPrefs.GetString(OptionsKey, "{}"), options);

        /// <summary>Lets the user decide about the originals. Returns false to cancel.</summary>
        private bool AskAboutOriginals()
        {
            var roots = targets.OfType<GameObject>().Where(t => t && new ContrejourAvatarScan(t).materials.Any(IsLilToon)).ToList();
            if (roots.Count == 0) return true;
            var names = string.Join("\n", roots.Take(8).Select(r => "・" + r.name)) + (roots.Count > 8 ? "\n…" : "");
            int answer = EditorUtility.DisplayDialogComplex(T("要保留原版模型吗？", "Keep the original model?", "元のモデルを残しますか？"),
                names + "\n\n" + T("保留原版：转换后的模型作为克隆出现在场景里，原版不改动，只是隐藏。\n\n不保留：直接在这个模型上转换。之后可以用 Ctrl+Z 或右键菜单里的“还原为转换前的材质”恢复。\n\n无论选哪个，原来的材质和动画文件都不会被修改。",
                    "Keep: the converted model appears as a clone in the scene. The original is not changed, only hidden.\n\nDo not keep: this model itself is converted. Ctrl+Z or \"Restore Original Materials\" in the right-click menu brings it back.\n\nOriginal material and animation files are never modified.",
                    "残す：変換後のモデルはクローンとしてシーンに追加されます。元のモデルは変更せず、非表示にするだけです。\n\n残さない：このモデル自体を変換します。Ctrl+Z または右クリックメニューの「Restore Original Materials」で元に戻せます。\n\nどちらの場合も、元のマテリアルとアニメーションのファイルは変更しません。"),
                T("保留原版（推荐）", "Keep (recommended)", "残す（推奨）"), T("取消", "Cancel", "キャンセル"), T("不保留，直接转换", "Do not keep", "残さない"));
            options.keepOriginal = answer == 0;
            return answer != 1;
        }

        private void Run()
        {
            if (!AskAboutOriginals()) return;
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
                    Selection.activeGameObject = result;
                }
                if (report.entries.Count == 0) report.Add(Level.Notice, "Contrejour", null, T("选中的内容里没有 lilToon 材质。", "The selection contains no lilToon material.", "選択したものに lilToon マテリアルはありません。"));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                report.Add(Level.Warning, T("转换中断", "Interrupted", "変換が中断されました"), null, T("出错了，详细信息在 Console。原文件没有被修改，场景可以用 Ctrl+Z 撤销。\n", "Stopped by an error, see the Console. The original files are untouched, changes to the scene can be undone with Ctrl+Z.\n", "エラーが発生しました。詳細は Console を確認してください。元のファイルは変更されておらず、シーンの変更は Ctrl+Z で戻せます。\n") + e.Message);
            }
            Repaint();
        }

        private void OnGUI()
        {
            DrawLanguage();
            EditorGUILayout.Space();
            DrawTargets();
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.Space();
            options.lilStyle = EditorGUILayout.Popup(T("转换后的风格", "Style after conversion", "変換後のスタイル"), options.lilStyle ? 1 : 0, new[] {T("Contrejour（推荐）", "Contrejour (recommended)", "Contrejour（推奨）"), T("lilToon（与原版一致）", "lilToon (same as the original)", "lilToon（元と同じ）")}) == 1;
            options.extraSlots = EditorGUILayout.ToggleLeft(T("开启额外插槽（MatCap×2、自发光×2、闪粉×1）", "Enable extra slots (2 matcaps, 2 emissions, 1 glitter)", "追加スロットを有効にする（MatCap×2、発光×2、ラメ×1）"), options.extraSlots);
            options.overwrite = EditorGUILayout.ToggleLeft(T("重新转换以前转过的材质（会丢掉在新材质上的调整）", "Convert materials again that were converted before (discards your changes)", "変換済みのマテリアルも再変換する（調整内容は失われます）"), options.overwrite);
            if (EditorGUI.EndChangeCheck()) EditorPrefs.SetString(OptionsKey, JsonUtility.ToJson(options));

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(!targets.Any(t => t)))
                if (GUILayout.Button(T("开始转换", "Convert", "変換"), GUILayout.Height(28)))
                {
                    Run();
                    GUIUtility.ExitGUI();
                }
            DrawReport();
        }

        private void DrawTargets()
        {
            EditorGUILayout.LabelField(T("转换对象（场景里的 Avatar、材质或文件夹，可以拖进来）", "Avatars in the scene, materials or folders. Drop them here.", "変換対象（シーン内のアバター、マテリアル、フォルダー。ドラッグで追加できます）"), EditorStyles.boldLabel);
            for (int i = 0; i < targets.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                targets[i] = EditorGUILayout.ObjectField(targets[i], typeof(Object), true);
                bool remove = GUILayout.Button("×", GUILayout.Width(22));
                EditorGUILayout.EndHorizontal();
                if (remove) targets.RemoveAt(i--);
                else if (targets[i] && !IsTarget(targets[i])) EditorGUILayout.HelpBox(T("预制体请先拖进场景再转换。", "Put prefabs into the scene first.", "プレハブは先にシーンに配置してください。"), MessageType.Warning);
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
            EditorGUILayout.LabelField(T("转换报告", "Report", "変換レポート"), EditorStyles.boldLabel);
            var pairs = report.entries.Where(e => e.source is Material && e.result is Material).Select(e => ((Material)e.source, (Material)e.result)).Distinct().ToList();
            using (new EditorGUI.DisabledScope(pairs.Count == 0))
                if (GUILayout.Button(T("新旧对比", "Compare", "新旧比較"), GUILayout.Width(90))) ContrejourCompare.Show(pairs);
            if (GUILayout.Button(T("复制文字", "Copy text", "テキストをコピー"), GUILayout.Width(110))) EditorGUIUtility.systemCopyBuffer = AsText();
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
            Level.Converted => T("已转换", "Converted", "変換済み"),
            Level.Notice => T("已转换，有默认关闭的功能或提示", "Converted, with notes or features that are off by default", "変換済み（既定でオフの機能または注意点あり）"),
            Level.Warning => T("需要留意", "Needs attention", "要確認"),
            _ => T("没有转换", "Not converted", "変換していません"),
        };

        private string AsText() => string.Join("\n", report.entries.OrderByDescending(e => e.level)
            .Select(e => $"[{Title(e.level)}] {e.title}" + string.Concat(e.notes.Select(n => "\n    " + n))));
    }
}
