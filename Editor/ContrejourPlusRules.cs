using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ghroth.Contrejour
{
    /// <summary>
    /// Pure rules shared by the converter and the keyword sync: which "Contrejour Plus" shader replaces a lilToon shader,
    /// and which compile switches a set of material values needs.
    /// The switches follow lilMaterialUtils.SetupMultiMaterial and lilToonSetting.SetupShaderSettingFromMaterial of lilToon (MIT, lilxyzw).
    /// </summary>
    internal static class ContrejourPlusRules
    {
        public const string Prefix = "Contrejour Plus/";
        public const string KeywordPrefix = "_CJ_";

        private static readonly Vector4 DefaultHSVG = new(0, 1, 1, 1);
        private static readonly Vector4 DefaultDecalAnimation = new(1, 1, 1, 30);

        /// <summary>Values of one material. has: the shader knows the property. kept: an animation can change it.</summary>
        public struct Values
        {
            public Func<string, bool> has, kept;
            public Func<string, float> number;
            public Func<string, Vector4> vector;

            public bool On(string name) => has(name) && (kept(name) || number(name) != 0);
            public bool Differs(string name, Vector4 value) => has(name) && (kept(name) || vector(name) != value);
            public bool X(string name) => has(name) && (kept(name) || vector(name).x != 0);
            public bool Z(string name) => has(name) && (kept(name) || vector(name).z != 0);
        }

        // Same keys as KEYWORDS in Tools~/build_plus.py
        public static readonly (string key, Func<Values, bool> rule)[] Keywords =
        {
            ("TONE", v => v.Differs("_MainTexHSVG", DefaultHSVG) || v.On("_MainGradationStrength")),
            ("MAIN2ND", v => v.On("_UseMain2ndTex")),
            ("MAIN3RD", v => v.On("_UseMain3rdTex")),
            ("DECALANIM", v => v.On("_UseMain2ndTex") && v.Differs("_Main2ndTexDecalAnimation", DefaultDecalAnimation)
                || v.On("_UseMain3rdTex") && v.Differs("_Main3rdTexDecalAnimation", DefaultDecalAnimation)),
            ("LAYERDISSOLVE", v => v.On("_UseMain2ndTex") && v.X("_Main2ndDissolveParams") || v.On("_UseMain3rdTex") && v.X("_Main3rdDissolveParams")),
            ("ALPHAMASK", v => v.On("_AlphaMaskMode")),
            ("SHADOW", v => v.On("_UseShadow") && (v.On("_CJStyle") || v.On("_CJShade"))),
            ("RIMSHADE", v => v.On("_UseRimShade")),
            ("BACKLIGHT", v => v.On("_UseBacklight") && (v.On("_CJStyle") || v.On("_CJLilBacklight"))),
            ("EMISSION", v => v.On("_UseEmission")),
            ("EMISSION2ND", v => v.On("_UseEmission2nd")),
            ("NORMAL", v => v.On("_UseBumpMap")),
            ("NORMAL2ND", v => v.On("_UseBump2ndMap")),
            ("ANISOTROPY", v => v.On("_UseAnisotropy")),
            ("REFLECTION", v => v.On("_UseReflection")),
            ("MATCAP", v => v.On("_UseMatCap")),
            ("MATCAP2ND", v => v.On("_UseMatCap2nd")),
            ("MATCAPNORMAL", v => v.On("_UseMatCap") && v.On("_MatCapCustomNormal") || v.On("_UseMatCap2nd") && v.On("_MatCap2ndCustomNormal")),
            ("RIM", v => v.On("_UseRim")),
            ("GLITTER", v => v.On("_UseGlitter")),
            ("PARALLAX", v => v.On("_UseParallax")),
            ("DISTANCEFADE", v => v.Z("_DistanceFade")),
            ("AUDIOLINK", v => v.On("_UseAudioLink")),
            ("DISSOLVE", v => v.X("_DissolveParams")),
            ("DITHER", v => v.On("_UseDither")),
            ("IDMASK", UsesIDMask),
            ("UDIM", v => v.On("_UDIMDiscardCompile")),
            ("OUTLINETONE", v => v.Differs("_OutlineTexHSVG", DefaultHSVG)),
            ("CLIPCANCEL", v => v.On("_UseClippingCanceller")),
        };

        private static bool UsesIDMask(Values v)
        {
            if (v.On("_IDMaskCompile") || v.On("_IDMaskIsBitmap")) return true;
            for (int i = 1; i <= 8; i++)
                if (v.On("_IDMask" + i) || v.On("_IDMaskPrior" + i) || v.kept("_IDMaskIndex" + i)) return true;
            return false;
        }

        private static HashSet<string> featureProperties;
        /// <summary>Every property that takes part in the rules above</summary>
        public static HashSet<string> FeatureProperties
        {
            get
            {
                if (featureProperties != null) return featureProperties;
                var names = new HashSet<string>();
                // Answering differently each time walks through both sides of && and ||
                foreach (var answer in new[] {true, false})
                {
                    var values = new Values {has = _ => true, number = _ => 0, vector = _ => Vector4.zero};
                    values.kept = name => { names.Add(name); return answer; };
                    foreach (var (_, rule) in Keywords) rule(values);
                }
                names.UnionWith(new[]
                {
                    "_MainTexHSVG", "_MainGradationStrength", "_Main2ndTexDecalAnimation", "_Main3rdTexDecalAnimation", "_Main2ndDissolveParams",
                    "_Main3rdDissolveParams", "_MatCapCustomNormal", "_MatCap2ndCustomNormal", "_CJStyle", "_CJShade", "_CJLilBacklight",
                });
                return featureProperties = names;
            }
        }

        /// <summary>"material._MainTexHSVG.x" -> "_MainTexHSVG", null for anything that is not a material property</summary>
        public static string PropertyOfCurve(string curve)
        {
            if (string.IsNullOrEmpty(curve) || !curve.StartsWith("material.")) return null;
            var name = curve.Substring(9);
            return name.Length > 2 && name[name.Length - 2] == '.' ? name.Substring(0, name.Length - 2) : name;
        }

        public enum Skip { None, NotLilToon, Lite, Internal }

        /// <summary>
        /// Name of the counterpart without prefix. Understands lilToon's own shaders, lilToonMulti and the naming scheme of
        /// custom shaders ("Hidden/Name/Tessellation/CutoutOutline", "Name/[Optional] FurOnly/TwoPass").
        /// </summary>
        public static string Counterpart(string shader, Func<string, float> number, out Skip skip)
        {
            skip = Skip.None;
            var parts = shader.Split('/');
            var tail = parts[parts.Length - 1];
            if (tail.StartsWith("ltspass") || tail.StartsWith("ltsother")) { skip = Skip.Internal; return null; }
            if (parts.Length > 1)
            {
                var group = parts[parts.Length - 2];
                if (group == "Tessellation" || group == "Lite" || group.StartsWith("[Optional]")) tail = group + tail;
            }
            bool Has(string s) => tail.IndexOf(s, StringComparison.Ordinal) >= 0;

            if (Has("Lite")) { skip = Skip.Lite; return null; }
            if (Has("FakeShadow")) return "Fake Shadow";
            if (Has("Gem")) return "Gem";
            if (Has("Refraction")) return Has("Blur") ? "Refraction Blur" : "Refraction";

            bool outline = Has("Outline");
            if (Has("Multi"))
            {
                int mode = (int)number("_TransparentMode");
                if (Has("Fur")) return mode == 2 || mode == 4 ? "Fur Transparent" : "Fur Cutout";
                // Before 1.2.8 the outline was a toggle, lilToon migrates such materials the same way
                if (number("_lilToonVersion") < 21 && number("_UseOutline") != 0) outline = true;
                return (mode == 1 ? "Cutout" : mode == 2 ? "Transparent" : "Opaque") + (outline ? " Outline" : "");
            }

            var passes = Has("OnePass") ? " One Pass" : Has("TwoPass") ? " Two Pass" : "";
            if (Has("Fur")) return "Fur " + (Has("FurOnly") ? "Only " : "") + (passes != "" ? "Two Pass" : Has("Cutout") ? "Cutout" : "Transparent");
            if (Has("Overlay")) return "Overlay" + passes;

            var name = Has("Cutout") ? "Cutout" : Has("Transparent") ? "Transparent" + passes : "Opaque";
            if (Has("Tessellation")) name = "Tessellation " + name;
            return name + (Has("OutlineOnly") ? " Outline Only" : outline ? " Outline" : "");
        }

        /// <summary>
        /// VRChat guesses the fallback of blocked shaders from the shader name. The new names no longer say "Toon", so it has to be spelled out.
        /// Layers that only make sense on top of another mesh are hidden instead of covering it.
        /// </summary>
        public static string Fallback(string counterpart, bool doubleSided)
        {
            foreach (var s in new[] {"Fake Shadow", "Overlay", "Outline Only", "Fur Only"})
                if (counterpart.Contains(s)) return "Hidden";
            var tag = counterpart.Contains("Opaque") ? "Toon" : counterpart.Contains("Cutout") ? "ToonCutout" : "ToonTransparent";
            return doubleSided ? tag + "DoubleSided" : tag;
        }
    }
}
