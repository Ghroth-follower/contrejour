using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Ghroth.Contrejour.ContrejourText;
using Object = UnityEngine.Object;

namespace Ghroth.Contrejour
{
    /// <summary>
    /// Creates "Contrejour Plus" copies of lilToon materials. The shaders share property names, so values are carried over one by one.
    /// Original materials, controllers and clips are never modified.
    /// </summary>
    internal static class ContrejourConverter
    {
        [Serializable]
        public class Options
        {
            public bool lilStyle;      // look like lilToon instead of using Contrejour lighting
            [NonSerialized] public bool keepOriginal = true; // convert a clone and hide the original, asked before every conversion
            public bool extraSlots = true;
            public bool overwrite;     // redo materials that were converted before
        }

        public enum Level { Converted, Notice, Warning, Skipped }

        [Serializable]
        public class Entry
        {
            public Level level;
            public Object source, result;
            public string title;
            public List<string> notes = new();

            public void Add(Level newLevel, string note)
            {
                if (newLevel > level) level = newLevel;
                notes.Add(note);
            }
        }

        [Serializable]
        public class Report
        {
            public List<Entry> entries = new();
            public Entry Add(Level level, string title, Object source = null, string note = null)
            {
                var entry = new Entry {level = level, title = title, source = source};
                if (note != null) entry.notes.Add(note);
                entries.Add(entry);
                return entry;
            }
        }

        private const string OutputFolder = "Contrejour";
        private const string DefaultFolder = "Assets/Contrejour Converted";
        private const string SourceKey = "CJSource:";
        private const int KnownVersion = 45; // lilToon 2.4.1

        // ---------------------------------------------------------------- recognizing lilToon
        /// <summary>Same test as lilToon's own CheckShaderIslilToon</summary>
        public static bool IsLilToon(Material material)
        {
            if (!material || !material.shader || ContrejourPlus.IsPlus(material)) return false;
            return material.shader.name.Contains("lilToon") || AssetDatabase.GetAssetPath(material.shader).Contains(".lilcontainer");
        }

        private static bool IsCustom(Shader shader) =>
            !(shader.name == "lilToon" || shader.name.StartsWith("Hidden/lilToon") || shader.name.StartsWith("_lil/")) || AssetDatabase.GetAssetPath(shader).Contains(".lilcontainer");

        private static string Counterpart(Material material, out ContrejourPlusRules.Skip skip) =>
            ContrejourPlusRules.Counterpart(material.shader.name, name => material.HasProperty(name) ? material.GetFloat(name) : 0, out skip);

        // ---------------------------------------------------------------- entry points
        public static Report ConvertMaterials(IEnumerable<Material> materials, Options options)
        {
            var report = new Report();
            var map = Convert(materials.Distinct().ToList(), null, options, report);
            if (map.Count > 0)
                report.Add(Level.Notice, T("只转换了材质文件", "Only materials were converted", "マテリアルのみ変換しました"), null, T($"场景里的物体没有改动。如果有动画会打开这些材质的功能，换上新材质后请右键 Avatar > Contrejour > {ContrejourMenu.RefreshAnimated}。", $"Objects in the scene were not changed. If animations turn features of these materials on, assign the new materials, then right-click the avatar > Contrejour > {ContrejourMenu.RefreshAnimated}.", $"シーン内のオブジェクトは変更していません。アニメーションでこれらのマテリアルの機能をオンにする場合は、新しいマテリアルを割り当ててから、アバターを右クリック > Contrejour > {ContrejourMenu.RefreshAnimated} を実行してください。"));
            return report;
        }

        /// <summary>Converts all lilToon materials of an object in the scene and makes the object use them. Can be undone.</summary>
        public static Report ConvertObject(GameObject root, Options options, out GameObject result)
        {
            result = root;
            var report = new Report();
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Contrejour: " + root.name);
            int group = Undo.GetCurrentGroup();

            var scan = new ContrejourAvatarScan(root);
            var map = Convert(scan.materials.ToList(), scan, options, report);
            if (map.Count > 0)
            {
                // Only now, so that there is no clone when nothing could be converted
                if (options.keepOriginal)
                {
                    result = Duplicate(root);
                    scan = new ContrejourAvatarScan(result);
                    var entry = report.Add(Level.Notice, result.name, root, T($"转换后的模型是场景里的 \"{result.name}\"，原版 \"{root.name}\" 没有改动，已隐藏保留。", $"The converted model is \"{result.name}\" in the scene. The original \"{root.name}\" is unchanged and hidden.", $"変換後のモデルはシーン内の \"{result.name}\" です。元の \"{root.name}\" は変更せず、非表示で残しています。"));
                    entry.result = result;
                    if (result.GetComponents<Component>().Any(c => c && c.GetType().Name == "PipelineManager"))
                        entry.notes.Add(T("两个模型的 Blueprint ID 相同，上传会更新同一个 Avatar。想作为新的 Avatar 上传，请先在转换后模型的 Pipeline Manager 里点 Detach。", "Both have the same blueprint ID, so uploading updates the same avatar. To upload it as a new one, first use Detach in the Pipeline Manager of the converted model.", "両方の Blueprint ID は同じなので、アップロードすると同じアバターが更新されます。新しいアバターとしてアップロードする場合は、先に変換後のモデルの Pipeline Manager で Detach を押してください。"));
                }
                CloneAnimations(scan, map, report);
                Replace(scan.components, map, report);
                AssetDatabase.SaveAssets();
            }
            ReportObject(scan, map, report);
            Undo.CollapseUndoOperations(group);
            return report;
        }

        private static GameObject Duplicate(GameObject root)
        {
            var selection = Selection.objects;
            Selection.activeGameObject = root;
            Unsupported.DuplicateGameObjectsUsingPasteboard(); // Same as Ctrl+D, keeps prefab links
            var copy = Selection.activeGameObject;
            if (!copy || copy == root)
            {
                Selection.objects = selection;
                throw new InvalidOperationException(T("复制物体失败。", "Could not duplicate the object.", "オブジェクトを複製できませんでした。"));
            }
            Undo.RecordObjects(new Object[] {root, copy}, "Contrejour");
            copy.name = root.name + " (Contrejour)";
            GameObjectUtility.EnsureUniqueNameForSibling(copy);
            root.SetActive(false);
            copy.SetActive(true);
            return copy;
        }

        // ---------------------------------------------------------------- materials
        private static Dictionary<Object, Object> Convert(List<Material> materials, ContrejourAvatarScan scan, Options options, Report report)
        {
            var map = new Dictionary<Object, Object>();
            var jobs = new List<(Material source, string counterpart)>();
            foreach (var material in materials)
            {
                if (!IsLilToon(material)) continue;
                var counterpart = Counterpart(material, out var skip);
                if (counterpart != null) jobs.Add((material, counterpart));
                else if (skip == ContrejourPlusRules.Skip.Lite)
                    report.Add(Level.Skipped, material.name, material, T("lilToon Lite 是给手机用的简化着色器，没有转换。需要的话先在 lilToon 面板里把它改成普通版本。", "lilToon Lite is a simplified shader for mobile and was not converted. Switch the material to the regular version in lilToon first if you need it.", "lilToon Lite はモバイル向けの簡易シェーダーのため変換していません。必要な場合は、先に lilToon 側で通常版に変更してください。"));
                else report.Add(Level.Skipped, material.name, material, T($"\"{material.shader.name}\" 是 lilToon 的内部着色器，没有转换。", $"\"{material.shader.name}\" is an internal shader of lilToon and was not converted.", $"\"{material.shader.name}\" は lilToon の内部シェーダーのため変換していません。"));
            }

            // Shaders first: enabling slots reimports them
            var shaders = jobs.Select(j => j.counterpart).Distinct().ToDictionary(n => n, LoadShader);
            if (options.extraSlots)
            {
                ContrejourSetup.EnableSlots(shaders.Where(s => s.Value && s.Key != "Fake Shadow").Select(s => ShaderPath(s.Key)).ToList());
                foreach (var name in shaders.Keys.ToList()) shaders[name] = LoadShader(name);
            }

            var setting = LilToonSetting.Load();
            try
            {
                for (int i = 0; i < jobs.Count; i++)
                {
                    var (source, counterpart) = jobs[i];
                    EditorUtility.DisplayProgressBar("Contrejour", source.name, (float)i / jobs.Count);
                    var shader = shaders[counterpart];
                    if (!shader || ShaderUtil.ShaderHasError(shader))
                    {
                        report.Add(Level.Skipped, source.name, source, ShaderProblem(counterpart, shader));
                        continue;
                    }
                    var entry = report.Add(Level.Converted, source.name, source);
                    entry.result = map[source] = ConvertMaterial(source, shader, counterpart, scan?.AnimatedOn(source) ?? Enumerable.Empty<string>(), options, setting, entry);
                }
            }
            finally { EditorUtility.ClearProgressBar(); }

            AssetDatabase.SaveAssets();
            if (jobs.Count > 0) setting.AddTo(report);
            return map;
        }

        private static string ShaderPath(string counterpart) => $"Packages/com.ghroth.contrejour/Shaders/Plus/{counterpart}.scshader";

        // Not with Shader.Find: Unity only knows the names of shaders made by an importer after they were registered, which Shader Core does not do
        private static Shader LoadShader(string counterpart) => AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath(counterpart));

        private static string ShaderProblem(string counterpart, Shader shader)
        {
            var name = ContrejourPlusRules.Prefix + counterpart;
            if (!shader)
                return T($"没有转换：无法加载着色器 \"{name}\"（{ShaderPath(counterpart)}）。请确认 Shader Core 是 0.3.0 或更新，然后重新安装 Contrejour。",
                    $"Not converted: the shader \"{name}\" could not be loaded ({ShaderPath(counterpart)}). Check that Shader Core is 0.3.0 or newer, then reinstall Contrejour.",
                    $"変換していません：シェーダー \"{name}\" を読み込めませんでした（{ShaderPath(counterpart)}）。Shader Core が 0.3.0 以降であることを確認し、Contrejour を再インストールしてください。");
            var errors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                .Select(m => $"{m.message} ({m.file}:{m.line})").Distinct().Take(3);
            return T($"没有转换：着色器 \"{name}\" 编译出错：", $"Not converted: the shader \"{name}\" has errors: ", $"変換していません：シェーダー \"{name}\" にエラーがあります：") + string.Join("\n", errors);
        }

        private static Material ConvertMaterial(Material source, Shader shader, string counterpart, IEnumerable<string> animated, Options options, LilToonSetting setting, Entry entry)
        {
            var key = Key(source);
            var folder = FolderFor(AssetDatabase.GetAssetPath(source));
            var existing = key == null ? null : FindConverted(folder, key);
            var material = existing;
            if (!existing || options.overwrite)
            {
                material = Create(source, shader, counterpart, options, setting, entry);
                if (existing)
                {
                    // Keeps the file, so everything that already uses it is updated as well
                    ContrejourPlus.Keep(material, ContrejourPlus.Kept(existing));
                    material.name = existing.name;
                    EditorUtility.CopySerialized(material, existing);
                    Object.DestroyImmediate(material);
                    material = existing;
                    EditorUtility.SetDirty(material);
                    entry.notes.Add(T("覆盖了以前的转换结果。", "Replaced the previous result.", "以前の変換結果を上書きしました。"));
                }
                else SaveAsset(material, folder, source.name, ".mat", key);
            }
            else entry.notes.Add(T("以前转换过，直接沿用（你在新材质上的调整都保留）。", "Converted before. The existing material is reused with all changes you made to it.", "変換済みのため、既存のマテリアルをそのまま使います（調整内容も残ります）。"));

            ContrejourPlus.Keep(material, animated);
            ContrejourPlus.Sync(material);
            EditorUtility.SetDirty(material);
            Describe(source, material, entry);
            return material;
        }

        private static readonly string[] LightModes = {"Always", "ForwardBase", "ForwardAdd", "ShadowCaster", "Meta", "SRPDefaultUnlit"};

        private static Material Create(Material source, Shader shader, string counterpart, Options options, LilToonSetting setting, Entry entry)
        {
            // Starts from an empty material: no leftovers of other shaders, and material variants become independent materials
            var material = new Material(shader) {name = source.name};
            var unknown = new List<string>();
            var from = source.shader;
            for (int i = 0; i < from.GetPropertyCount(); i++)
            {
                var name = from.GetPropertyName(i);
                var type = from.GetPropertyType(i);
                int target = shader.FindPropertyIndex(name);
                if (target < 0 || Storage(shader.GetPropertyType(target)) != Storage(type))
                {
                    if (name != "_DummyProperty" && !IsDefault(source, i)) unknown.Add(name);
                    continue;
                }
                switch (Storage(type))
                {
                    case ShaderPropertyType.Color: material.SetColor(name, source.GetColor(name)); break;
                    case ShaderPropertyType.Vector: material.SetVector(name, source.GetVector(name)); break;
                    case ShaderPropertyType.Float: material.SetFloat(name, source.GetFloat(name)); break;
                    case ShaderPropertyType.Int: material.SetInteger(name, source.GetInteger(name)); break;
                    case ShaderPropertyType.Texture:
                        material.SetTexture(name, source.GetTexture(name));
                        material.SetTextureScale(name, source.GetTextureScale(name));
                        material.SetTextureOffset(name, source.GetTextureOffset(name));
                        break;
                }
            }

            // lilToonMulti has this per material, all others follow the project setting
            if (!from.name.Substring(from.name.LastIndexOf('/') + 1).Contains("Multi") && material.HasProperty("_UseClippingCanceller"))
                material.SetFloat("_UseClippingCanceller", setting.LIL_FEATURE_CLIPPING_CANCELLER ? 1 : 0);
            if (options.lilStyle && material.HasProperty("_CJStyle")) material.SetFloat("_CJStyle", 1);

            material.enableInstancing = source.enableInstancing;
            material.doubleSidedGI = source.doubleSidedGI;
            material.globalIlluminationFlags = source.globalIlluminationFlags;
            using (var so = new SerializedObject(source))
            {
                var tags = so.FindProperty("stringTagMap");
                for (int i = 0; tags != null && i < tags.arraySize; i++)
                {
                    var tag = tags.GetArrayElementAtIndex(i);
                    material.SetOverrideTag(tag.FindPropertyRelative("first").stringValue, tag.FindPropertyRelative("second").stringValue);
                }
                var disabled = so.FindProperty("disabledShaderPasses");
                for (int i = 0; disabled != null && i < disabled.arraySize; i++)
                    material.SetShaderPassEnabled(disabled.GetArrayElementAtIndex(i).stringValue, false);
                int queue = so.FindProperty("m_CustomRenderQueue")?.intValue ?? -1;
                if (queue >= 0) material.renderQueue = queue;
            }
            // Effective values, for variants and for shaders whose defaults differ (lilToonMulti)
            foreach (var pass in LightModes)
                if (!source.GetShaderPassEnabled(pass)) material.SetShaderPassEnabled(pass, false);
            if (material.renderQueue != source.renderQueue) material.renderQueue = source.renderQueue;
            foreach (var tag in new[] {"RenderType", "IgnoreProjector", "DisableBatching", "ForceNoShadowCasting"})
            {
                var value = source.GetTag(tag, false);
                if (value != "" && value != material.GetTag(tag, false)) material.SetOverrideTag(tag, value);
            }
            if (material.GetTag("VRCFallback", false) == "")
            {
                bool doubleSided = material.HasProperty("_Cull") && material.GetFloat("_Cull") == 0;
                material.SetOverrideTag("VRCFallback", ContrejourPlusRules.Fallback(counterpart, doubleSided));
            }

            if (IsCustom(from))
                entry.Add(Level.Warning, T($"\"{from.name}\" 是第三方改版 lilToon，只转换了标准部分，它自己增加的效果不会保留。", $"\"{from.name}\" is a customized lilToon. Only the standard part was converted, its own effects are lost.", $"\"{from.name}\" は改変版 lilToon です。標準部分だけを変換し、独自の効果は引き継がれません。"));
            if (unknown.Count > 0)
                entry.Add(Level.Warning, T("没有对应项的属性：", "Properties without counterpart: ", "対応する項目がないプロパティ：") + string.Join(", ", unknown));
            int version = from.FindPropertyIndex("_lilToonVersion");
            if (version >= 0 && from.GetPropertyDefaultFloatValue(version) > KnownVersion)
                entry.Add(Level.Notice, T("你的 lilToon 比 2.4.1 新，新版本增加或改动的效果可能不同。", "Your lilToon is newer than 2.4.1. Effects that were added or changed since then may look different.", "お使いの lilToon は 2.4.1 より新しいため、追加または変更された効果は見た目が異なる場合があります。"));
            return material;
        }

        private static ShaderPropertyType Storage(ShaderPropertyType type) => type == ShaderPropertyType.Range ? ShaderPropertyType.Float : type;

        private static bool IsDefault(Material material, int index)
        {
            var shader = material.shader;
            var name = shader.GetPropertyName(index);
            switch (Storage(shader.GetPropertyType(index)))
            {
                case ShaderPropertyType.Color: return (Vector4)material.GetColor(name) == shader.GetPropertyDefaultVectorValue(index);
                case ShaderPropertyType.Vector: return material.GetVector(name) == shader.GetPropertyDefaultVectorValue(index);
                case ShaderPropertyType.Float: return Mathf.Approximately(material.GetFloat(name), shader.GetPropertyDefaultFloatValue(index));
                case ShaderPropertyType.Int: return material.GetInteger(name) == shader.GetPropertyDefaultIntValue(index);
                default: return !material.GetTexture(name);
            }
        }

        private static void Describe(Material source, Material material, Entry entry)
        {
            bool On(string name) => material.HasProperty(name) && material.GetFloat(name) != 0;
            var kept = ContrejourPlus.Kept(material);
            if (!On("_CJStyle"))
            {
                if (material.HasProperty("_CJShade") && (On("_UseShadow") || kept.Contains("_UseShadow")) && !On("_CJShade"))
                    entry.Add(Level.Notice, T($"三层阴影：数值已转换，默认关闭。右键材质 > Contrejour > {ContrejourMenu.ShadeOn}。", $"Shade: the values are converted, but it is off by default. Right-click the material > Contrejour > {ContrejourMenu.ShadeOn}.", $"影：値は変換済みですが、既定でオフです。マテリアルを右クリック > Contrejour > {ContrejourMenu.ShadeOn}")
                        + (kept.Contains("_UseShadow") ? T(" 有动画在控制它，打开后动画才有效果。", " An animation controls it, which only works after you turn it on.", " アニメーションで制御されていますが、オンにするまで反映されません。") : ""));
                if (material.HasProperty("_CJLilBacklight") && (On("_UseBacklight") || kept.Contains("_UseBacklight")) && !On("_CJLilBacklight"))
                    entry.Add(Level.Notice, T($"lilToon 背光：数值已转换，默认关闭（改用 Contrejour 背光）。右键材质 > Contrejour > {ContrejourMenu.BacklightOn}。", $"lilToon backlight: the values are converted, but it is off by default in favor of Contrejour's backlight. Right-click the material > Contrejour > {ContrejourMenu.BacklightOn}.", $"lilToon の逆光：値は変換済みですが、Contrejour の逆光を使うため既定でオフです。マテリアルを右クリック > Contrejour > {ContrejourMenu.BacklightOn}"));
            }
            if (kept.Count > 0) entry.notes.Add(T("动画会改动的功能已保持可用：", "Kept available for animations: ", "アニメーションで変わるため有効なままにした機能：") + string.Join(", ", kept.OrderBy(k => k)));
            using var so = new SerializedObject(source);
            if (so.FindProperty("m_Parent")?.objectReferenceValue)
                entry.notes.Add(T("原材质是 Material Variant，新材质是独立材质，不再跟随父材质。", "The original is a Material Variant. The new material is independent and no longer follows its parent.", "元は Material Variant です。新しいマテリアルは独立しており、親の変更には追従しません。"));
        }

        // ---------------------------------------------------------------- files
        /// <summary>Identifies an original asset, null for objects that only exist in the scene</summary>
        private static string Key(Object source) =>
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out var guid, out long id) && !string.IsNullOrEmpty(guid) ? $"{SourceKey}{guid}:{id}" : null;

        /// <summary>Copies of copies still lead back to the first original</summary>
        private static string KeyOfOriginal(Object source)
        {
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(source));
            return importer && importer.userData != null && importer.userData.StartsWith(SourceKey) ? importer.userData : Key(source);
        }

        /// <summary>The asset a converted asset was made from</summary>
        public static Object SourceOf(Object converted)
        {
            var path = AssetDatabase.GetAssetPath(converted);
            if (string.IsNullOrEmpty(path)) return null;
            var importer = AssetImporter.GetAtPath(path);
            if (!importer || string.IsNullOrEmpty(importer.userData) || !importer.userData.StartsWith(SourceKey)) return null;
            var parts = importer.userData.Substring(SourceKey.Length).Split(':');
            if (parts.Length != 2) return null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(parts[0])))
                if (o && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out _, out long id) && id.ToString() == parts[1]) return o;
            return null;
        }

        private static Material FindConverted(string folder, string key)
        {
            if (!Directory.Exists(folder)) return null;
            foreach (var file in Directory.GetFiles(folder, "*.mat"))
            {
                var path = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(path);
                if (!importer || importer.userData != key) continue;
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (ContrejourPlus.IsPlus(material)) return material;
            }
            return null;
        }

        private static string FolderFor(string path) =>
            path.StartsWith("Assets/") ? Path.GetDirectoryName(path).Replace('\\', '/') + "/" + OutputFolder : DefaultFolder;

        private static void CreateFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            CreateFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private static string NewPath(string folder, string name, string extension)
        {
            CreateFolder(folder);
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            name = name.Replace('/', '_').Replace('\\', '_').Trim();
            return AssetDatabase.GenerateUniqueAssetPath($"{folder}/{(name == "" ? "Unnamed" : name)}{extension}");
        }

        private static void SaveAsset(Object asset, string folder, string name, string extension, string key)
        {
            var path = NewPath(folder, name, extension);
            AssetDatabase.CreateAsset(asset, path);
            Mark(path, key);
        }

        private static void Mark(string path, string key)
        {
            var importer = AssetImporter.GetAtPath(path);
            if (!importer || key == null) return;
            importer.userData = key;
            EditorUtility.SetDirty(importer);
            AssetDatabase.WriteImportSettingsIfDirty(path);
        }

        // ---------------------------------------------------------------- animations
        /// <summary>
        /// Clips that swap materials have to point to the new ones. Copies those clips and every controller above them, whole files at a time.
        /// Curves on material values need no change because the property names are the same.
        /// </summary>
        private static void CloneAnimations(ContrejourAvatarScan scan, Dictionary<Object, Object> map, Report report)
        {
            var nodes = scan.NodesUsing(map.ContainsKey);
            var clones = new List<Object>();
            foreach (var node in nodes)
            {
                var folder = FolderFor(node.path);
                if (node.file)
                {
                    var path = NewPath(folder, Path.GetFileNameWithoutExtension(node.path), Path.GetExtension(node.path));
                    if (!AssetDatabase.CopyAsset(node.path, path))
                    {
                        report.Add(Level.Warning, node.main.name, node.main, T("复制失败，里面切换材质的动画仍然指向原材质。", "Could not be copied. Its material swaps still use the original materials.", "複製できませんでした。マテリアルの切り替えは元のマテリアルを参照したままです。"));
                        continue;
                    }
                    Mark(path, KeyOfOriginal(node.main));
                    // File IDs survive the copy
                    var copies = new Dictionary<long, Object>();
                    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                        if (o && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out _, out long id)) copies[id] = o;
                    foreach (var o in node.objects)
                        if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out _, out long id) && copies.TryGetValue(id, out var copy))
                        {
                            map[o] = copy;
                            clones.Add(copy);
                        }
                    report.Add(Level.Converted, node.main.name, node.main, T("含有切换材质的动画，复制了一份并指向新材质。", "Contains material swaps. A copy was made that uses the new materials.", "マテリアルを切り替えるアニメーションを含むため、複製して新しいマテリアルを参照するようにしました。")).result = AssetDatabase.LoadMainAssetAtPath(path);
                }
                else
                {
                    var copy = Object.Instantiate(node.main);
                    copy.name = node.main.name;
                    copy.hideFlags = HideFlags.None;
                    SaveAsset(copy, folder, copy.name, copy is AnimationClip ? ".anim" : ".asset", KeyOfOriginal(node.main));
                    map[node.main] = copy;
                    clones.Add(copy);
                    report.Add(Level.Converted, node.main.name, node.main, T("含有切换材质的动画，复制了一份并指向新材质。", "Contains material swaps. A copy was made that uses the new materials.", "マテリアルを切り替えるアニメーションを含むため、複製して新しいマテリアルを参照するようにしました。")).result = copy;
                }
            }

            foreach (var clone in clones)
            {
                if (clone is AnimationClip clip) ReplaceInClip(clip, map);
                else
                {
                    using var so = new SerializedObject(clone);
                    if (ReplaceReferences(so, map) > 0) so.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorUtility.SetDirty(clone);
            }
        }

        private static void ReplaceInClip(AnimationClip clip, Dictionary<Object, Object> map)
        {
            foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                bool changed = false;
                for (int i = 0; i < keys.Length; i++)
                {
                    if (!keys[i].value || !map.TryGetValue(keys[i].value, out var value)) continue;
                    keys[i].value = value;
                    changed = true;
                }
                if (changed) AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            }
        }

        // ---------------------------------------------------------------- references
        private static int ReplaceReferences(SerializedObject so, Dictionary<Object, Object> map)
        {
            // Collected first: writing while iterating can invalidate the iterator
            var paths = new List<(string path, Object value)>();
            ContrejourAvatarScan.Walk(so, p =>
            {
                if (map.TryGetValue(p.objectReferenceValue, out var value)) paths.Add((p.propertyPath, value));
            });
            foreach (var (path, value) in paths) so.FindProperty(path).objectReferenceValue = value;
            return paths.Count;
        }

        /// <summary>Only materials and animation assets are in the map, so links to objects and prefabs stay as they are</summary>
        private static int Replace(IEnumerable<Component> components, Dictionary<Object, Object> map, Report report)
        {
            int count = 0;
            foreach (var component in components)
            {
                if (!component) continue;
                try
                {
                    using var so = new SerializedObject(component);
                    int found = ReplaceReferences(so, map);
                    if (found > 0) so.ApplyModifiedProperties();
                    count += found;
                }
                catch (Exception e)
                {
                    Debug.LogException(e, component);
                    report.Add(Level.Warning, component.name, component, T($"{component.GetType().Name} 组件无法改写，请手动替换里面的材质。", $"The {component.GetType().Name} component could not be changed. Replace its materials by hand.", $"{component.GetType().Name} コンポーネントを書き換えられませんでした。マテリアルを手動で置き換えてください。"));
                }
            }
            return count;
        }

        private static void ReportObject(ContrejourAvatarScan scan, Dictionary<Object, Object> map, Report report)
        {
            if (map.Count == 0 && scan.materials.Any(IsLilToon))
                report.Add(Level.Skipped, scan.root.name, scan.root, T("没有材质转换成功，模型没有改动，也没有创建克隆。原因见各个材质的说明。", "No material could be converted, so the model is unchanged and no clone was made. The reasons are listed with the materials.", "変換できたマテリアルがないため、モデルは変更されず、複製も作成されていません。理由は各マテリアルの説明をご覧ください。"));
            else if (map.Count == 0) report.Add(Level.Notice, scan.root.name, scan.root, T("没有找到可以转换的 lilToon 材质。", "No lilToon material to convert was found.", "変換できる lilToon マテリアルが見つかりませんでした。"));
            foreach (var group in scan.materials.Where(m => m.shader && !IsLilToon(m) && !ContrejourPlus.IsPlus(m)).GroupBy(m => m.shader.name))
                report.Add(Level.Skipped, group.Key, group.First(), T($"不是 lilToon，没有改动（{group.Count()} 个材质）：", $"Not lilToon, unchanged ({group.Count()} material(s)): ", $"lilToon ではないため変更していません（{group.Count()} 個）：") + string.Join(", ", group.Select(m => m.name)));
            foreach (var pair in scan.others)
            {
                var used = EditorUtility.CollectDependencies(new[] {pair.Key}).OfType<Material>().Where(IsLilToon).Select(m => m.name).Distinct().ToList();
                if (used.Count == 0) continue;
                report.Add(Level.Warning, pair.Key.name, pair.Value, T($"{pair.Value.GetType().Name} 引用的资源 \"{pair.Key.name}\" 里还有 lilToon 材质，需要手动处理：", $"The asset \"{pair.Key.name}\" used by {pair.Value.GetType().Name} still contains lilToon materials that have to be handled by hand: ", $"{pair.Value.GetType().Name} が参照するアセット \"{pair.Key.name}\" に lilToon マテリアルが残っています。手動で対応してください：") + string.Join(", ", used));
            }
            if (scan.missingScripts > 0)
                report.Add(Level.Warning, scan.root.name, scan.root, T($"有 {scan.missingScripts} 个丢失的脚本，它们引用的材质无法检查。", $"{scan.missingScripts} missing script(s). Materials used by them could not be checked.", $"見つからないスクリプトが {scan.missingScripts} 個あります。それらが参照するマテリアルは確認できません。"));
        }

        /// <summary>Points everything back to the original materials and animations. The converted files stay in the project.</summary>
        public static int Restore(GameObject root)
        {
            var scan = new ContrejourAvatarScan(root);
            var map = new Dictionary<Object, Object>();
            foreach (var asset in scan.components.SelectMany(ContrejourAvatarScan.References).Where(o => o is Material || ContrejourAvatarScan.IsAnimation(o)).Distinct())
            {
                var source = SourceOf(asset);
                if (source) map[asset] = source;
            }
            Undo.SetCurrentGroupName("Contrejour: " + root.name);
            return Replace(scan.components, map, new Report());
        }

        // ---------------------------------------------------------------- lilToon project setting
        /// <summary>Read from the file, lilToon itself does not have to be referenced</summary>
        [Serializable]
        private class LilToonSetting
        {
            public bool LIL_FEATURE_CLIPPING_CANCELLER = false;
            public bool LIL_OPTIMIZE_APPLY_SHADOW_FA = true;
            public bool LIL_OPTIMIZE_USE_FORWARDADD = true;
            public bool LIL_OPTIMIZE_USE_FORWARDADD_SHADOW = false;
            public bool LIL_OPTIMIZE_USE_LIGHTMAP = false;
            public bool LIL_OPTIMIZE_USE_VRCLIGHTVOLUMES = true;

            public static LilToonSetting Load()
            {
                var setting = new LilToonSetting();
                Read(setting, "ProjectSettings/lilToonSetting.json");
                var shader = Shader.Find("lilToon");
                var path = shader ? AssetDatabase.GetAssetPath(shader) : "";
                // <lilToon>/Shader/lts.shader -> <lilToon>/SettingLock.json, overrides the project setting
                if (path != "") Read(setting, Path.GetDirectoryName(Path.GetDirectoryName(path)) + "/SettingLock.json");
                return setting;
            }

            private static void Read(LilToonSetting setting, string path)
            {
                try { if (File.Exists(path)) JsonUtility.FromJsonOverwrite(File.ReadAllText(path), setting); }
                catch (Exception e) { Debug.LogWarning($"[Contrejour] {path}: {e.Message}"); }
            }

            public void AddTo(Report report)
            {
                var changed = new List<string>();
                if (!LIL_OPTIMIZE_APPLY_SHADOW_FA) changed.Add(nameof(LIL_OPTIMIZE_APPLY_SHADOW_FA));
                if (!LIL_OPTIMIZE_USE_FORWARDADD) changed.Add(nameof(LIL_OPTIMIZE_USE_FORWARDADD));
                if (LIL_OPTIMIZE_USE_FORWARDADD_SHADOW) changed.Add(nameof(LIL_OPTIMIZE_USE_FORWARDADD_SHADOW));
                if (LIL_OPTIMIZE_USE_LIGHTMAP) changed.Add(nameof(LIL_OPTIMIZE_USE_LIGHTMAP));
                if (!LIL_OPTIMIZE_USE_VRCLIGHTVOLUMES) changed.Add(nameof(LIL_OPTIMIZE_USE_VRCLIGHTVOLUMES));
                if (changed.Count > 0)
                    report.Add(Level.Notice, T("lilToon 项目设置", "lilToon project settings", "lilToon のプロジェクト設定"), null, T("这些光照选项和 lilToon 默认值不同，新着色器使用默认值，点光源等场合可能有差别：", "These lighting options differ from lilToon's defaults. The new shaders use the defaults, so point lights and similar cases may look different: ", "次のライト設定が lilToon の既定値と異なります。新しいシェーダーは既定値を使うため、ポイントライトなどで差が出る場合があります：") + string.Join(", ", changed));
            }
        }
    }
}
