using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using jp.lilxyzw.shadercore;
using UnityEditor;
using UnityEngine;

namespace Ghroth.Contrejour
{
    /// <summary>
    /// Keeps the compile switches (_CJ_* keywords) of "Contrejour Plus" materials in line with their values,
    /// so features that are off cost nothing and features that are on or animated are always compiled.
    /// </summary>
    [InitializeOnLoad]
    internal static class ContrejourPlus
    {
        /// <summary>Material tag with the properties that animations change. Their features stay compiled even when the value is 0.</summary>
        public const string KeepTag = "CJKeep";

        static ContrejourPlus()
        {
            // The attribute only marks properties, the drawer next to it draws them
            AttributeActions.AddDecorator("CJFeature", (_, _, _) => { });
            AttributeActions.AddValueChangeAction("CJFeature", (property, _) =>
            {
                var targets = property.targets;
                SyncAll(targets);
                EditorApplication.delayCall += () => SyncAll(targets);
            });
            ObjectChangeEvents.changesPublished += OnChanges;
            Undo.undoRedoPerformed += () => SyncAll(Selection.objects);
        }

        public static bool IsPlus(Material material) =>
            material && material.shader && material.shader.name.StartsWith(ContrejourPlusRules.Prefix, StringComparison.Ordinal);

        public static HashSet<string> Kept(Material material) =>
            new(material.GetTag(KeepTag, false).Split(new[] {','}, StringSplitOptions.RemoveEmptyEntries));

        /// <summary>Adds animated properties to the ones that are already kept</summary>
        public static bool Keep(Material material, IEnumerable<string> properties)
        {
            var kept = Kept(material);
            int before = kept.Count;
            kept.UnionWith(properties.Where(p => ContrejourPlusRules.FeatureProperties.Contains(p) && material.HasProperty(p)));
            if (kept.Count == before) return false;
            material.SetOverrideTag(KeepTag, string.Join(",", kept.OrderBy(p => p, StringComparer.Ordinal)));
            return true;
        }

        /// <summary>Returns true if a keyword was changed. Marks assets dirty, does not save them.</summary>
        public static bool Sync(Material material)
        {
            if (!IsPlus(material)) return false;
            var kept = Kept(material);
            var values = new ContrejourPlusRules.Values
            {
                has = material.HasProperty,
                kept = kept.Contains,
                number = material.GetFloat,
                vector = material.GetVector,
            };

            bool changed = false;
            var space = material.shader.keywordSpace;
            foreach (var (key, rule) in ContrejourPlusRules.Keywords)
            {
                // Not every shader has every switch. This also protects materials while a shader fails to compile.
                var keyword = space.FindKeyword(ContrejourPlusRules.KeywordPrefix + key);
                if (!keyword.isValid) continue;
                bool on = rule(values);
                if (material.IsKeywordEnabled(keyword) == on) continue;
                material.SetKeyword(keyword, on);
                changed = true;
            }
            if (changed && EditorUtility.IsPersistent(material)) EditorUtility.SetDirty(material);
            return changed;
        }

        private static void SyncAll(IEnumerable<UnityEngine.Object> objects)
        {
            foreach (var o in objects)
                if (o is Material material && material) Sync(material);
        }

        // Covers everything that is not drawn by Shader Core: other scripts, debug inspector, switching the shader
        private static void OnChanges(ref ObjectChangeEventStream stream)
        {
            for (int i = 0; i < stream.length; i++)
            {
                if (stream.GetEventType(i) != ObjectChangeKind.ChangeAssetObjectProperties) continue;
                stream.GetChangeAssetObjectPropertiesEvent(i, out var change);
                if (EditorUtility.InstanceIDToObject(change.instanceId) is Material material) Sync(material);
            }
        }

        private class OnSave : UnityEditor.AssetModificationProcessor
        {
            private static string[] OnWillSaveAssets(string[] paths)
            {
                foreach (var path in paths)
                    if (path.EndsWith(".mat")) Sync(AssetDatabase.LoadAssetAtPath<Material>(path));
                return paths;
            }
        }

        private class OnImport : AssetPostprocessor
        {
            private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                foreach (var path in imported)
                    if (path.EndsWith(".mat")) Sync(AssetDatabase.LoadAssetAtPath<Material>(path));
            }
        }

        // ---------------------------------------------------------------- batch switches
        /// <summary>Materials in the selection: materials, folders, and everything used by selected objects in the scene</summary>
        public static List<Material> SelectedMaterials()
        {
            var result = new HashSet<Material>();
            foreach (var o in Selection.objects)
            {
                if (o is Material material) result.Add(material);
                else if (o is GameObject go) result.UnionWith(new ContrejourAvatarScan(go).materials);
                else if (AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(o)))
                    foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] {AssetDatabase.GetAssetPath(o)}))
                        result.Add(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)));
            }
            result.RemoveWhere(m => !m);
            return result.ToList();
        }

        public static void Set(IEnumerable<Material> materials, string property, float value)
        {
            var targets = materials.Where(m => IsPlus(m) && m.HasProperty(property)).ToArray();
            if (targets.Length == 0)
            {
                EditorUtility.DisplayDialog("Contrejour", ContrejourText.T("选中的内容里没有 Contrejour Plus 材质。", "No Contrejour Plus material is selected."), "OK");
                return;
            }
            Undo.RecordObjects(targets, "Contrejour");
            foreach (var material in targets)
            {
                material.SetFloat(property, value);
                Sync(material);
                EditorUtility.SetDirty(material);
            }
            Debug.Log($"[Contrejour] {property} = {value}: {targets.Length}");
        }

        private const string A = "Assets/Contrejour/", G = "GameObject/Contrejour/";
        private const string StyleCJ = "光照风格：Contrejour", StyleLil = "光照风格：lilToon（与原版一致）", ShadeOn = "三层阴影：开", ShadeOff = "三层阴影：关",
            BackOn = "lilToon 背光：开", BackOff = "lilToon 背光：关";

        // "GameObject/" menus run once per selected object, one run already covers the whole selection
        public static bool Repeated(MenuCommand command) => command.context && Selection.gameObjects.Length > 1 && command.context != Selection.gameObjects[0];
        private static void Set(MenuCommand command, string property, float value)
        {
            if (!Repeated(command)) Set(SelectedMaterials(), property, value);
        }

        [MenuItem(A + StyleCJ, false, 1200)] private static void A1(MenuCommand c) => Set(c, "_CJStyle", 0);
        [MenuItem(A + StyleLil, false, 1201)] private static void A2(MenuCommand c) => Set(c, "_CJStyle", 1);
        [MenuItem(A + ShadeOn, false, 1220)] private static void A3(MenuCommand c) => Set(c, "_CJShade", 1);
        [MenuItem(A + ShadeOff, false, 1221)] private static void A4(MenuCommand c) => Set(c, "_CJShade", 0);
        [MenuItem(A + BackOn, false, 1240)] private static void A5(MenuCommand c) => Set(c, "_CJLilBacklight", 1);
        [MenuItem(A + BackOff, false, 1241)] private static void A6(MenuCommand c) => Set(c, "_CJLilBacklight", 0);
        [MenuItem(G + StyleCJ, false, 21)] private static void G1(MenuCommand c) => Set(c, "_CJStyle", 0);
        [MenuItem(G + StyleLil, false, 21)] private static void G2(MenuCommand c) => Set(c, "_CJStyle", 1);
        [MenuItem(G + ShadeOn, false, 21)] private static void G3(MenuCommand c) => Set(c, "_CJShade", 1);
        [MenuItem(G + ShadeOff, false, 21)] private static void G4(MenuCommand c) => Set(c, "_CJShade", 0);
        [MenuItem(G + BackOn, false, 21)] private static void G5(MenuCommand c) => Set(c, "_CJLilBacklight", 1);
        [MenuItem(G + BackOff, false, 21)] private static void G6(MenuCommand c) => Set(c, "_CJLilBacklight", 0);

        [MenuItem(G + "更新动画用到的功能", false, 21)]
        private static void RefreshAnimated(MenuCommand command)
        {
            if (Repeated(command)) return;
            int count = 0;
            foreach (var root in Selection.gameObjects) count += RefreshAnimated(root);
            Debug.Log(ContrejourText.T($"[Contrejour] 已更新 {count} 个材质。之后新做的动画请再执行一次。", $"[Contrejour] Updated {count} material(s)."));
        }

        /// <summary>Compiles features that animations of this avatar switch on. Needed for animations made after the conversion.</summary>
        public static int RefreshAnimated(GameObject root)
        {
            int count = 0;
            var scan = new ContrejourAvatarScan(root);
            foreach (var material in scan.materials.Where(IsPlus))
            {
                bool changed = Keep(material, scan.AnimatedOn(material));
                changed |= Sync(material);
                if (!changed) continue;
                EditorUtility.SetDirty(material);
                count++;
            }
            if (count > 0) AssetDatabase.SaveAssets();
            return count;
        }

        [MenuItem("Tools/Contrejour/重新同步 Plus 材质开关", false, 40)]
        private static void SyncProject()
        {
            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material"))
                if (Sync(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)))) count++;
            AssetDatabase.SaveAssets();
            Debug.Log(ContrejourText.T($"[Contrejour] 已更新 {count} 个材质。", $"[Contrejour] Updated {count} material(s)."));
        }
    }

    internal static class ContrejourText
    {
        private static bool? english;

        /// <summary>Chinese unless Shader Core's inspector is set to English or Japanese</summary>
        public static string T(string zh, string en)
        {
            english ??= Language().StartsWith("en") || Language().StartsWith("ja");
            return english.Value ? en : zh;
        }

        private static string Language()
        {
            try
            {
                var type = typeof(AttributeActions).Assembly.GetType("jp.lilxyzw.shadercore.Settings", true);
                var instance = type.BaseType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
                return (string)type.GetField("language").GetValue(instance) ?? "";
            }
            catch (Exception) { return CultureInfo.CurrentCulture.Name; }
        }
    }
}
