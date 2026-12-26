using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;
using static Ghroth.Contrejour.ContrejourText;

[assembly: InternalsVisibleTo("com.ghroth.contrejour.Dimmer.Build")]

namespace Ghroth.Contrejour.Dimmer
{
    internal enum DimmerKind
    {
        MinLight,
        MaxLight,
        Monochrome,
        Unlit,
        Saturation,
        Temperature,
        Emission,
        LightYaw,
        LightPitch,
    }

    internal enum ShaderFamily
    {
        None,
        Contrejour,
        ContrejourPlus,
        LilToon,
    }

    internal sealed class ControlInfo
    {
        public DimmerKind kind;
        public string field;    // field name in ContrejourDimmer
        public LocalizedText label;
        public LocalizedText tooltip;
        public string parameter;
        public float lower, upper; // limits of the range sliders in the inspector
        public Func<ContrejourDimmer, ContrejourDimmer.Control> get;
    }

    /// <summary>One animated material property of one renderer.</summary>
    internal sealed class Track
    {
        public DimmerKind kind;
        public string property;
        public float original;         // value of the material, used while the dimmer is off
        public float atDefault;        // value at the default position of the dial
        public Func<float, float> map; // control value -> property value
    }

    /// <summary>What the dimmer does to one renderer. Works on materials only, so the inspector can use it as well.</summary>
    internal sealed class RendererPlan
    {
        public readonly List<Track> tracks = new List<Track>();
        public readonly List<string> problems = new List<string>();
        public bool bakeEmission1, bakeEmission2; // _EmissionBlend differs between the slots
        public bool hasTarget;
    }

    internal static class DimmerModel
    {
        public const string Prefix = "Contrejour/Dimmer/";
        public const string EnableParameter = Prefix + "Enable";
        public const string OneParameter = Prefix + "One";
        public const string LlcComponent = "io.github.azukimochi.LightLimitChangerSettings";

        public static readonly ControlInfo[] Controls =
        {
            new ControlInfo {kind = DimmerKind.MinLight, field = "minLight", parameter = "MinLight", lower = 0, upper = 1, get = d => d.minLight,
                label = new LocalizedText("最低亮度", "Min Brightness", "明るさの下限"),
                tooltip = new LocalizedText("越暗的世界里，身体至少保持多亮", "How bright you stay at least in dark worlds", "暗いワールドでも最低限保つ明るさ")},
            new ControlInfo {kind = DimmerKind.MaxLight, field = "maxLight", parameter = "MaxLight", lower = 0, upper = 5, get = d => d.maxLight,
                label = new LocalizedText("最高亮度", "Max Brightness", "明るさの上限"),
                tooltip = new LocalizedText("越亮的世界里，身体最多有多亮", "How bright you get at most in bright worlds", "明るいワールドでの明るさの上限")},
            new ControlInfo {kind = DimmerKind.Monochrome, field = "monochrome", parameter = "Monochrome", lower = 0, upper = 1, get = d => d.monochrome,
                label = new LocalizedText("光照去色", "Monochrome Light", "ライトのモノクロ化"),
                tooltip = new LocalizedText("去掉世界灯光的颜色，只保留明暗", "Removes the color of the world's lights and keeps their brightness", "ワールドのライトの色を取り除き、明暗だけを残します")},
            new ControlInfo {kind = DimmerKind.Unlit, field = "unlit", parameter = "Unlit", lower = 0, upper = 1, get = d => d.unlit,
                label = new LocalizedText("无光照", "Unlit", "ライト無視"),
                tooltip = new LocalizedText("1 = 完全不受世界灯光影响", "1 = not affected by the world's lights at all", "1 = ワールドのライトの影響をまったく受けません")},
            new ControlInfo {kind = DimmerKind.Saturation, field = "saturation", parameter = "Saturation", lower = 0, upper = 2, get = d => d.saturation,
                label = new LocalizedText("饱和度", "Saturation", "彩度"),
                tooltip = new LocalizedText("1 = 原样", "1 = unchanged", "1 = 元のまま")},
            new ControlInfo {kind = DimmerKind.Temperature, field = "temperature", parameter = "Temperature", lower = -1, upper = 1, get = d => d.temperature,
                label = new LocalizedText("色温", "Color Temperature", "色温度"),
                tooltip = new LocalizedText("负数偏冷，正数偏暖，0 = 原样", "Negative is colder, positive is warmer, 0 = unchanged", "マイナスは寒色、プラスは暖色、0 = 元のまま")},
            new ControlInfo {kind = DimmerKind.Emission, field = "emission", parameter = "Emission", lower = 0, upper = 2, get = d => d.emission,
                label = new LocalizedText("自发光", "Emission", "発光"),
                tooltip = new LocalizedText("自发光倍率，1 = 原样", "Multiplier of the emission, 1 = unchanged", "発光の倍率、1 = 元のまま")},
            new ControlInfo {kind = DimmerKind.LightYaw, field = "lightYaw", parameter = "LightYaw", lower = -180, upper = 180, get = d => d.lightYaw,
                label = new LocalizedText("光照方向", "Light Direction", "ライトの向き"),
                tooltip = new LocalizedText("让照在身上的光绕着你水平旋转（角度），0 = 世界原本的方向。光从正上方或正下方来时，要先调整光照高度", "Turns the light on you around you, in degrees. 0 = the world's direction. Light from straight above or below needs a different Light Height first", "自分に当たるライトを水平に回転します（角度）。0 = ワールド本来の向き。真上や真下からの光では、先にライトの高さを変えてください")},
            new ControlInfo {kind = DimmerKind.LightPitch, field = "lightPitch", parameter = "LightPitch", lower = -180, upper = 180, get = d => d.lightPitch,
                label = new LocalizedText("光照高度", "Light Height", "ライトの高さ"),
                tooltip = new LocalizedText("抬高或压低照在身上的光（角度），0 = 世界原本的高度，最多到正上方或正下方", "Raises or lowers the light on you, in degrees, up to straight above or below. 0 = the world's height", "自分に当たるライトを上下に動かします（角度、真上または真下まで）。0 = ワールド本来の高さ")},
        };

        public static IEnumerable<ControlInfo> Active(ContrejourDimmer dimmer) => Controls.Where(c =>
        {
            var control = c.get(dimmer);
            return control != null && control.enabled && control.max - control.min > 0.0001f;
        });

        /// <summary>Position of the default value on the dial, on a step that survives VRChat's 8 bit float sync.</summary>
        public static float DefaultPosition(ContrejourDimmer.Control control)
        {
            return Mathf.Round(Mathf.Clamp01(Mathf.InverseLerp(control.min, control.max, control.value)) * 127f) / 127f;
        }

        /// <summary>Dial positions that need a clip. Everything in between is blended linearly.</summary>
        public static float[] Positions(ControlInfo info, ContrejourDimmer dimmer)
        {
            var list = new List<float> {0f, DefaultPosition(info.get(dimmer)), 1f};
            if (info.kind == DimmerKind.Temperature) list.AddRange(new[] {0.25f, 0.5f, 0.75f}); // not linear
            return list.Distinct().OrderBy(x => x).ToArray();
        }

        public static float Evaluate(Track track, ContrejourDimmer.Control control, float position)
        {
            return position == DefaultPosition(control)
                ? track.atDefault
                : track.map(Mathf.Lerp(control.min, control.max, position));
        }

        public static int Cost(ContrejourDimmer dimmer)
        {
            int bits = dimmer.masterToggle && dimmer.masterSynced ? 1 : 0;
            return bits + Active(dimmer).Count(c => c.get(dimmer).synced) * 8;
        }

        public static ShaderFamily Family(Material material)
        {
            if (!material || !material.shader) return ShaderFamily.None;
            if (material.HasProperty("_CJStyle")) return ShaderFamily.ContrejourPlus;
            if (material.HasProperty("_LightMin") && material.HasProperty("_LightMax") && material.HasProperty("_BacklightStrength")) return ShaderFamily.Contrejour;
            if (!material.HasProperty("_LightMinLimit") || !material.HasProperty("_LightMaxLimit")) return ShaderFamily.None;
            if (material.shader.name.IndexOf("lilToon", StringComparison.OrdinalIgnoreCase) >= 0 || material.HasProperty("_lilToonVersion")) return ShaderFamily.LilToon;
            return ShaderFamily.None;
        }

        // Same as CJTemperatureTint in Shaders/birp.hlsl
        public static Vector3 TemperatureTint(float t)
        {
            if (t == 0) return Vector3.one;
            var tint = t > 0
                ? Vector3.LerpUnclamped(Vector3.one, new Vector3(1f, 0.78f, 0.52f), t)
                : Vector3.LerpUnclamped(Vector3.one, new Vector3(0.62f, 0.82f, 1f), -t);
            return tint / Vector3.Dot(tint, new Vector3(0.2126f, 0.7152f, 0.0722f));
        }

        /// <param name="slots">materials of the renderer, in slot order</param>
        /// <param name="swapped">materials that animations or Modular Avatar put on this renderer</param>
        /// <param name="animated">true when an existing animation already drives the property on this renderer</param>
        public static RendererPlan Plan(ContrejourDimmer dimmer, IEnumerable<Material> slots, IEnumerable<Material> swapped, Func<string, bool> animated)
        {
            var plan = new RendererPlan();
            var own = slots.Where(m => m).ToList();
            var all = own.Concat(swapped.Where(m => m)).Distinct().ToList();

            bool IsTarget(Material m)
            {
                var family = Family(m);
                return family != ShaderFamily.None && (family != ShaderFamily.LilToon || dimmer.includeLilToon);
            }

            var targets = all.Where(IsTarget).ToList();
            plan.hasTarget = targets.Count > 0;
            if (!plan.hasTarget) return plan;

            foreach (var info in Active(dimmer))
            {
                var control = info.get(dimmer);
                switch (info.kind)
                {
                    case DimmerKind.MinLight:
                        Absolute(info, control, "_LightMin");
                        Absolute(info, control, "_LightMinLimit");
                        break;
                    case DimmerKind.MaxLight:
                        Absolute(info, control, "_LightMax");
                        Absolute(info, control, "_LightMaxLimit");
                        break;
                    case DimmerKind.Monochrome:
                        Absolute(info, control, "_CJMonochrome");
                        Absolute(info, control, "_MonochromeLighting");
                        break;
                    case DimmerKind.Unlit:
                        Absolute(info, control, "_CJUnlit");
                        Absolute(info, control, "_AsUnlit");
                        break;
                    case DimmerKind.Saturation:
                        Relative(info, control, "_CJSaturation", (m, x) => m * x);
                        LilSaturation(info, control);
                        break;
                    case DimmerKind.Temperature:
                        Relative(info, control, "_CJTemperature", (m, x) => Mathf.Clamp(m + x, -1f, 1f));
                        LilTemperature(info, control);
                        break;
                    case DimmerKind.Emission:
                        Relative(info, control, "_CJEmissionScale", (m, x) => m * x);
                        plan.bakeEmission1 = LilEmission(info, control, "_UseEmission", "_EmissionBlend", "_EmissionBlendMode");
                        plan.bakeEmission2 = LilEmission(info, control, "_UseEmission2nd", "_Emission2ndBlend", "_Emission2ndBlendMode");
                        break;
                    case DimmerKind.LightYaw:
                        Turn(info, control, "_CJLightYaw");
                        break;
                    case DimmerKind.LightPitch:
                        Turn(info, control, "_CJLightPitch");
                        break;
                }
            }
            return plan;

            void Turn(ControlInfo info, ContrejourDimmer.Control control, string property)
            {
                Relative(info, control, property, (m, x) => m + x);
                if (targets.Any(m => Family(m) == ShaderFamily.LilToon))
                    plan.problems.Add(T($"{info.label}：lilToon 材质不支持，转换成 Contrejour Plus 后即可调节", $"{info.label}: not available for lilToon materials, works after converting to Contrejour Plus", $"{info.label}：lilToon マテリアルは非対応です。Contrejour Plus に変換すると調整できます"));
            }

            // An animated property always applies to every slot of the renderer
            bool First(ControlInfo info, string property, out float value)
            {
                value = 0;
                var users = targets.Where(m => m.HasProperty(property)).ToList();
                if (users.Count == 0) return false;
                if (animated(property))
                {
                    plan.problems.Add(T($"{info.label}：已有动画在控制 {property}，跳过以免互相覆盖", $"{info.label}: {property} is already animated, skipped so that they do not overwrite each other", $"{info.label}：{property} は既存のアニメーションで制御されているため、競合を避けてスキップしました"));
                    return false;
                }
                value = users[0].GetFloat(property);
                float first = value;
                if (users.Any(m => Mathf.Abs(m.GetFloat(property) - first) > 0.001f))
                    plan.problems.Add(T($"{info.label}：各材质槽的 {property} 不同，统一使用第一个的值 {first:0.###}", $"{info.label}: {property} differs between the material slots, the value of the first one is used for all: {first:0.###}", $"{info.label}：マテリアルスロットごとに {property} が異なるため、最初の値 {first:0.###} に統一します"));
                return true;
            }

            void Absolute(ControlInfo info, ContrejourDimmer.Control control, string property)
            {
                if (!First(info, property, out var value)) return;
                plan.tracks.Add(new Track
                {
                    kind = info.kind, property = property, original = value,
                    atDefault = dimmer.keepMaterialValues ? value : control.value, map = x => x,
                });
            }

            void Relative(ControlInfo info, ContrejourDimmer.Control control, string property, Func<float, float, float> combine)
            {
                if (!First(info, property, out var value)) return;
                Add(info, control, property, value, x => combine(value, x));
            }

            void Add(ControlInfo info, ContrejourDimmer.Control control, string property, float original, Func<float, float> map)
            {
                plan.tracks.Add(new Track {kind = info.kind, property = property, original = original, atDefault = map(control.value), map = map});
            }

            List<Material> Lil(string property) => targets.Where(m => Family(m) == ShaderFamily.LilToon && m.HasProperty(property)).ToList();

            // These properties also exist in other shaders, so every slot that has one must be a lilToon target
            bool Exclusive(string property, List<Material> users) => all.All(m => users.Contains(m) || !m.HasProperty(property));

            void LilSaturation(ControlInfo info, ContrejourDimmer.Control control)
            {
                const string property = "_MainTexHSVG";
                var users = Lil(property);
                if (users.Count == 0) return;
                var hsvg = users[0].GetVector(property);
                if (animated(property)) plan.problems.Add(T($"{info.label}：已有动画在控制 {property}，lilToon 部分跳过", $"{info.label}: {property} is already animated, skipped for lilToon", $"{info.label}：{property} は既存のアニメーションで制御されているため、lilToon ではスキップしました"));
                else if (!Exclusive(property, users) || users.Any(m => m.GetVector(property) != hsvg))
                    plan.problems.Add(T($"{info.label}：各材质槽的 lilToon 颜色设置不同，lilToon 部分跳过（转换成 Contrejour Plus 后即可调节）", $"{info.label}: the lilToon color settings differ between the material slots, skipped for lilToon (works after converting to Contrejour Plus)", $"{info.label}：マテリアルスロットごとに lilToon の色設定が異なるため、lilToon ではスキップしました（Contrejour Plus に変換すると調整できます）"));
                else
                {
                    Add(info, control, property + ".x", hsvg.x, _ => hsvg.x);
                    Add(info, control, property + ".y", hsvg.y, x => hsvg.y * x);
                    Add(info, control, property + ".z", hsvg.z, _ => hsvg.z);
                    Add(info, control, property + ".w", hsvg.w, _ => hsvg.w);
                }
            }

            void LilTemperature(ControlInfo info, ContrejourDimmer.Control control)
            {
                // Decal layers only count where they are switched on
                bool Used(Material m, string property, string use) => m.HasProperty(property) && (use == "" || IsOn(m, use) || animated(use));
                var layers = new[] {("_Color", ""), ("_Color2nd", "_UseMain2ndTex"), ("_Color3rd", "_UseMain3rdTex")}
                    .Select(l => (property: l.Item1, users: all.Where(m => Used(m, l.Item1, l.Item2)).ToList()))
                    .Where(l => l.users.Any(m => Lil(l.property).Contains(m))).ToArray();
                if (layers.Length == 0) return;
                foreach (var (property, users) in layers)
                {
                    if (animated(property)) plan.problems.Add(T($"{info.label}：已有动画在控制 {property}，lilToon 部分跳过", $"{info.label}: {property} is already animated, skipped for lilToon", $"{info.label}：{property} は既存のアニメーションで制御されているため、lilToon ではスキップしました"));
                    else if (users.Any(m => !Lil(property).Contains(m) || m.GetColor(property) != users[0].GetColor(property)))
                        plan.problems.Add(T($"{info.label}：各材质槽的 lilToon 颜色设置不同，lilToon 部分跳过（转换成 Contrejour Plus 后即可调节）", $"{info.label}: the lilToon color settings differ between the material slots, skipped for lilToon (works after converting to Contrejour Plus)", $"{info.label}：マテリアルスロットごとに lilToon の色設定が異なるため、lilToon ではスキップしました（Contrejour Plus に変換すると調整できます）"));
                    else continue;
                    return;
                }
                foreach (var (property, users) in layers)
                {
                    var material = users[0];
                    var color = material.GetColor(property);
                    int index = material.shader.FindPropertyIndex(property);
                    bool hdr = index >= 0 && (material.shader.GetPropertyFlags(index) & ShaderPropertyFlags.HDR) != 0;
                    for (int i = 0; i < 3; i++)
                    {
                        int c = i;
                        Add(info, control, property + "." + "rgb"[c], color[c], x =>
                        {
                            if (x == 0) return color[c];
                            float tint = TemperatureTint(Mathf.Clamp(x, -1f, 1f))[c];
                            return hdr ? color[c] * tint : Mathf.LinearToGammaSpace(Mathf.GammaToLinearSpace(color[c]) * tint);
                        });
                    }
                    Add(info, control, property + ".a", color.a, _ => color.a);
                }
            }

            // Returns true when the blend values have to be moved into the emission colors first
            bool LilEmission(ControlInfo info, ContrejourDimmer.Control control, string use, string property, string mode)
            {
                // An animated switch may turn emission on later
                var users = Lil(property).Where(m => IsOn(m, use) || animated(use)).ToList();
                if (users.Count == 0) return false;
                if (animated(property))
                {
                    plan.problems.Add(T($"{info.label}：已有动画在控制 {property}，lilToon 部分跳过", $"{info.label}: {property} is already animated, skipped for lilToon", $"{info.label}：{property} は既存のアニメーションで制御されているため、lilToon ではスキップしました"));
                    return false;
                }
                if (all.Any(m => !users.Contains(m) && m.HasProperty(property) && m.HasProperty(use) && IsOn(m, use)))
                {
                    plan.problems.Add(T($"{info.label}：同一个 Renderer 上混有其他着色器的自发光，lilToon 部分跳过", $"{info.label}: the renderer also has emission from other shaders, skipped for lilToon", $"{info.label}：同じ Renderer に他のシェーダーの発光が混在しているため、lilToon ではスキップしました"));
                    return false;
                }

                float blend = users[0].GetFloat(property);
                bool bake = users.Any(m => Mathf.Abs(m.GetFloat(property) - blend) > 0.001f);
                if (bake && users.Any(m => !own.Contains(m)))
                {
                    plan.problems.Add(T($"{info.label}：动画切换的材质与原材质的 {property} 不同，lilToon 部分跳过", $"{info.label}: materials swapped in by animations have a different {property}, skipped for lilToon", $"{info.label}：アニメーションで切り替わるマテリアルの {property} が元と異なるため、lilToon ではスキップしました"));
                    return false;
                }
                if (bake) blend = 1;
                // More than 100% only makes sense for additive emission
                bool additive = users.All(m => !m.HasProperty(mode) || Mathf.RoundToInt(m.GetFloat(mode)) == 1);
                float limit = additive ? float.MaxValue : Mathf.Max(1f, blend);
                Add(info, control, property, blend, x => Mathf.Min(blend * x, limit));
                return bake;
            }
        }

        public static bool IsOn(Material material, string property) => material.HasProperty(property) && material.GetFloat(property) > 0.5f;

        public static bool IsEditorOnly(Transform transform, Transform root)
        {
            for (var t = transform; t && t != root; t = t.parent)
                if (t.CompareTag("EditorOnly")) return true;
            return false;
        }

        public static bool IsExcluded(ContrejourDimmer dimmer, Transform transform)
        {
            return dimmer.excludes != null && dimmer.excludes.Any(x => x && transform.IsChildOf(x.transform));
        }

        public static IEnumerable<Renderer> Renderers(ContrejourDimmer dimmer, Transform root)
        {
            return root.GetComponentsInChildren<Renderer>(true).Where(r =>
                (r is SkinnedMeshRenderer || r is MeshRenderer) && !IsEditorOnly(r.transform, root) && !IsExcluded(dimmer, r.transform));
        }

        public static Component FindLlc(Transform root)
        {
            return root.GetComponentsInChildren<MonoBehaviour>(true).FirstOrDefault(c => c && c.GetType().FullName == LlcComponent);
        }
    }
}
