using System;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;

[assembly: InternalsVisibleTo("com.ghroth.contrejour.Editor")]
[assembly: InternalsVisibleTo("com.ghroth.contrejour.Dimmer.Editor")]
[assembly: InternalsVisibleTo("com.ghroth.contrejour.Dimmer.Build")]

namespace Ghroth.Contrejour
{
    internal enum Language { English, Chinese, Japanese }

    /// <summary>
    /// Texts of the converter and the light menu. Labels of the material inspector are in the lang folders next to the shaders.
    /// </summary>
    internal static class ContrejourText
    {
        private const string Key = "com.ghroth.contrejour.language";
        private static readonly string[] Names = {"English", "简体中文", "日本語"}; // order of Language

        private static object settings;
        private static FieldInfo settingsLanguage;
        private static bool searched;

        public static string T(string zh, string en, string ja) => Pick(Current, zh, en, ja);

        public static string Pick(Language language, string zh, string en, string ja) => language switch
        {
            Language.Chinese => zh,
            Language.Japanese => ja,
            _ => en,
        };

        /// <summary>The user's choice, otherwise the language of Shader Core's inspector, otherwise the one of the system</summary>
        public static Language Current
        {
            get
            {
                int chosen = EditorPrefs.GetInt(Key, -1);
                return chosen >= 0 && chosen < Names.Length ? (Language)chosen : Automatic();
            }
        }

        public static Language FromCode(string code)
        {
            if (code.StartsWith("zh", StringComparison.OrdinalIgnoreCase)) return Language.Chinese;
            return code.StartsWith("ja", StringComparison.OrdinalIgnoreCase) ? Language.Japanese : Language.English;
        }

        private static Language Automatic()
        {
            var code = ShaderCoreLanguage();
            if (string.IsNullOrEmpty(code)) code = CultureInfo.CurrentCulture.Name;
            if (!string.IsNullOrEmpty(code)) return FromCode(code);
            return Application.systemLanguage switch
            {
                SystemLanguage.Chinese or SystemLanguage.ChineseSimplified or SystemLanguage.ChineseTraditional => Language.Chinese,
                SystemLanguage.Japanese => Language.Japanese,
                _ => Language.English,
            };
        }

        // Internal in Shader Core, and the light menu has to work without it
        private static string ShaderCoreLanguage()
        {
            try
            {
                if (!searched)
                {
                    searched = true;
                    var type = Type.GetType("jp.lilxyzw.shadercore.Settings, jp.lilxyzw.shadercore");
                    settingsLanguage = type?.GetField("language");
                    settings = type?.BaseType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                }
                return settings == null ? null : settingsLanguage?.GetValue(settings) as string;
            }
            catch (Exception) { return null; }
        }

        /// <summary>Drop-down with the interface language, shared by all Contrejour tools</summary>
        public static void DrawLanguage()
        {
            int chosen = Mathf.Clamp(EditorPrefs.GetInt(Key, -1), -1, Names.Length - 1);
            // Always readable, whatever the current language is
            var options = new[] {T("自动", "Automatic", "自動") + $" ({Names[(int)Automatic()]})", Names[0], Names[1], Names[2]};
            int selected = EditorGUILayout.Popup("Language / 语言 / 言語", chosen + 1, options) - 1;
            if (selected == chosen) return;
            EditorPrefs.SetInt(Key, selected);
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }
    }

    /// <summary>A text that is looked up when it is shown</summary>
    internal sealed class LocalizedText
    {
        private readonly string zh, en, ja;

        public LocalizedText(string zh, string en, string ja)
        {
            this.zh = zh;
            this.en = en;
            this.ja = ja;
        }

        public string In(Language language) => ContrejourText.Pick(language, zh, en, ja);
        public override string ToString() => In(ContrejourText.Current);
        public static implicit operator string(LocalizedText text) => text.ToString();
    }

    /// <summary>Unity fixes menu names at compile time, so they are in English with the Chinese name behind it</summary>
    internal static class ContrejourMenu
    {
        public const string Assets = "Assets/Contrejour/", Object = "GameObject/Contrejour/", Tools = "Tools/Contrejour/";

        public const string ConvertMaterials = "Convert lilToon Materials（转换 lilToon 材质）";
        public const string ConvertAvatar = "Convert lilToon Avatar（转换 lilToon 模型）";
        public const string Restore = "Restore lilToon Materials（还原 lilToon 材质）";
        public const string LightMenu = "Add Light Menu（添加调光菜单）";
        public const string RefreshAnimated = "Refresh after New Animations（新增动画后刷新）";
        public const string Converter = "lilToon Converter（lilToon 转换器）";
        public const string Compare = "Advanced（高级）/Compare Materials（新旧材质对比）";
        public const string Modules = "Advanced（高级）/Enable Recommended Modules（启用推荐模块）";
        public const string Repair = "Advanced（高级）/Repair Materials（修复材质）";
    }
}
