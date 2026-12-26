using UnityEditor;
using UnityEngine;

namespace Ghroth.Contrejour
{
    /// <summary>
    /// VRChat's shader fallback only reads _MainTex, while NonToon based shaders use _BaseTexture.
    /// Copies the texture and picks a fallback that suits the rendering mode whenever a material is saved.
    /// </summary>
    internal class ContrejourFallback : AssetModificationProcessor
    {
        private const string ShaderName = "Contrejour";
        private const string Tag = "VRCFallback";
        private static readonly int BaseTexture = Shader.PropertyToID("_BaseTexture");
        private static readonly int MainTex = Shader.PropertyToID("_MainTex");
        private static readonly int RenderingMode = Shader.PropertyToID("_RenderingMode");

        private static string[] OnWillSaveAssets(string[] paths)
        {
            foreach (var path in paths)
                if (path.EndsWith(".mat")) Sync(AssetDatabase.LoadAssetAtPath<Material>(path));
            return paths;
        }

        /// <summary>Returns true if something was changed</summary>
        public static bool Sync(Material material)
        {
            if (!material || !material.shader || material.shader.name != ShaderName) return false;
            bool changed = false;

            var texture = material.GetTexture(BaseTexture);
            if (texture && material.GetTexture(MainTex) != texture)
            {
                material.SetTexture(MainTex, texture);
                changed = true;
            }

            var fallback = material.GetInteger(RenderingMode) switch
            {
                1 => "ToonCutout",
                2 => "ToonTransparent",
                _ => "Toon",
            };
            if (material.GetTag(Tag, false) != fallback)
            {
                material.SetOverrideTag(Tag, fallback);
                changed = true;
            }
            return changed;
        }
    }
}
