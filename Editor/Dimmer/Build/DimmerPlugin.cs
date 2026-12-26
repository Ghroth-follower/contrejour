using System;
using System.Collections.Generic;
using System.Linq;
using Ghroth.Contrejour.Dimmer;
using nadena.dev.modular_avatar.core;
using nadena.dev.modular_avatar.core.menu;
using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;
using nadena.dev.ndmf.localization;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using Object = UnityEngine.Object;

[assembly: ExportsPlugin(typeof(DimmerPlugin))]

namespace Ghroth.Contrejour.Dimmer
{
    internal sealed class DimmerPlugin : Plugin<DimmerPlugin>
    {
        public override string QualifiedName => "com.ghroth.contrejour.dimmer";
        public override string DisplayName => "Contrejour Light Menu";

        // Modular Avatar merges the generated controller, parameters and menu afterwards
        protected override void Configure()
        {
            InPhase(BuildPhase.Transforming).BeforePlugin("nadena.dev.modular-avatar").Run(DimmerPass.Instance);
            InPhase(BuildPhase.Transforming).AfterPlugin("nadena.dev.modular-avatar")
                .WithRequiredExtension(typeof(AnimatorServicesContext), sequence => sequence.Run(PlayerFramePass.Instance));
        }

        [InitializeOnLoadMethod]
        private static void Init() => DimmerEditor.SelectMenu = dimmer =>
        {
            if (!dimmer.TryGetComponent<ModularAvatarMenuInstaller>(out var installer))
                installer = Undo.AddComponent<ModularAvatarMenuInstaller>(dimmer.gameObject);
            installer.OpenSelectMenu();
        };
    }

    /// <summary>Renderers whose light can be turned relative to the player</summary>
    internal sealed class PlayerFrameTargets
    {
        public readonly List<Renderer> renderers = new List<Renderer>();
    }

    /// <summary>Modular Avatar gives outfits the bones of the avatar, which can have other axes. This updates the directions afterwards.</summary>
    internal sealed class PlayerFramePass : Pass<PlayerFramePass>
    {
        public override string DisplayName => "Update light directions";

        protected override void Execute(nadena.dev.ndmf.BuildContext context)
        {
            var services = context.Extension<AnimatorServicesContext>();
            foreach (var renderer in context.GetState<PlayerFrameTargets>().renderers)
            {
                if (!renderer) continue;
                var path = services.ObjectPathRemapper.GetVirtualPathForObject(renderer.gameObject);
                if (path == null) continue;
                var frame = DimmerModel.PlayerFrame(renderer, context.AvatarRootTransform)
                    .Select(f => (binding: EditorCurveBinding.FloatCurve(path, renderer.GetType(), "material." + f.property), f.value)).ToArray();
                foreach (var clip in services.AnimationIndex.GetClipsForObjectPath(path).ToArray())
                foreach (var (binding, value) in frame)
                    if (clip.GetFloatCurve(binding) != null) clip.SetFloatCurve(binding, AnimationCurve.Constant(0f, 1f / 60f, value));
            }
        }
    }

    internal sealed class DimmerPass : Pass<DimmerPass>
    {
        public override string DisplayName => "Generate light menu";

        // Follows the language of the NDMF window that shows them
        private static readonly Localizer Messages = new Localizer("en-US", () => new List<(string, Func<string, string>)>
        {
            ("en-US", key => Message(key)?.In(Language.English)),
            ("zh-Hans", key => Message(key)?.In(Language.Chinese)),
            ("ja-JP", key => Message(key)?.In(Language.Japanese)),
        });

        private static LocalizedText Message(string key) => key switch
        {
            "duplicate" => new LocalizedText("Avatar 上有多个 Contrejour 调光组件，只使用第一个", "The avatar has several Contrejour light menus, only the first one is used", "アバターに Contrejour の明るさメニューが複数あるため、最初の 1 つだけを使います"),
            "duplicate:hint" => new LocalizedText("请删掉多余的组件。", "Remove the other components.", "余分なコンポーネントを削除してください。"),
            "llc" => new LocalizedText("同时存在 Light Limit Changer 和 Contrejour 调光菜单", "The avatar has both Light Limit Changer and the Contrejour light menu", "Light Limit Changer と Contrejour 明るさメニューが両方あります"),
            "llc:description" => new LocalizedText("两个工具会争抢同一批材质属性，结果可能互相覆盖。", "Both tools animate the same material properties and may overwrite each other.", "両者は同じマテリアルプロパティを制御するため、互いに上書きする可能性があります。"),
            "llc:hint" => new LocalizedText("建议删掉 Light Limit Changer；或者关闭调光组件的“同时控制 lilToon 材质”，并在 LLC 里排除使用 Contrejour 的物体。",
                "It is best to remove Light Limit Changer. Otherwise turn off \"Control lilToon Materials Too\" in the light menu and exclude the objects with Contrejour in LLC.",
                "Light Limit Changer の削除をおすすめします。併用する場合は、明るさメニューの「lilToon マテリアルも制御する」をオフにし、LLC 側で Contrejour を使うオブジェクトを除外してください。"),
            "empty" => new LocalizedText("调光菜单没有找到可以控制的材质，未生成", "The light menu was not created because there is no material it can control", "制御できるマテリアルが見つからないため、明るさメニューを生成しませんでした"),
            "empty:hint" => new LocalizedText("需要使用 Contrejour、Contrejour Plus 或 lilToon 的材质。", "Materials with Contrejour, Contrejour Plus or lilToon are needed.", "Contrejour、Contrejour Plus、lilToon のいずれかのマテリアルが必要です。"),
            _ => null,
        };

        protected override void Execute(nadena.dev.ndmf.BuildContext context)
        {
            var root = context.AvatarRootTransform;
            var components = root.GetComponentsInChildren<ContrejourDimmer>(true);
            if (components.Length == 0) return;

            var dimmer = components.FirstOrDefault(c => !DimmerModel.IsEditorOnly(c.transform, root));
            if (dimmer)
            {
                if (components.Count(c => !DimmerModel.IsEditorOnly(c.transform, root)) > 1)
                    ErrorReport.ReportError(Messages, ErrorSeverity.NonFatal, "duplicate", dimmer);
                var llc = DimmerModel.FindLlc(root);
                if (llc) ErrorReport.ReportError(Messages, ErrorSeverity.NonFatal, "llc", llc);
                Build(context, dimmer);
            }
            foreach (var component in components) Object.DestroyImmediate(component);
        }

        private static void Build(nadena.dev.ndmf.BuildContext context, ContrejourDimmer dimmer)
        {
            var plans = Collect(context, dimmer);
            var controls = DimmerModel.Active(dimmer).Where(i => plans.Any(p => p.plan.tracks.Any(t =>
                i.group == MenuGroup.Angle ? t.kind == DimmerKind.LightFollow : t.kind == i.kind) || i.kind == DimmerKind.BacklightDepth && p.plan.usesDepth)).ToArray();
            if (controls.Length == 0)
            {
                ErrorReport.ReportError(Messages, ErrorSeverity.NonFatal, "empty", dimmer);
                var unused = Installer(dimmer);
                if (unused) Object.DestroyImmediate(unused);
                return;
            }

            BakeEmission(context, plans);

            // The object is created here instead of using the component's own one: it may already hold MA components
            var holder = new GameObject("Contrejour Dimmer");
            holder.transform.SetParent(context.AvatarRootTransform, false);

            var merge = holder.AddComponent<ModularAvatarMergeAnimator>();
            var light = controls.Any(i => i.kind == DimmerKind.BacklightDepth) ? DepthLight(dimmer, holder.transform) : null;
            merge.animator = Controller(context, dimmer, controls, plans, light);
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            merge.pathMode = MergeAnimatorPathMode.Absolute;
            merge.matchAvatarWriteDefaults = false; // a single blend tree state has to keep write defaults on
            merge.deleteAttachedAnimator = false;

            holder.AddComponent<ModularAvatarParameters>().parameters = Parameters(dimmer, controls).ToList();

            var installer = Installer(dimmer);
            if (!installer) installer = holder.AddComponent<ModularAvatarMenuInstaller>();
            installer.menuToAppend = Menu(context, dimmer, controls);
        }

        /// <summary>
        /// In forward rendering Unity only creates the camera's depth texture when a directional light casts shadows.
        /// This one hardly shines and its shadows have no strength, so nothing but the depth texture changes.
        /// </summary>
        private static GameObject DepthLight(ContrejourDimmer dimmer, Transform parent)
        {
            var target = new GameObject("Contrejour Depth Light");
            target.transform.SetParent(parent, false);
            target.transform.localRotation = Quaternion.Euler(50f, 180f, 0f); // from above in front of the avatar

            var light = target.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Color.white;
            light.intensity = 0.005f; // Unity leaves out lights that are completely dark
            light.shadows = LightShadows.Hard;
            light.shadowStrength = 0f;
            light.shadowResolution = UnityEngine.Rendering.LightShadowResolution.Low;
            light.renderMode = LightRenderMode.ForcePixel; // vertex lights have no shadows
            light.bounceIntensity = 0f;
            // Player, PlayerLocal and MirrorReflection, the layers VRChat puts avatars on. In the editor they are still on their own one.
            int mask = 1 << 9 | 1 << 10 | 1 << 18;
            if (EditorApplication.isPlayingOrWillChangePlaymode) mask |= 1 << dimmer.gameObject.layer | 1;
            light.cullingMask = mask;

            target.SetActive(dimmer.backlightDepth.value > 0.5f && (!dimmer.masterToggle || dimmer.masterDefault));
            return target;
        }

        /// <summary>The installer added by the "choose menu" button. One that already installs something else is left alone.</summary>
        internal static ModularAvatarMenuInstaller Installer(ContrejourDimmer dimmer)
        {
            return dimmer.TryGetComponent<ModularAvatarMenuInstaller>(out var installer) && !installer.menuToAppend
                && !dimmer.TryGetComponent<MenuSource>(out _) ? installer : null;
        }

        // ---------------------------------------------------------------- targets
        private static List<(string path, Renderer renderer, RendererPlan plan)> Collect(nadena.dev.ndmf.BuildContext context, ContrejourDimmer dimmer)
        {
            var root = context.AvatarRootTransform;
            var renderers = DimmerModel.Renderers(dimmer, root).ToList();
            var swapped = new Dictionary<Renderer, List<Material>>();
            void Swap(Renderer renderer, Material material)
            {
                if (!renderer || !material) return;
                if (!swapped.TryGetValue(renderer, out var list)) swapped[renderer] = list = new List<Material>();
                list.Add(material);
            }

            foreach (var setter in root.GetComponentsInChildren<ModularAvatarMaterialSetter>(true))
            foreach (var entry in setter.Objects)
            {
                var target = entry?.Object?.Get(setter);
                if (target) Swap(target.GetComponent<Renderer>(), entry.Material);
            }
            foreach (var swap in root.GetComponentsInChildren<ModularAvatarMaterialSwap>(true))
            {
                var target = swap.Root?.Get(swap);
                var scope = target ? target.transform : root;
                foreach (var renderer in renderers.Where(r => r.transform.IsChildOf(scope)))
                foreach (var pair in swap.Swaps)
                    if (pair.From && renderer.sharedMaterials.Contains(pair.From)) Swap(renderer, pair.To);
            }

            var result = new List<(string, Renderer, RendererPlan)>();
            var notes = new List<string>(); // console only, an NDMF report would open its window on every build
            var used = new HashSet<string>();

            // Sees every controller of the avatar, including the ones Modular Avatar has not merged yet.
            // Has to be closed again before the new controller is added, it would be missed otherwise.
            var index = context.ActivateExtensionContextRecursive<AnimatorServicesContext>().AnimationIndex;
            try
            {
                foreach (var (binding, value) in index.GetPPtrReferencedObjectsWithBinding)
                {
                    if (!(value is Material material) || !typeof(Renderer).IsAssignableFrom(binding.type)) continue;
                    var target = binding.path == "" ? root : root.Find(binding.path);
                    if (target) Swap(target.GetComponent<Renderer>(), material);
                }

                foreach (var renderer in renderers)
                {
                    var path = nadena.dev.ndmf.runtime.RuntimeUtil.AvatarRootPath(renderer.gameObject);
                    if (path == null || !used.Add(path)) continue; // an animation only reaches the first object with this path

                    HashSet<string> animated = null;
                    bool Animated(string property)
                    {
                        animated ??= new HashSet<string>(index.GetClipsForObjectPath(path)
                            .SelectMany(c => c.GetFloatCurveBindings())
                            .Where(b => b.path == path && b.propertyName.StartsWith("material."))
                            .Select(b => b.propertyName.Split('.')[1]));
                        return animated.Contains(property);
                    }

                    swapped.TryGetValue(renderer, out var extra);
                    var plan = DimmerModel.Plan(dimmer, renderer.sharedMaterials, extra ?? new List<Material>(), Animated);
                    if (!plan.hasTarget) continue;
                    int count = plan.tracks.Count;
                    DimmerModel.AddPlayerFrame(plan, renderer, root);
                    if (plan.tracks.Count > count) context.GetState<PlayerFrameTargets>().renderers.Add(renderer);
                    notes.AddRange(plan.problems.Select(p => $"{path}: {p}"));
                    result.Add((path, renderer, plan));
                }
            }
            finally
            {
                context.DeactivateExtensionContext<AnimatorServicesContext>();
                context.DeactivateExtensionContext<VirtualControllerContext>();
            }
            if (notes.Count > 0) Debug.Log(ContrejourText.T("[Contrejour] 调光菜单需要留意的地方：", "[Contrejour] Notes about the light menu:", "[Contrejour] 明るさメニューの注意点：") + "\n" + string.Join("\n", notes));
            return result;
        }

        /// <summary>
        /// lilToon multiplies _EmissionBlend with the alpha of the emission color. Slots with different blend values are
        /// moved into that alpha on temporary copies, after which one animated value fits all of them.
        /// </summary>
        private static void BakeEmission(nadena.dev.ndmf.BuildContext context, List<(string path, Renderer renderer, RendererPlan plan)> plans)
        {
            var copies = new Dictionary<(Material, bool, bool), Material>();
            foreach (var (_, renderer, plan) in plans)
            {
                if (!plan.bakeEmission1 && !plan.bakeEmission2) continue;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (DimmerModel.Family(source) != ShaderFamily.LilToon) continue;
                    var key = (source, plan.bakeEmission1, plan.bakeEmission2);
                    if (!copies.TryGetValue(key, out var copy))
                    {
                        copies[key] = copy = new Material(source) {name = source.name};
                        if (plan.bakeEmission1) Move(copy, "_EmissionBlend", "_EmissionColor");
                        if (plan.bakeEmission2) Move(copy, "_Emission2ndBlend", "_Emission2ndColor");
                        ObjectRegistry.RegisterReplacedObject(source, copy);
                        context.AssetSaver.SaveAsset(copy);
                    }
                    materials[i] = copy;
                }
                renderer.sharedMaterials = materials;
            }

            void Move(Material material, string blend, string color)
            {
                if (!material.HasProperty(blend) || !material.HasProperty(color)) return;
                var c = material.GetColor(color);
                c.a *= material.GetFloat(blend);
                material.SetColor(color, c);
                material.SetFloat(blend, 1f);
            }
        }

        // ---------------------------------------------------------------- animator
        private static AnimatorController Controller(nadena.dev.ndmf.BuildContext context, ContrejourDimmer dimmer, ControlInfo[] controls,
            List<(string path, Renderer renderer, RendererPlan plan)> plans, GameObject depthLight)
        {
            T Save<T>(T asset) where T : Object
            {
                context.AssetSaver.SaveAsset(asset);
                return asset;
            }

            var curves = plans.SelectMany(p => p.plan.tracks.Select(t => (binding: EditorCurveBinding.FloatCurve(p.path, p.renderer.GetType(), "material." + t.property), track: t))).ToList();
            if (depthLight)
                curves.Add((EditorCurveBinding.FloatCurve(nadena.dev.ndmf.runtime.RuntimeUtil.AvatarRootPath(depthLight), typeof(GameObject), "m_IsActive"),
                    new Track {kind = DimmerKind.BacklightDepth, original = 0f, atDefault = dimmer.backlightDepth.value, map = x => x}));

            AnimationClip Clip(string name, Func<Track, float?> value)
            {
                var clip = new AnimationClip {name = name};
                foreach (var (binding, track) in curves)
                    if (value(track) is float v) AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0f, 1f / 60f, v));
                return Save(clip);
            }

            BlendTree Direct(string name, IEnumerable<Motion> motions) => Save(new BlendTree
            {
                name = name,
                blendType = BlendTreeType.Direct,
                blendParameter = DimmerModel.OneParameter,
                useAutomaticThresholds = false,
                children = motions.Select(m => new ChildMotion {motion = m, directBlendParameter = DimmerModel.OneParameter, timeScale = 1f}).ToArray(),
            });

            BlendTree Linear(string name, string parameter, IEnumerable<(float position, Motion motion)> motions) => Save(new BlendTree
            {
                name = name,
                blendType = BlendTreeType.Simple1D,
                blendParameter = parameter,
                useAutomaticThresholds = false,
                children = motions.Select(m => new ChildMotion {motion = m.motion, threshold = m.position, timeScale = 1f, directBlendParameter = DimmerModel.OneParameter}).ToArray(),
            });

            ControlInfo Find(DimmerKind kind) => controls.FirstOrDefault(i => i.kind == kind);

            Motion Dial(ControlInfo info)
            {
                var control = info.get(dimmer);
                return Linear(info.parameter, DimmerModel.Prefix + info.parameter, DimmerModel.Positions(info, dimmer)
                    .Select(p => (p, (Motion)Clip($"{info.parameter} {p * 100:0}%", t => t.kind == info.kind ? DimmerModel.Evaluate(t, control, p) : (float?)null)))
                    .ToArray());
            }

            Motion Switch(ControlInfo info, Motion off, Motion on) => Linear(info.parameter, DimmerModel.Prefix + info.parameter, new[] {(0f, off), (1f, on)});

            // Direct trees add up, so every property may only be animated by one of them
            var dials = controls.Where(i => i.group == MenuGroup.Main || i.kind == DimmerKind.BacklightAlways || i.kind == DimmerKind.BacklightDepth).Select(Dial).ToList();

            var angle = Find(DimmerKind.LightSwitch);
            if (angle != null)
            {
                var angleKinds = new[] {DimmerKind.LightYaw, DimmerKind.LightPitch, DimmerKind.LightFollow};
                var on = angleKinds.Select(Find).Where(i => i != null).Select(Dial).ToList();
                if (Find(DimmerKind.LightFollow) == null) on.Add(Clip("LightFollow fixed", t => t.kind == DimmerKind.LightFollow ? t.atDefault : (float?)null));
                dials.Add(Switch(angle, Clip("Light angle off", t => angleKinds.Contains(t.kind) ? t.original : (float?)null), Direct("Light angle", on)));
            }

            ControlInfo backlight = Find(DimmerKind.Backlight), strength = Find(DimmerKind.BacklightStrength);
            if (backlight != null && strength != null)
                dials.Add(Switch(backlight, Clip("Backlight off", t => t.kind == DimmerKind.Backlight ? 0f : (float?)null), Dial(strength)));
            else if (backlight != null || strength != null) dials.Add(Dial(backlight ?? strength));

            var active = Direct("Dimmer", dials);
            var root = !dimmer.masterToggle
                ? active
                // Off writes the material's own values, so every property is always animated
                : Direct("Main Switch", new Motion[] {Linear("Main Switch", DimmerModel.EnableParameter, new[] {(0f, (Motion)Clip("Off", t => t.original)), (1f, (Motion)active)})});

            var state = Save(new AnimatorState {name = "Dimmer", motion = root, writeDefaultValues = true});
            var machine = Save(new AnimatorStateMachine {name = "Contrejour Dimmer"});
            machine.states = new[] {new ChildAnimatorState {state = state, position = new Vector3(300, 0)}};
            machine.defaultState = state;

            var parameters = new List<AnimatorControllerParameter> {Float(DimmerModel.OneParameter, 1f)};
            if (dimmer.masterToggle) parameters.Add(Float(DimmerModel.EnableParameter, dimmer.masterDefault ? 1f : 0f));
            parameters.AddRange(controls.Select(i => Float(DimmerModel.Prefix + i.parameter, DimmerModel.DefaultPosition(i.get(dimmer)))));

            var controller = Save(new AnimatorController {name = "Contrejour Dimmer"});
            controller.parameters = parameters.ToArray();
            controller.layers = new[] {new AnimatorControllerLayer {name = "Contrejour Dimmer", defaultWeight = 1f, stateMachine = machine}};
            return controller;

            AnimatorControllerParameter Float(string name, float value) => new AnimatorControllerParameter
            {
                name = name, type = AnimatorControllerParameterType.Float, defaultFloat = value,
            };
        }

        // ---------------------------------------------------------------- parameters and menu
        private static IEnumerable<ParameterConfig> Parameters(ContrejourDimmer dimmer, ControlInfo[] controls)
        {
            if (dimmer.masterToggle)
                yield return Config(DimmerModel.EnableParameter, ParameterSyncType.Bool, dimmer.masterDefault ? 1f : 0f, dimmer.masterSaved, dimmer.masterSynced);
            foreach (var info in controls)
            {
                var control = info.get(dimmer);
                yield return Config(DimmerModel.Prefix + info.parameter, info.toggle ? ParameterSyncType.Bool : ParameterSyncType.Float, DimmerModel.DefaultPosition(control), control.saved, control.synced);
            }

            ParameterConfig Config(string name, ParameterSyncType type, float value, bool saved, bool synced) => new ParameterConfig
            {
                nameOrPrefix = name, remapTo = "", syncType = type, defaultValue = value, hasExplicitDefaultValue = true, saved = saved, localOnly = !synced,
            };
        }

        private static VRCExpressionsMenu Menu(nadena.dev.ndmf.BuildContext context, ContrejourDimmer dimmer, ControlInfo[] controls)
        {
            VRCExpressionsMenu Create(string name, List<VRCExpressionsMenu.Control> items)
            {
                var menu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
                menu.name = name;
                menu.controls = items;
                context.AssetSaver.SaveAsset(menu);
                return menu;
            }

            VRCExpressionsMenu.Control.Parameter Parameter(string name) => new VRCExpressionsMenu.Control.Parameter {name = name};

            var language = dimmer.menuLanguage switch
            {
                ContrejourDimmer.MenuLanguage.English => Language.English,
                ContrejourDimmer.MenuLanguage.Chinese => Language.Chinese,
                ContrejourDimmer.MenuLanguage.Japanese => Language.Japanese,
                _ => ContrejourText.Current,
            };
            var items = new List<VRCExpressionsMenu.Control>();
            if (dimmer.masterToggle)
                items.Add(new VRCExpressionsMenu.Control {name = ContrejourText.Pick(language, "启用调光", "Enable", "有効にする"), type = VRCExpressionsMenu.Control.ControlType.Toggle, parameter = Parameter(DimmerModel.EnableParameter), value = 1f});
            // Submenus first, so that they stay on the first page when Modular Avatar has to split the menu
            AddGroup(MenuGroup.Angle, ContrejourText.Pick(language, "光照角度", "Light Angle", "ライトの角度"));
            AddGroup(MenuGroup.Backlight, ContrejourText.Pick(language, "背光", "Backlight", "逆光"));
            items.AddRange(controls.Where(i => i.group == MenuGroup.Main).Select(Item));

            void AddGroup(MenuGroup group, string name)
            {
                var children = controls.Where(i => i.group == group).Select(Item).ToList();
                if (children.Count == 0) return;
                items.Add(new VRCExpressionsMenu.Control
                {
                    name = name, type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                    parameter = Parameter(""), subMenu = Create("Contrejour " + group, children),
                });
            }

            // Without "(Experimental)" and the like, there is little room in the game
            string Name(ControlInfo i) => i.label.In(language).Split('（', '(')[0].Trim();

            VRCExpressionsMenu.Control Item(ControlInfo i) => i.toggle
                ? new VRCExpressionsMenu.Control
                {
                    name = Name(i),
                    type = VRCExpressionsMenu.Control.ControlType.Toggle,
                    parameter = Parameter(DimmerModel.Prefix + i.parameter),
                    value = 1f,
                }
                : new VRCExpressionsMenu.Control
                {
                    name = Name(i),
                    type = VRCExpressionsMenu.Control.ControlType.RadialPuppet,
                    parameter = Parameter(""),
                    subParameters = new[] {Parameter(DimmerModel.Prefix + i.parameter)},
                };

            // "调光" is what 0.2.0 saved when the name was left alone
            var title = string.IsNullOrWhiteSpace(dimmer.menuName) || dimmer.menuName == "调光"
                ? ContrejourText.Pick(language, "调光", "Light", "明るさ") : dimmer.menuName;
            return Create("Contrejour Dimmer Root", new List<VRCExpressionsMenu.Control>
            {
                new VRCExpressionsMenu.Control
                {
                    name = title, icon = dimmer.menuIcon, type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                    parameter = Parameter(""), subMenu = Create("Contrejour Dimmer", items),
                },
            });
        }
    }

    /// <summary>Makes the parameters visible to tools that count synced bits before the build.</summary>
    [ParameterProviderFor(typeof(ContrejourDimmer))]
    internal sealed class DimmerParameters : IParameterProvider
    {
        private readonly ContrejourDimmer _dimmer;

        public DimmerParameters(ContrejourDimmer dimmer) => _dimmer = dimmer;

        public IEnumerable<ProvidedParameter> GetSuppliedParameters(nadena.dev.ndmf.BuildContext context = null)
        {
            if (!_dimmer) yield break;
            if (_dimmer.masterToggle)
                yield return new ProvidedParameter(DimmerModel.EnableParameter, ParameterNamespace.Animator, _dimmer, DimmerPlugin.Instance, AnimatorControllerParameterType.Bool)
                {
                    WantSynced = _dimmer.masterSynced, DefaultValue = _dimmer.masterDefault ? 1f : 0f,
                };
            foreach (var info in DimmerModel.Active(_dimmer))
                yield return new ProvidedParameter(DimmerModel.Prefix + info.parameter, ParameterNamespace.Animator, _dimmer, DimmerPlugin.Instance,
                    info.toggle ? AnimatorControllerParameterType.Bool : AnimatorControllerParameterType.Float)
                {
                    WantSynced = info.get(_dimmer).synced, DefaultValue = DimmerModel.DefaultPosition(info.get(_dimmer)),
                };
        }
    }
}
