using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Ghroth.Contrejour.ContrejourText;

namespace Ghroth.Contrejour.Dimmer
{
    [CustomEditor(typeof(ContrejourDimmer))]
    internal sealed class DimmerEditor : Editor
    {
        private const string MenuPath = ContrejourMenu.Object + ContrejourMenu.LightMenu;

        /// <summary>Set by the Modular Avatar part of the plugin. Lets the user pick where the menu goes.</summary>
        internal static Action<ContrejourDimmer> SelectMenu;

        private bool _dirty = true;
        private Language _language;
        private bool _showProblems, _showAdvanced, _showDetails;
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
            EditorGUIUtility.labelWidth = Mathf.Max(EditorGUIUtility.labelWidth, 200f); // the inspector resets it for the next component
            if (_language != Current) _dirty = true; // the notes are stored as text
            if (_dirty && Event.current.type == EventType.Layout) Analyze(dimmer);

            DrawRequirements();
            if (!_root) EditorGUILayout.HelpBox(T("请把这个组件放在 Avatar（带 VRC Avatar Descriptor 的物体）自身或它的子物体上。", "Put this component on the avatar (the object with the VRC Avatar Descriptor) or on one of its children.", "このコンポーネントは、アバター（VRC Avatar Descriptor のあるオブジェクト）またはその子オブジェクトに付けてください。"), MessageType.Error);
            if (_duplicates > 0) EditorGUILayout.HelpBox(T("这个 Avatar 上有多个调光组件，只有第一个会生效，请删掉多余的。", "This avatar has several light menu components. Only the first one is used, please remove the others.", "このアバターには明るさメニューが複数あります。最初の 1 つだけが有効です。余分なものは削除してください。"), MessageType.Warning);
            DrawLlc();

            serializedObject.Update();
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.LabelField(T("游戏内可以调节", "Controls in the Game", "ゲーム内で調整できる項目"), EditorStyles.boldLabel);
            DrawControl(Info(DimmerKind.MinLight));
            DrawControl(Info(DimmerKind.MaxLight));
            DrawControl(Info(DimmerKind.Saturation));
            DrawControl(Info(DimmerKind.Emission));
            DrawAngle(dimmer);
            DrawControl(Info(DimmerKind.Backlight));
            DrawControl(Info(DimmerKind.BacklightStrength));

            EditorGUILayout.Space();
            int hidden = Extra.Count(k => Info(k).get(dimmer).enabled);
            _showAdvanced = EditorGUILayout.Foldout(_showAdvanced, T("高级", "Advanced", "詳細設定") + (hidden > 0 && !_showAdvanced ? T($"（已启用 {hidden} 项）", $" ({hidden} on)", $"（{hidden} 項目が有効）") : ""), true);
            if (_showAdvanced)
            {
                EditorGUI.indentLevel++;
                DrawAdvanced(dimmer);
                EditorGUI.indentLevel--;
            }

            bool changed = EditorGUI.EndChangeCheck();
            serializedObject.ApplyModifiedProperties();
            if (changed) _dirty = true;

            EditorGUILayout.Space();
            DrawSummary(DimmerModel.Cost(dimmer));
        }

        private static readonly DimmerKind[] Extra = {DimmerKind.Monochrome, DimmerKind.Unlit, DimmerKind.Temperature, DimmerKind.BacklightAlways, DimmerKind.BacklightDepth};

        private void DrawAdvanced(ContrejourDimmer dimmer)
        {
            foreach (var kind in Extra) DrawControl(Info(kind));
            if (DimmerModel.HasAngle(dimmer)) DrawAngleOptions();

            EditorGUILayout.Space();
            _showDetails = EditorGUILayout.ToggleLeft(T("显示每一项的范围、保存和同步", "Show range, saved and synced of every control", "各項目の範囲・保存・同期を表示"), _showDetails);

            EditorGUILayout.Space();
            Field("menuName", T("菜单名称", "Menu Name", "メニュー名"), T("留空时使用默认名称", "Leave empty for the default name", "空の場合は既定の名前になります"));
            Field("menuIcon", T("菜单图标", "Menu Icon", "メニューアイコン"), "");
            LanguagePopup(serializedObject.FindProperty("menuLanguage"));
            Field("masterToggle", T("总开关", "Main Switch", "メインスイッチ"), T("关闭时，所有材质回到原本的样子", "While it is off, all materials look like they do in Unity", "オフの間は、すべてのマテリアルが元の見た目に戻ります"));
            if (serializedObject.FindProperty("masterToggle").boolValue)
            {
                EditorGUI.indentLevel++;
                Field("masterDefault", T("默认打开", "On by Default", "初期状態でオン"), "");
                if (_showDetails) Toggles("masterSaved", "masterSynced");
                EditorGUI.indentLevel--;
            }
            if (SelectMenu != null && _root && GUILayout.Button(T("选择安装到哪个菜单", "Choose where the menu is installed", "メニューの追加先を選択"))) SelectMenu(dimmer);

            EditorGUILayout.Space();
            Field("keepMaterialValues", T("不碰菜单时保持材质原样", "Keep Materials Until Changed", "操作するまで元の見た目を保つ"), T("关闭后，所有材质一开始就统一使用上面的默认值", "When off, all materials start with the default values above", "オフにすると、最初からすべてのマテリアルに上の初期値を使います"));
            Field("includeLilToon", T("同时控制 lilToon 材质", "Control lilToon Materials Too", "lilToon マテリアルも制御する"), T("没有转换的 lilToon 材质也一起变化", "Also changes lilToon materials that are not converted", "変換していない lilToon マテリアルも一緒に調整します"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("excludes"), new GUIContent(T("排除物体", "Excluded Objects", "除外するオブジェクト"), T("这些物体和它们的子物体不受影响", "These objects and their children are not changed", "これらのオブジェクトとその子は影響を受けません")), true);
            DrawLanguage();
        }

        private static void DrawRequirements()
        {
            var missing = new List<string>();
#if !CJ_AVATARS
            missing.Add("VRChat SDK - Avatars");
#endif
#if !CJ_NDMF
            missing.Add(T("NDMF 1.8.0 或更新版本", "NDMF 1.8.0 or newer", "NDMF 1.8.0 以降"));
#endif
#if !CJ_MA
            missing.Add(T("Modular Avatar 1.13.0 或更新版本", "Modular Avatar 1.13.0 or newer", "Modular Avatar 1.13.0 以降"));
#endif
            if (missing.Count == 0) return;
            EditorGUILayout.HelpBox(T("调光菜单现在不会生效。请在 VCC / ALCOM 里安装（或升级）：", "The light menu does not work yet. Install or update in VCC / ALCOM:", "明るさメニューはまだ機能しません。VCC / ALCOM で次をインストールまたは更新してください：")
                + "\n・" + string.Join("\n・", missing) + "\n" + T("安装 Modular Avatar 时会自动带上 NDMF。", "NDMF is installed together with Modular Avatar.", "NDMF は Modular Avatar と一緒にインストールされます。"), MessageType.Error);
        }

        private void DrawLlc()
        {
            if (!_llc) return;
            EditorGUILayout.HelpBox(T("这个 Avatar 上还有 Light Limit Changer。两个工具会互相冲突，请只保留一个。", "This avatar also has Light Limit Changer. The two conflict with each other, please keep only one.", "このアバターには Light Limit Changer もあります。両者は競合するため、どちらか 1 つだけを残してください。"), MessageType.Warning);
            if (GUILayout.Button(T("选中 Light Limit Changer 所在物体", "Select the object with Light Limit Changer", "Light Limit Changer のあるオブジェクトを選択"))) Selection.activeGameObject = _llc.gameObject;
        }

        private void DrawControl(ControlInfo info)
        {
            var property = serializedObject.FindProperty(info.field);
            var enabled = property.FindPropertyRelative("enabled");
            enabled.boolValue = EditorGUILayout.ToggleLeft(new GUIContent(info.label, info.tooltip), enabled.boolValue);
            if (!enabled.boolValue) return;

            EditorGUI.indentLevel++;
            if (info.toggle)
            {
                OnByDefault(info);
                if (_showDetails) Toggles(info.field + ".saved", info.field + ".synced");
                EditorGUI.indentLevel--;
                if (info.kind == DimmerKind.BacklightDepth) DrawDepthLight();
                return;
            }
            var min = property.FindPropertyRelative("min");
            var max = property.FindPropertyRelative("max");
            var value = property.FindPropertyRelative("value");

            float low = min.floatValue, high = max.floatValue;
            if (_showDetails)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PrefixLabel(new GUIContent(T("旋钮范围", "Dial Range", "ダイヤルの範囲"), T("旋钮 0% 和 100% 对应的数值", "The values at 0% and 100% of the dial", "ダイヤルの 0% と 100% に対応する値")));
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
            }
            if (high - low <= 0.0001f) EditorGUILayout.HelpBox(T("范围为零，这一项不会生成。", "The range is zero, this control is left out.", "範囲がゼロのため、この項目は生成されません。"), MessageType.Warning);
            else
            {
                float v = EditorGUILayout.Slider(new GUIContent(T("默认值", "Default", "初期値"), T("没有动过菜单时的位置", "Where the dial is until you touch the menu", "メニューを操作していないときの位置")), value.floatValue, low, high);
                if (v != value.floatValue) value.floatValue = v;
            }
            if (_showDetails) Toggles(info.field + ".saved", info.field + ".synced");
            EditorGUI.indentLevel--;
        }

        private void DrawDepthLight()
        {
            int lights = _root ? _root.GetComponentsInChildren<Light>(true).Count(l => !DimmerModel.IsEditorOnly(l.transform, _root)) : 0;
            var rank = lights == 0
                ? T("会加一盏灯，性能评级最高只能是 Poor", "Adds a light, so the performance rank is Poor at best", "ライトが 1 つ増えるため、パフォーマンスランクは最高でも Poor になります")
                : T($"Avatar 上已经有 {lights} 盏灯，再加一盏后性能评级会是 Very Poor", $"The avatar already has lights ({lights}). With one more its performance rank is Very Poor", $"アバターには既にライトが {lights} 個あり、さらに増えるとパフォーマンスランクは Very Poor になります");
            EditorGUILayout.HelpBox(rank + T("。\n看到你的人都要多渲染一次深度和阴影，人多时请在菜单里关掉。",
                ".\nEveryone who sees you renders depth and shadows once more. Switch it off in crowded places.",
                "。\nあなたを見る全員の描画に深度と影の処理が追加されます。人が多い場所ではオフにしてください。"), lights == 0 ? MessageType.Info : MessageType.Warning);
        }

        private static ControlInfo Info(DimmerKind kind) => DimmerModel.Controls.First(i => i.kind == kind);

        private void OnByDefault(ControlInfo info)
        {
            var value = serializedObject.FindProperty(info.field + ".value");
            bool on = EditorGUILayout.Toggle(T("默认打开", "On by Default", "初期状態でオン"), value.floatValue > 0.5f);
            if (on != value.floatValue > 0.5f) value.floatValue = on ? 1f : 0f;
        }

        /// <summary>One entry for both angles. The details show them one by one.</summary>
        private void DrawAngle(ContrejourDimmer dimmer)
        {
            if (_showDetails)
            {
                DrawControl(Info(DimmerKind.LightYaw));
                DrawControl(Info(DimmerKind.LightPitch));
                return;
            }
            var yaw = serializedObject.FindProperty("lightYaw.enabled");
            var pitch = serializedObject.FindProperty("lightPitch.enabled");
            bool on = yaw.boolValue || pitch.boolValue;
            if (EditorGUILayout.ToggleLeft(new GUIContent(T("光照角度", "Light Angle", "ライトの角度"), T("光从哪个方向照过来，有单独的子菜单和开关", "Where the light comes from. Has its own submenu with a switch", "光が来る方向。専用のサブメニューとスイッチがあります")), on) != on)
                yaw.boolValue = pitch.boolValue = !on;
        }

        /// <summary>The switch of the angles and what they are relative to</summary>
        private void DrawAngleOptions()
        {
            EditorGUILayout.Space();
            var info = Info(DimmerKind.LightSwitch);
            EditorGUILayout.LabelField(new GUIContent(info.label, info.tooltip));
            EditorGUI.indentLevel++;
            OnByDefault(info);
            if (_showDetails) Toggles(info.field + ".saved", info.field + ".synced");
            EditorGUI.indentLevel--;

            var follow = Info(DimmerKind.LightFollow);
            var value = serializedObject.FindProperty(follow.field + ".value");
            int start = EditorGUILayout.Popup(new GUIContent(T("光照跟随", "Light Follows", "ライトの基準"), follow.tooltip), value.floatValue > 0.5f ? 1 : 0,
                new[] {new GUIContent(T("世界", "World", "ワールド")), new GUIContent(T("玩家", "Player", "プレイヤー"))});
            if (start != (value.floatValue > 0.5f ? 1 : 0)) value.floatValue = start;
            var enabled = serializedObject.FindProperty(follow.field + ".enabled");
            enabled.boolValue = EditorGUILayout.Toggle(T("可在游戏里切换", "Can Be Switched in the Game", "ゲーム内で切り替え可能"), enabled.boolValue);

            var worldAngle = serializedObject.FindProperty("worldAngle");
            // Same order as WorldAngle
            worldAngle.enumValueIndex = EditorGUILayout.Popup(new GUIContent(T("跟随世界时", "When Following the World", "ワールド基準のとき"),
                    T("固定方向：在每个世界里都是同一个方向。\n旋转世界的光：以世界原本的光为起点旋转。",
                        "Fixed direction: the same direction in every world.\nTurn the world's light: starts at the world's own light.",
                        "固定方向：どのワールドでも同じ方向です。\nワールドのライトを回転：ワールド本来のライトから回転します。")),
                worldAngle.enumValueIndex, new[] {new GUIContent(T("固定方向", "Fixed direction", "固定方向")), new GUIContent(T("旋转世界的光", "Turn the world's light", "ワールドのライトを回転"))});
            if (!enabled.boolValue || !_showDetails) return;
            EditorGUI.indentLevel++;
            Toggles(follow.field + ".saved", follow.field + ".synced");
            EditorGUI.indentLevel--;
        }

        private static void LanguagePopup(SerializedProperty property)
        {
            var label = new GUIContent(T("游戏内菜单语言", "In-Game Menu Language", "ゲーム内メニューの言語"),
                T("“自动”= 与编辑器的语言相同", "Automatic: the language of your editor", "「自動」はエディターの言語と同じです"));
            // Same order as MenuLanguage
            var options = new[] {new GUIContent(T("自动", "Automatic", "自動")), new GUIContent("English"), new GUIContent("简体中文"), new GUIContent("日本語")};
            property.enumValueIndex = EditorGUILayout.Popup(label, property.enumValueIndex, options);
        }

        private void Toggles(string saved, string synced)
        {
            Field(saved, T("保存", "Saved", "保存"), T("换房间后保留", "Kept when you change worlds", "ワールドを移動しても保持します"));
            Field(synced, T("同步", "Synced", "同期"), T("别人也能看到变化", "Others see the change too", "他の人にも変化が見えます"));
        }

        private void Field(string name, string label, string tooltip)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty(name), new GUIContent(label, tooltip));
        }

        private void DrawSummary(int cost)
        {
            if (!_root) return;
            int total = _counts.Values.Sum();
            EditorGUILayout.HelpBox(total == 0
                    ? T("没有找到可以控制的材质（Contrejour、Contrejour Plus 或 lilToon）。", "No material to control was found (Contrejour, Contrejour Plus or lilToon).", "制御できるマテリアルが見つかりません（Contrejour、Contrejour Plus、lilToon）。")
                    : T($"控制 {total} 个材质，占用同步参数 {cost} / 256 bit", $"Controls {total} material(s), uses {cost} of 256 bits of synced parameters", $"{total} 個のマテリアルを制御、同期パラメーター {cost} / 256 bit を使用"),
                total == 0 ? MessageType.Warning : MessageType.Info);
            if (_problems.Count == 0) return;
            _showProblems = EditorGUILayout.Foldout(_showProblems, T($"需要留意的地方（{_problems.Count}）", $"Notes ({_problems.Count})", $"注意点（{_problems.Count}）"), true);
            if (!_showProblems) return;
            foreach (var (renderer, text) in _problems)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField((renderer ? renderer.name + ": " : "") + text, EditorStyles.wordWrappedMiniLabel);
                if (renderer && GUILayout.Button(T("选中", "Select", "選択"), GUILayout.Width(52))) EditorGUIUtility.PingObject(renderer);
                EditorGUILayout.EndHorizontal();
            }
        }

        private void Analyze(ContrejourDimmer dimmer)
        {
            _dirty = false;
            _language = Current;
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
                EditorUtility.DisplayDialog(T("Contrejour 调光菜单", "Contrejour Light Menu", "Contrejour 明るさメニュー"), T("请先在 Hierarchy 里选中 Avatar（带 VRC Avatar Descriptor 的物体），再执行这个命令。", "Select the avatar (the object with the VRC Avatar Descriptor) in the Hierarchy first, then run this again.", "先に Hierarchy でアバター（VRC Avatar Descriptor のあるオブジェクト）を選択してから、もう一度実行してください。"), "OK");
                return;
            }

            var existing = root.GetComponentInChildren<ContrejourDimmer>(true);
            if (existing)
            {
                Selection.activeGameObject = existing.gameObject;
                EditorGUIUtility.PingObject(existing);
                return;
            }

            var child = new GameObject("Contrejour Light Menu");
            Undo.RegisterCreatedObjectUndo(child, "Add Contrejour Light Menu");
            GameObjectUtility.SetParentAndAlign(child, root.gameObject);
            Undo.AddComponent<ContrejourDimmer>(child);
            Selection.activeGameObject = child;
        }
    }
}
