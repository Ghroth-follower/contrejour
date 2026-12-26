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

        // ---------------------------------------------------------------- menus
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

        // "GameObject/" menus run once per selected object, one run already covers the whole selection
        public static bool Repeated(MenuCommand command) => command.context && Selection.gameObjects.Length > 1 && command.context != Selection.gameObjects[0];

        [MenuItem(ContrejourMenu.Object + ContrejourMenu.RefreshAnimated, false, 23)]
        private static void RefreshAnimated(MenuCommand command)
        {
            if (Repeated(command)) return;
            int count = 0;
            foreach (var root in Selection.gameObjects) count += RefreshAnimated(root);
            Debug.Log(ContrejourText.T($"[Contrejour] 已更新 {count} 个材质。", $"[Contrejour] Updated {count} material(s).", $"[Contrejour] {count} 個のマテリアルを更新しました。"));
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

        /// <summary>Brings the compile switches and the VRChat fallback of all materials up to date</summary>
        [MenuItem(ContrejourMenu.Tools + ContrejourMenu.Repair, false, 42)]
        private static void Repair()
        {
            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material"))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (!Sync(material) && !ContrejourFallback.Sync(material)) continue;
                EditorUtility.SetDirty(material);
                count++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log(ContrejourText.T($"[Contrejour] 已更新 {count} 个材质。", $"[Contrejour] Updated {count} material(s).", $"[Contrejour] {count} 個のマテリアルを更新しました。"));
        }
    }
}
