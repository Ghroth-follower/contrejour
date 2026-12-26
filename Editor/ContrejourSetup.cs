using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using jp.lilxyzw.shadercore;
using UnityEditor;
using UnityEngine;

namespace Ghroth.Contrejour
{
    /// <summary>
    /// Shader Core only enables the modules that sit next to the shader. This also enables NonToon's own
    /// modules, once per project. Shader Core has no public API for it, so its settings are reached by reflection.
    /// </summary>
    internal static class ContrejourSetup
    {
        private const string ShaderGuid = "4c3d16c7d8164a5daf8d5d615126e04b";
        private const string DoneKey = "com.ghroth.contrejour.setup";

        private static readonly string[] Modules =
        {
            "com.ghroth.contrejour.shade",
            "jp.lilxyzw.nontoon.details",
            "jp.lilxyzw.nontoon.distancefade",
            "jp.lilxyzw.nontoon.hairspecular",
            "jp.lilxyzw.nontoon.lighten",
            "jp.lilxyzw.nontoon.matcaps",
            "jp.lilxyzw.nontoon.nearer",
            "jp.lilxyzw.nontoon.rimlight",
            "jp.lilxyzw.nontoon.rimshade",
            "jp.lilxyzw.nontoon.shade",
            "jp.lilxyzw.nontoon.specular",
        };

        private static readonly Dictionary<string, int> Slots = new()
        {
            {"com.ghroth.contrejour.matcap", 2},
            {"com.ghroth.contrejour.emission", 2},
            {"com.ghroth.contrejour.glitter", 1},
        };

        [InitializeOnLoadMethod]
        private static void Init() => EditorApplication.delayCall += () =>
        {
            if (EditorUserSettings.GetConfigValue(DoneKey) == "1") return;
            if (Apply()) EditorUserSettings.SetConfigValue(DoneKey, "1");
        };

        [MenuItem(ContrejourMenu.Tools + ContrejourMenu.Modules, false, 41)]
        private static void Menu()
        {
            if (Apply()) Debug.Log(ContrejourText.T("[Contrejour] 推荐模块已启用。", "[Contrejour] Recommended modules are enabled.", "[Contrejour] 推奨モジュールを有効にしました。"));
        }

        private static bool Apply()
        {
            var path = AssetDatabase.GUIDToAssetPath(ShaderGuid);
            return !string.IsNullOrEmpty(path) && Enable(path, Modules, true);
        }

        /// <summary>Adds the extra matcap, emission and glitter slots to "Contrejour Plus" shaders. Only reimports shaders that lack them.</summary>
        public static void EnableSlots(IEnumerable<string> shaderPaths)
        {
            foreach (var path in shaderPaths) Enable(path, Array.Empty<string>(), false);
        }

        // Only adds what is missing. Slot counts that were raised by the user are kept.
        private static bool Enable(string path, string[] ids, bool force)
        {
            bool changed = force;
            try
            {
                var type = typeof(AttributeActions).Assembly.GetType("jp.lilxyzw.shadercore.ProjectSettings", true);
                var args = new object[] {path, null, null};
                type.GetMethod("GetShaderModules", BindingFlags.Public | BindingFlags.Static).Invoke(null, args);

                var modules = (List<string>)args[1];
                foreach (var id in ids)
                    if (!modules.Contains(id)) modules.Add(id);

                var multi = (IList)args[2];
                var settingType = multi.GetType().GetGenericArguments()[0];
                var nameField = settingType.GetField("name");
                var countField = settingType.GetField("count");
                foreach (var slot in Slots)
                {
                    object setting = null;
                    foreach (var m in multi)
                        if ((string)nameField.GetValue(m) == slot.Key) setting = m;
                    if (setting == null)
                    {
                        setting = Activator.CreateInstance(settingType);
                        nameField.SetValue(setting, slot.Key);
                        multi.Add(setting);
                    }
                    if ((int)countField.GetValue(setting) >= slot.Value) continue;
                    countField.SetValue(setting, slot.Value);
                    changed = true;
                }
                if (!changed) return true;

                var instance = type.BaseType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
                type.GetMethod("Save", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null).Invoke(instance, null);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning(ContrejourText.T("[Contrejour] 无法自动启用模块，请打开 Contrejour 材质，用“Select Modules”手动启用。\n", "[Contrejour] Could not enable modules automatically. Open a Contrejour material and use \"Select Modules\" instead.\n",
                    "[Contrejour] モジュールを自動で有効にできませんでした。Contrejour マテリアルを開き、\"Select Modules\" で有効にしてください。\n") + e);
                return false;
            }
        }
    }
}
