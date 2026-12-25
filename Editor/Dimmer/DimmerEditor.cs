using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ghroth.Contrejour.Dimmer
{
    [CustomEditor(typeof(ContrejourDimmer))]
    internal sealed class DimmerEditor : Editor
    {
        private const string MenuPath = "GameObject/Contrejour/添加调光菜单";

        /// <summary>Set by the Modular Avatar part of the plugin. Lets the user pick where the menu goes.</summary>
        internal static Action<ContrejourDimmer> SelectMenu;

        private bool _dirty = true;
        private bool _showProblems;
        private Transform _root;
        private Component _llc;
        private int _duplicates;
        private readonly Dictionary<ShaderFamily, int> _counts = new Dictionary<ShaderFamily, int>();
        private readonly List<(Renderer renderer, string text)> _problems = new List<(Renderer, string)>();

        private void OnEnable()
        {
            _dirty = true;
            EditorApplication.hierarchyChanged += RequestRefresh;
            Undo.undoRedoPerformed += RequestRefresh;
        }

        private void OnDisable()
        {
            EditorApplication.hierarchyChanged -= RequestRefresh;
            Undo.undoRedoPerformed -= RequestRefresh;
        }

        private void RequestRefresh() => _dirty = true;

        public override void OnInspectorGUI()
        {
            var dimmer = (ContrejourDimmer)target;
            if (_dirty && Event.current.type == EventType.Layout) Analyze(dimmer);

            DrawRequirements();
            if (!_root) EditorGUILayout.HelpBox("请把这个组件放在 Avatar（带 VRC Avatar Descriptor 的物体）自身或它的子物体上。", MessageType.Error);
            if (_duplicates > 0) EditorGUILayout.HelpBox("这个 Avatar 上有多个调光组件，只有第一个会生效，请删掉多余的。", MessageType.Warning);
            DrawLlc();

            serializedObject.Update();
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.LabelField("菜单", EditorStyles.boldLabel);
            Field("menuName", "菜单名称", "");
            Field("menuIcon", "菜单图标", "可以留空");
            Field("masterToggle", "加入总开关", "关闭总开关时，所有材质回到自己原本的数值");
            if (serializedObject.FindProperty("masterToggle").boolValue)
            {
                EditorGUI.indentLevel++;
                Field("masterDefault", "默认打开", "");
                Toggles("masterSaved", "masterSynced");
                EditorGUI.indentLevel--;
            }
            if (SelectMenu != null && _root && GUILayout.Button("选择安装到哪个菜单（默认为最外层）")) SelectMenu(dimmer);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("调节项目", EditorStyles.boldLabel);
            foreach (var info in DimmerModel.Controls) DrawControl(info);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("范围", EditorStyles.boldLabel);
            Field("keepMaterialValues", "默认位置保持材质原值", "开启：不碰菜单时，每个材质都和你在 Unity 里调好的一样；转动旋钮才会改变。\n关闭：所有材质统一使用上面填写的默认值。\n只影响最低/最高亮度、去色、无光照；其余项目始终以材质自身为基准。");
            Field("includeLilToon", "同时控制 lilToon 材质", "让还没有转换的 lilToon 材质一起变暗/变亮。\nlilToon 没有专门的饱和度和色温属性，只能改贴图颜色设置，所以同一个 Renderer 的各材质槽设置不同时会跳过这两项（见下方“需要留意的地方”）。");
            EditorGUILayout.PropertyField(serializedObject.FindProperty("excludes"), new GUIContent("排除物体", "这些物体和它们的子物体不受调光影响"), true);

            bool changed = EditorGUI.EndChangeCheck();
            serializedObject.ApplyModifiedProperties();
            if (changed) _dirty = true;

            EditorGUILayout.Space();
            int cost = DimmerModel.Cost(dimmer);
            EditorGUILayout.HelpBox($"占用同步参数：{cost} / 256 bit\n（每个同步的旋钮 8 bit，总开关 1 bit。取消“同步”不占用，但只有自己能看到变化）", MessageType.Info);
            DrawSummary();
        }

        private static void DrawRequirements()
        {
            var missing = new List<string>();
#if !CJ_AVATARS
            missing.Add("VRChat SDK - Avatars");
#endif
#if !CJ_NDMF
            missing.Add("NDMF 1.8.0 或更新版本");
#endif
#if !CJ_MA
            missing.Add("Modular Avatar 1.13.0 或更新版本");
#endif
            if (missing.Count == 0) return;
            EditorGUILayout.HelpBox("调光菜单现在不会生效。请在 VCC / ALCOM 里安装（或升级）：\n・" + string.Join("\n・", missing) + "\n安装 Modular Avatar 时会自动带上 NDMF。", MessageType.Error);
        }

        private void DrawLlc()
        {
            if (!_llc) return;
            EditorGUILayout.HelpBox("这个 Avatar 上还有 Light Limit Changer。两个工具会争抢同一批材质属性（LLC 也会把 Contrejour Plus 识别成 lilToon）。\n建议只保留本组件；如果一定要同时使用，请关闭下面的“同时控制 lilToon 材质”，并在 LLC 里排除使用 Contrejour 的物体。", MessageType.Warning);
            if (GUILayout.Button("选中 Light Limit Changer 所在物体")) Selection.activeGameObject = _llc.gameObject;
        }

        private void DrawControl(ControlInfo info)
        {
            var property = serializedObject.FindProperty(info.field);
            var enabled = property.FindPropertyRelative("enabled");
            enabled.boolValue = EditorGUILayout.ToggleLeft(new GUIContent(info.label, info.tooltip), enabled.boolValue);
            if (!enabled.boolValue) return;

            EditorGUI.indentLevel++;
            var min = property.FindPropertyRelative("min");
            var max = property.FindPropertyRelative("max");
            var value = property.FindPropertyRelative("value");

            float low = min.floatValue, high = max.floatValue;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(new GUIContent("旋钮范围", "旋钮 0% 和 100% 对应的数值"));
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            low = EditorGUILayout.DelayedFloatField(low, GUILayout.Width(50));
            EditorGUILayout.MinMaxSlider(ref low, ref high, info.lower, info.upper);
            high = EditorGUILayout.DelayedFloatField(high, GUILayout.Width(50));
            EditorGUI.indentLevel = indent;
            EditorGUILayout.EndHorizontal();
            low = Mathf.Clamp(low, info.lower, info.upper);
            high = Mathf.Clamp(high, low, info.upper);
            if (low != min.floatValue) min.floatValue = low;
            if (high != max.floatValue) max.floatValue = high;
            if (high - low <= 0.0001f) EditorGUILayout.HelpBox("范围为零，这一项不会生成。", MessageType.Warning);
            else
            {
                float v = EditorGUILayout.Slider(new GUIContent("默认值", "新进房间、没有动过菜单时旋钮停在的位置"), value.floatValue, low, high);
                if (v != value.floatValue) value.floatValue = v;
            }
            Toggles(info.field + ".saved", info.field + ".synced");
            EditorGUI.indentLevel--;
        }

        private void Toggles(string saved, string synced)
        {
            Field(saved, "保存", "换房间后保留");
            Field(synced, "同步", "别人也能看到变化");
        }

        private void Field(string name, string label, string tooltip)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty(name), new GUIContent(label, tooltip));
        }

        private void DrawSummary()
        {
            if (!_root) return;
            int Count(ShaderFamily f) => _counts.TryGetValue(f, out var c) ? c : 0;
            int total = _counts.Values.Sum();
            EditorGUILayout.HelpBox(total == 0
                    ? "没有找到可以控制的材质（Contrejour、Contrejour Plus 或 lilToon）。"
                    : $"找到的材质：Contrejour {Count(ShaderFamily.Contrejour)} 个，Contrejour Plus {Count(ShaderFamily.ContrejourPlus)} 个，lilToon {Count(ShaderFamily.LilToon)} 个。\n由动画切换出来的材质会在上传/进入 Play 模式时一并处理。",
                total == 0 ? MessageType.Warning : MessageType.None);
            if (_problems.Count == 0) return;
            _showProblems = EditorGUILayout.Foldout(_showProblems, $"需要留意的地方（{_problems.Count}）", true);
            if (!_showProblems) return;
            foreach (var (renderer, text) in _problems)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField((renderer ? renderer.name + "：" : "") + text, EditorStyles.wordWrappedMiniLabel);
                if (renderer && GUILayout.Button("选中", GUILayout.Width(44))) EditorGUIUtility.PingObject(renderer);
                EditorGUILayout.EndHorizontal();
            }
        }

        private void Analyze(ContrejourDimmer dimmer)
        {
            _dirty = false;
            _counts.Clear();
            _problems.Clear();
            _root = FindAvatar(dimmer.transform);
            _llc = null;
            _duplicates = 0;
            if (!_root) return;

            _llc = DimmerModel.FindLlc(_root);
            _duplicates = _root.GetComponentsInChildren<ContrejourDimmer>(true).Length - 1;
            var materials = new HashSet<Material>();
            foreach (var renderer in DimmerModel.Renderers(dimmer, _root))
            {
                var slots = renderer.sharedMaterials;
                foreach (var m in slots)
                    if (m) materials.Add(m);
                foreach (var p in DimmerModel.Plan(dimmer, slots, Array.Empty<Material>(), _ => false).problems) _problems.Add((renderer, p));
            }
            foreach (var group in materials.GroupBy(DimmerModel.Family))
                if (group.Key != ShaderFamily.None) _counts[group.Key] = group.Count();
        }

        // By name, so that this assembly compiles without the VRChat SDK
        internal static Transform FindAvatar(Transform transform)
        {
            for (var t = transform; t; t = t.parent)
                if (t.GetComponents<Component>().Any(c => c && c.GetType().Name == "VRCAvatarDescriptor")) return t;
            return null;
        }

        [MenuItem(MenuPath, false, 20)]
        private static void Create(MenuCommand command)
        {
            // Unity calls this once per selected object
            if (command.context && Selection.objects.Length > 1 && command.context != Selection.objects[0]) return;

            var selected = command.context as GameObject;
            if (!selected) selected = Selection.activeGameObject;
            var root = selected ? FindAvatar(selected.transform) : null;
            if (!root)
            {
                EditorUtility.DisplayDialog("Contrejour 调光菜单", "请先在 Hierarchy 里选中 Avatar（带 VRC Avatar Descriptor 的物体），再执行这个命令。", "好的");
                return;
            }

            var existing = root.GetComponentInChildren<ContrejourDimmer>(true);
            if (existing)
            {
                Selection.activeGameObject = existing.gameObject;
                EditorGUIUtility.PingObject(existing);
                return;
            }

            var child = new GameObject("Contrejour 调光");
            Undo.RegisterCreatedObjectUndo(child, "添加调光菜单");
            GameObjectUtility.SetParentAndAlign(child, root.gameObject);
            Undo.AddComponent<ContrejourDimmer>(child);
            Selection.activeGameObject = child;
        }
    }
}
