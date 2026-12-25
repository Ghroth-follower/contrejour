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
        public override string DisplayName => "Contrejour 调光菜单";

        // Modular Avatar merges the generated controller, parameters and menu afterwards
        protected override void Configure() => InPhase(BuildPhase.Transforming)
            .BeforePlugin("nadena.dev.modular-avatar")
            .Run(DimmerPass.Instance);

        [InitializeOnLoadMethod]
        private static void Init() => DimmerEditor.SelectMenu = dimmer =>
        {
            if (!dimmer.TryGetComponent<ModularAvatarMenuInstaller>(out var installer))
                installer = Undo.AddComponent<ModularAvatarMenuInstaller>(dimmer.gameObject);
            installer.OpenSelectMenu();
        };
    }

    internal sealed class DimmerPass : Pass<DimmerPass>
    {
        public override string DisplayName => "Generate light menu";

        private static readonly Localizer Messages = new Localizer("zh-Hans", () => new List<(string, Func<string, string>)>
        {
            ("zh-Hans", key => key switch
            {
                "duplicate" => "Avatar 上有多个 Contrejour 调光组件，只使用第一个",
                "duplicate:hint" => "请删掉多余的组件。",
                "llc" => "同时存在 Light Limit Changer 和 Contrejour 调光菜单",
                "llc:description" => "两个工具会争抢同一批材质属性，结果可能互相覆盖。",
                "llc:hint" => "建议删掉 Light Limit Changer；或者关闭调光组件的“同时控制 lilToon 材质”，并在 LLC 里排除使用 Contrejour 的物体。",
                "empty" => "调光菜单没有找到可以控制的材质，未生成",
                "empty:hint" => "需要使用 Contrejour、Contrejour Plus 或 lilToon 的材质。",
                _ => null,
            }),
        });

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
            var controls = DimmerModel.Active(dimmer).Where(i => plans.Any(p => p.plan.tracks.Any(t => t.kind == i.kind))).ToArray();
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
            merge.animator = Controller(context, dimmer, controls, plans);
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            merge.pathMode = MergeAnimatorPathMode.Absolute;
            merge.matchAvatarWriteDefaults = false; // a single blend tree state has to keep write defaults on
            merge.deleteAttachedAnimator = false;

            holder.AddComponent<ModularAvatarParameters>().parameters = Parameters(dimmer, controls).ToList();

            var installer = Installer(dimmer);
            if (!installer) installer = holder.AddComponent<ModularAvatarMenuInstaller>();
            installer.menuToAppend = Menu(context, dimmer, controls);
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
                    notes.AddRange(plan.problems.Select(p => $"{path}：{p}"));
                    result.Add((path, renderer, plan));
                }
            }
            finally
            {
                context.DeactivateExtensionContext<AnimatorServicesContext>();
                context.DeactivateExtensionContext<VirtualControllerContext>();
            }
            if (notes.Count > 0) Debug.Log("[Contrejour] 调光菜单需要留意的地方：\n" + string.Join("\n", notes));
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
            List<(string path, Renderer renderer, RendererPlan plan)> plans)
        {
            T Save<T>(T asset) where T : Object
            {
                context.AssetSaver.SaveAsset(asset);
                return asset;
            }

            AnimationClip Clip(string name, Func<Track, float?> value)
            {
                var clip = new AnimationClip {name = name};
                foreach (var (path, renderer, plan) in plans)
                foreach (var track in plan.tracks)
                {
                    if (!(value(track) is float v)) continue;
                    AnimationUtility.SetEditorCurve(clip,
                        EditorCurveBinding.FloatCurve(path, renderer.GetType(), "material." + track.property),
                        AnimationCurve.Constant(0f, 1f / 60f, v));
                }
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

            var dials = new List<Motion>();
            foreach (var info in controls)
            {
                var control = info.get(dimmer);
                dials.Add(Linear(info.label, DimmerModel.Prefix + info.parameter, DimmerModel.Positions(info, dimmer)
                    .Select(p => (p, (Motion)Clip($"{info.label} {p * 100:0}%", t => t.kind == info.kind ? DimmerModel.Evaluate(t, control, p) : (float?)null)))
                    .ToArray()));
            }

            var active = Direct("调光", dials);
            var root = !dimmer.masterToggle
                ? active
                // Off writes the material's own values, so every property is always animated
                : Direct("总开关", new Motion[] {Linear("总开关", DimmerModel.EnableParameter, new[] {(0f, (Motion)Clip("关闭", t => t.original)), (1f, (Motion)active)})});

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
                yield return Config(DimmerModel.Prefix + info.parameter, ParameterSyncType.Float, DimmerModel.DefaultPosition(control), control.saved, control.synced);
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

            var items = new List<VRCExpressionsMenu.Control>();
            if (dimmer.masterToggle)
                items.Add(new VRCExpressionsMenu.Control {name = "启用调光", type = VRCExpressionsMenu.Control.ControlType.Toggle, parameter = Parameter(DimmerModel.EnableParameter), value = 1f});
            items.AddRange(controls.Select(i => new VRCExpressionsMenu.Control
            {
                name = i.label,
                type = VRCExpressionsMenu.Control.ControlType.RadialPuppet,
                parameter = Parameter(""),
                subParameters = new[] {Parameter(DimmerModel.Prefix + i.parameter)},
            }));

            var title = string.IsNullOrWhiteSpace(dimmer.menuName) ? "调光" : dimmer.menuName;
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
                yield return new ProvidedParameter(DimmerModel.Prefix + info.parameter, ParameterNamespace.Animator, _dimmer, DimmerPlugin.Instance, AnimatorControllerParameterType.Float)
                {
                    WantSynced = info.get(_dimmer).synced, DefaultValue = DimmerModel.DefaultPosition(info.get(_dimmer)),
                };
        }
    }
}
