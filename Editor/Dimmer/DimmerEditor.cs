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
            EditorGUIUtility.labelWidth = Mathf.Max(EditorGUIUtility.labelWidth, 200f); // the inspector resets it for the next component
            DrawLanguage();
            if (_language != Current) _dirty = true; // the notes are stored as text
            if (_dirty && Event.current.type == EventType.Layout) Analyze(dimmer);

            DrawRequirements();
            if (!_root) EditorGUILayout.HelpBox(T("请把这个组件放在 Avatar（带 VRC Avatar Descriptor 的物体）自身或它的子物体上。", "Put this component on the avatar (the object with the VRC Avatar Descriptor) or on one of its children.", "このコンポーネントは、アバター（VRC Avatar Descriptor のあるオブジェクト）またはその子オブジェクトに付けてください。"), MessageType.Error);
            if (_duplicates > 0) EditorGUILayout.HelpBox(T("这个 Avatar 上有多个调光组件，只有第一个会生效，请删掉多余的。", "This avatar has several light menu components. Only the first one is used, please remove the others.", "このアバターには明るさメニューが複数あります。最初の 1 つだけが有効です。余分なものは削除してください。"), MessageType.Warning);
            DrawLlc();

            serializedObject.Update();
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.LabelField(T("菜单", "Menu", "メニュー"), EditorStyles.boldLabel);
            LanguagePopup(serializedObject.FindProperty("menuLanguage"));
            Field("menuName", T("菜单名称", "Menu Name", "メニュー名"), T("留空时使用菜单语言对应的默认名称", "Leave empty for the default name in the menu's language", "空の場合は、メニューの言語に合わせた既定の名前になります"));
            Field("menuIcon", T("菜单图标", "Menu Icon", "メニューアイコン"), T("可以留空", "Optional", "空でもかまいません"));
            Field("masterToggle", T("加入总开关", "Add Main Switch", "メインスイッチを追加"), T("关闭总开关时，所有材质回到自己原本的数值", "While it is off, all materials use their own values", "オフの間は、すべてのマテリアルが元の値に戻ります"));
            if (serializedObject.FindProperty("masterToggle").boolValue)
            {
                EditorGUI.indentLevel++;
                Field("masterDefault", T("默认打开", "On by Default", "初期状態でオン"), "");
                Toggles("masterSaved", "masterSynced");
                EditorGUI.indentLevel--;
            }
            if (SelectMenu != null && _root && GUILayout.Button(T("选择安装到哪个菜单（默认为最外层）", "Choose where the menu is installed (default: top level)", "メニューの追加先を選択（既定は最上位）"))) SelectMenu(dimmer);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(T("调节项目", "Controls", "調整項目"), EditorStyles.boldLabel);
            foreach (var info in DimmerModel.Controls.Where(i => i.group == MenuGroup.Main)) DrawControl(info);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(T("光照角度（单独的子菜单）", "Light Angle (its own submenu)", "ライトの角度（専用サブメニュー）"), EditorStyles.boldLabel);
            DrawControl(Info(DimmerKind.LightYaw));
            DrawControl(Info(DimmerKind.LightPitch));
            if (DimmerModel.HasAngle(dimmer)) DrawAngle();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(T("背光（单独的子菜单）", "Backlight (its own submenu)", "逆光（専用サブメニュー）"), EditorStyles.boldLabel);
            foreach (var info in DimmerModel.Controls.Where(i => i.group == MenuGroup.Backlight)) DrawControl(info);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(T("范围", "Scope", "対象"), EditorStyles.boldLabel);
            Field("keepMaterialValues", T("默认位置保持材质原值", "Keep Material Values at Default", "初期位置ではマテリアルの値を保つ"), T("开启：不碰菜单时，每个材质都和你在 Unity 里调好的一样；转动旋钮才会改变。\n关闭：所有材质统一使用上面填写的默认值。\n只影响最低/最高亮度、去色、无光照；其余项目始终以材质自身为基准。", "On: until you touch the menu, every material looks the way you set it up in Unity.\nOff: all materials use the default values above.\nOnly for min/max brightness, monochrome light and unlit. The other controls are always relative to the material.", "オン：メニューを操作するまで、各マテリアルは Unity で設定したままの見た目です。\nオフ：すべてのマテリアルに上の初期値を使います。\n明るさの下限/上限、ライトのモノクロ化、ライト無視だけに影響します。その他の項目は常にマテリアル自身の値が基準です。"));
            Field("includeLilToon", T("同时控制 lilToon 材质", "Control lilToon Materials Too", "lilToon マテリアルも制御する"), T("让还没有转换的 lilToon 材质一起变暗/变亮。\nlilToon 没有专门的饱和度和色温属性，只能改贴图颜色设置，所以同一个 Renderer 的各材质槽设置不同时会跳过这两项（见下方“需要留意的地方”）。", "Also changes lilToon materials that are not converted yet.\nlilToon has no properties of its own for saturation and temperature, so its color settings are animated instead. Both are skipped on renderers whose material slots have different color settings (see \"Notes\" below).", "まだ変換していない lilToon マテリアルも一緒に調整します。\nlilToon には彩度と色温度の専用プロパティがなく、色設定を変更するため、同じ Renderer のマテリアルスロットで設定が異なる場合はこの 2 項目をスキップします（下の「注意点」を参照）。"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("excludes"), new GUIContent(T("排除物体", "Excluded Objects", "除外するオブジェクト"), T("这些物体和它们的子物体不受调光影响", "These objects and their children are not changed by the menu", "これらのオブジェクトとその子はメニューの影響を受けません")), true);

            bool changed = EditorGUI.EndChangeCheck();
            serializedObject.ApplyModifiedProperties();
            if (changed) _dirty = true;

            EditorGUILayout.Space();
            int cost = DimmerModel.Cost(dimmer);
            EditorGUILayout.HelpBox(T($"占用同步参数：{cost} / 256 bit\n（每个同步的旋钮 8 bit，每个开关 1 bit。取消“同步”不占用，但只有自己能看到变化）", $"Synced parameters: {cost} / 256 bits\n(8 bits per synced dial, 1 bit per switch. Without \"Synced\" a control costs nothing, but only you see the change)", $"同期パラメーター：{cost} / 256 bit\n（同期するダイヤルは 1 つ 8 bit、スイッチは 1 つ 1 bit。「同期」をオフにすると消費しませんが、変化は自分にしか見えません）"), MessageType.Info);
            DrawSummary();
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
            EditorGUILayout.HelpBox(T("这个 Avatar 上还有 Light Limit Changer。两个工具会争抢同一批材质属性（LLC 也会把 Contrejour Plus 识别成 lilToon）。\n建议只保留本组件；如果一定要同时使用，请关闭下面的“同时控制 lilToon 材质”，并在 LLC 里排除使用 Contrejour 的物体。", "This avatar also has Light Limit Changer. Both tools animate the same material properties (LLC also takes Contrejour Plus for lilToon).\nIt is best to keep only this component. To use both, turn off \"Control lilToon Materials Too\" below and exclude the objects with Contrejour in LLC.", "このアバターには Light Limit Changer もあります。両者は同じマテリアルプロパティを制御します（LLC は Contrejour Plus も lilToon と認識します）。\nこのコンポーネントだけを残すことをおすすめします。併用する場合は、下の「lilToon マテリアルも制御する」をオフにし、LLC 側で Contrejour を使うオブジェクトを除外してください。"), MessageType.Warning);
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
                Toggles(info.field + ".saved", info.field + ".synced");
                EditorGUI.indentLevel--;
                if (info.kind == DimmerKind.BacklightDepth) DrawDepthLight();
                return;
            }
            var min = property.FindPropertyRelative("min");
            var max = property.FindPropertyRelative("max");
            var value = property.FindPropertyRelative("value");

            float low = min.floatValue, high = max.floatValue;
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
            if (high - low <= 0.0001f) EditorGUILayout.HelpBox(T("范围为零，这一项不会生成。", "The range is zero, this control is left out.", "範囲がゼロのため、この項目は生成されません。"), MessageType.Warning);
            else
            {
                float v = EditorGUILayout.Slider(new GUIContent(T("默认值", "Default", "初期値"), T("新进房间、没有动过菜单时旋钮停在的位置", "Where the dial is until you touch the menu", "メニューを操作していないときのダイヤルの位置")), value.floatValue, low, high);
                if (v != value.floatValue) value.floatValue = v;
            }
            Toggles(info.field + ".saved", info.field + ".synced");
            EditorGUI.indentLevel--;
        }

        private void DrawDepthLight()
        {
            int lights = _root ? _root.GetComponentsInChildren<Light>(true).Count(l => !DimmerModel.IsEditorOnly(l.transform, _root)) : 0;
            var rank = lights == 0
                ? T("Avatar 上多一盏灯，性能评级最高只能是 Poor", "The avatar gets a light, so its performance rank is Poor at best", "アバターにライトが 1 つ増えるため、パフォーマンスランクは最高でも Poor になります")
                : T($"Avatar 上已经有 {lights} 盏灯，再加一盏后性能评级会是 Very Poor", $"The avatar already has lights ({lights}). With one more its performance rank is Very Poor", $"アバターには既にライトが {lights} 個あり、さらに増えるとパフォーマンスランクは Very Poor になります");
            EditorGUILayout.HelpBox(rank + T("。\n打开时，看到你的每个人都要多渲染一次深度和阴影，人多时建议在菜单里关掉。对方屏蔽了 Avatar 灯光或关闭了阴影时没有效果。",
                ".\nWhile it is on, everyone who sees you renders depth and shadows once more, so switch it off in crowded places. It does nothing for people who hide avatar lights or turned shadows off.",
                "。\nオンの間は、あなたを見る全員の描画に深度と影の処理が追加されます。人が多い場所ではメニューでオフにしてください。アバターのライトを非表示にしている人や、影をオフにしている人には効果がありません。"), lights == 0 ? MessageType.Info : MessageType.Warning);
        }

        private static ControlInfo Info(DimmerKind kind) => DimmerModel.Controls.First(i => i.kind == kind);

        private void OnByDefault(ControlInfo info)
        {
            var value = serializedObject.FindProperty(info.field + ".value");
            bool on = EditorGUILayout.Toggle(T("默认打开", "On by Default", "初期状態でオン"), value.floatValue > 0.5f);
            if (on != value.floatValue > 0.5f) value.floatValue = on ? 1f : 0f;
        }

        /// <summary>The switch of the angles and what they are relative to</summary>
        private void DrawAngle()
        {
            var info = Info(DimmerKind.LightSwitch);
            EditorGUILayout.LabelField(new GUIContent(info.label, info.tooltip));
            EditorGUI.indentLevel++;
            OnByDefault(info);
            Toggles(info.field + ".saved", info.field + ".synced");
            EditorGUI.indentLevel--;

            var worldAngle = serializedObject.FindProperty("worldAngle");
            // Same order as WorldAngle
            worldAngle.enumValueIndex = EditorGUILayout.Popup(new GUIContent(T("“相对于世界”的方式", "Relative to World Means", "「ワールド基準」の動作"),
                    T("固定方向：0 度在每个世界里都是同一个方向，不管世界的光从哪里来。\n旋转世界的光：以世界原本的光为基准旋转，0 度 = 不变。",
                        "Fixed direction: 0 degrees is the same direction in every world, wherever its light comes from.\nTurn the world's light: starts at the world's own light, 0 degrees = unchanged.",
                        "固定方向：ワールドのライトに関係なく、0 度は常に同じ方向です。\nワールドのライトを回転：ワールド本来のライトを基準に回転し、0 度 = 変化なしです。")),
                worldAngle.enumValueIndex, new[] {new GUIContent(T("固定方向", "Fixed direction", "固定方向")), new GUIContent(T("旋转世界的光", "Turn the world's light", "ワールドのライトを回転"))});

            var follow = Info(DimmerKind.LightFollow);
            var value = serializedObject.FindProperty(follow.field + ".value");
            int start = EditorGUILayout.Popup(new GUIContent(T("角度基准", "Angles Are Relative to", "角度の基準"), follow.tooltip), value.floatValue > 0.5f ? 1 : 0,
                new[] {new GUIContent(T("世界", "World", "ワールド")), new GUIContent(T("玩家", "Player", "プレイヤー"))});
            if (start != (value.floatValue > 0.5f ? 1 : 0)) value.floatValue = start;
            var enabled = serializedObject.FindProperty(follow.field + ".enabled");
            enabled.boolValue = EditorGUILayout.Toggle(T("可在游戏里切换基准", "Can Be Switched in the Game", "ゲーム内で基準を切り替え可能"), enabled.boolValue);
            if (!enabled.boolValue) return;
            EditorGUI.indentLevel++;
            Toggles(follow.field + ".saved", follow.field + ".synced");
            EditorGUI.indentLevel--;
        }

        private static void LanguagePopup(SerializedProperty property)
        {
            var label = new GUIContent(T("游戏内菜单语言", "In-Game Menu Language", "ゲーム内メニューの言語"),
                T("“自动”= 与上面的界面语言相同，在上传时确定", "Automatic: the interface language above, fixed when you upload", "「自動」は上の表示言語と同じで、アップロード時に決まります"));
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

        private void DrawSummary()
        {
            if (!_root) return;
            int Count(ShaderFamily f) => _counts.TryGetValue(f, out var c) ? c : 0;
            int total = _counts.Values.Sum();
            EditorGUILayout.HelpBox(total == 0
                    ? T("没有找到可以控制的材质（Contrejour、Contrejour Plus 或 lilToon）。", "No material to control was found (Contrejour, Contrejour Plus or lilToon).", "制御できるマテリアルが見つかりません（Contrejour、Contrejour Plus、lilToon）。")
                    : T($"找到的材质：Contrejour {Count(ShaderFamily.Contrejour)} 个，Contrejour Plus {Count(ShaderFamily.ContrejourPlus)} 个，lilToon {Count(ShaderFamily.LilToon)} 个。\n由动画切换出来的材质会在上传/进入 Play 模式时一并处理。", $"Materials found: {Count(ShaderFamily.Contrejour)} Contrejour, {Count(ShaderFamily.ContrejourPlus)} Contrejour Plus, {Count(ShaderFamily.LilToon)} lilToon.\nMaterials swapped in by animations are added when you upload or enter Play mode.", $"見つかったマテリアル：Contrejour {Count(ShaderFamily.Contrejour)} 個、Contrejour Plus {Count(ShaderFamily.ContrejourPlus)} 個、lilToon {Count(ShaderFamily.LilToon)} 個。\nアニメーションで切り替わるマテリアルは、アップロード時または Play モード開始時に処理されます。"),
                total == 0 ? MessageType.Warning : MessageType.None);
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
