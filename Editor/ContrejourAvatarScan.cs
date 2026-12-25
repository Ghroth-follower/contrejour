using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ghroth.Contrejour
{
    /// <summary>
    /// Finds every material and animation an object uses, wherever it is referenced: renderers, animators, avatar layers,
    /// Modular Avatar / VRCFury components... Works on serialized references, so none of those packages is required.
    /// </summary>
    internal class ContrejourAvatarScan
    {
        /// <summary>One asset file with animation data, or a single clip that lives inside something like an FBX</summary>
        public class Node
        {
            public Object main;
            public string path;
            /// <summary>The whole file can be copied, which keeps the relations of its sub assets</summary>
            public bool file;
            public List<Object> objects;
            public readonly HashSet<Material> materials = new();
            public readonly HashSet<Node> children = new();
        }

        public readonly GameObject root;
        public readonly List<Component> components;
        public readonly HashSet<Material> materials = new();
        public readonly Dictionary<Object, Node> nodes = new();
        public readonly HashSet<AnimationClip> clips = new();
        /// <summary>Referenced assets this tool does not look into, with the component that uses them</summary>
        public readonly Dictionary<Object, Component> others = new();
        public int missingScripts;

        private readonly Dictionary<string, Node> files = new();
        private Dictionary<Material, HashSet<string>> animated;

        public ContrejourAvatarScan(GameObject root)
        {
            this.root = root;
            var all = root.GetComponentsInChildren<Component>(true);
            missingScripts = all.Count(c => !c);
            components = all.Where(c => c && !(c is Transform)).ToList();
            foreach (var component in components)
                foreach (var reference in References(component))
                {
                    if (reference is Material material) materials.Add(material);
                    else if (IsAnimation(reference)) Visit(reference);
                    else if (EditorUtility.IsPersistent(reference) && (reference is GameObject || reference is ScriptableObject)) others[reference] = component;
                }
        }

        public static bool IsAnimation(Object o) => o is Motion || o is RuntimeAnimatorController;

        // ---------------------------------------------------------------- serialized references
        private const int Limit = 500000;

        /// <summary>Calls visit for every object reference stored in the object</summary>
        public static void Walk(SerializedObject so, Action<SerializedProperty> visit)
        {
            var property = so.GetIterator();
            bool enter = true;
            for (int i = 0; i < Limit && property.Next(enter); i++)
            {
                enter = false;
                switch (property.propertyType)
                {
                    case SerializedPropertyType.ObjectReference:
                        if (property.objectReferenceValue) visit(property);
                        break;
                    case SerializedPropertyType.ManagedReference:
                        enter = property.depth < 16; // may be cyclic
                        break;
                    case SerializedPropertyType.Generic:
                        // Skips long arrays of plain numbers
                        enter = !property.isArray || property.arraySize > 0 && MayContainReferences(property.GetArrayElementAtIndex(0));
                        break;
                }
            }
        }

        private static bool MayContainReferences(SerializedProperty first) =>
            first == null || first.propertyType is SerializedPropertyType.Generic or SerializedPropertyType.ObjectReference or SerializedPropertyType.ManagedReference;

        public static List<Object> References(Object o)
        {
            var result = new List<Object>();
            if (o is AnimationClip clip)
            {
                foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                    foreach (var key in AnimationUtility.GetObjectReferenceCurve(clip, binding))
                        if (key.value) result.Add(key.value);
                return result;
            }
            using var so = new SerializedObject(o);
            Walk(so, p => result.Add(p.objectReferenceValue));
            return result;
        }

        // ---------------------------------------------------------------- animation assets
        private static readonly string[] Copyable = {".controller", ".overridecontroller", ".anim", ".asset", ".blendtree"};

        private Node Visit(Object asset)
        {
            if (nodes.TryGetValue(asset, out var node)) return node;
            var path = AssetDatabase.GetAssetPath(asset);
            bool file = !string.IsNullOrEmpty(path) && Copyable.Contains(Path.GetExtension(path).ToLowerInvariant());
            if (file && files.TryGetValue(path, out node)) return nodes[asset] = node;

            node = new Node {main = asset, path = path, file = file, objects = new List<Object> {asset}};
            if (file)
            {
                files[path] = node;
                node.main = AssetDatabase.LoadMainAssetAtPath(path);
                node.objects = AssetDatabase.LoadAllAssetsAtPath(path).Where(o => o && !(o is Texture) && !(o is Mesh)).ToList();
            }

            nodes[asset] = node;
            foreach (var o in node.objects) nodes[o] = node;
            foreach (var o in node.objects)
            {
                if (o is AnimationClip clip) clips.Add(clip);
                foreach (var reference in References(o))
                {
                    if (reference is Material material) { node.materials.Add(material); materials.Add(material); }
                    else if (IsAnimation(reference))
                    {
                        var child = Visit(reference);
                        if (child != node) node.children.Add(child);
                    }
                }
            }
            return node;
        }

        /// <summary>Animation files that contain one of the materials, directly or through other files</summary>
        public List<Node> NodesUsing(Func<Material, bool> filter)
        {
            var all = nodes.Values.Distinct().ToList();
            var result = new HashSet<Node>(all.Where(n => n.materials.Any(filter)));
            for (int before = -1; before != result.Count;)
            {
                before = result.Count;
                result.UnionWith(all.Where(n => n.children.Any(result.Contains)));
            }
            return result.ToList();
        }

        // ---------------------------------------------------------------- animated properties
        /// <summary>
        /// Feature properties that animations change while this material is visible. Paths are compared by their end because merged
        /// controllers can be relative to any object. When in doubt a feature is kept, that only costs a little performance.
        /// </summary>
        public IEnumerable<string> AnimatedOn(Material material)
        {
            animated ??= FindAnimated();
            return animated.TryGetValue(material, out var names) ? names : Enumerable.Empty<string>();
        }

        private Dictionary<Material, HashSet<string>> FindAnimated()
        {
            var renderers = components.OfType<Renderer>().Select(r => (path: AnimationUtility.CalculateTransformPath(r.transform, root.transform), renderer: r)).ToList();
            List<int> Matches(string path) => Enumerable.Range(0, renderers.Count)
                .Where(i => path == "" || renderers[i].path == path || renderers[i].path.EndsWith("/" + path, StringComparison.Ordinal)).ToList();

            var slots = renderers.Select(r => new HashSet<Material>(r.renderer.sharedMaterials.Where(m => m))).ToList();
            var curves = new HashSet<(string path, string name)>();
            foreach (var clip in clips)
            {
                foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    var swaps = AnimationUtility.GetObjectReferenceCurve(clip, binding).Select(k => k.value).OfType<Material>().Where(m => m).ToList();
                    if (swaps.Count > 0)
                        foreach (var i in Matches(binding.path)) slots[i].UnionWith(swaps);
                }
                foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                {
                    var name = ContrejourPlusRules.PropertyOfCurve(binding.propertyName);
                    if (name != null && ContrejourPlusRules.FeatureProperties.Contains(name)) curves.Add((binding.path, name));
                }
            }

            var result = materials.ToDictionary(m => m, _ => new HashSet<string>());
            // Materials that only a component or an unmatched path knows about get everything
            var loose = materials.Where(m => !slots.Any(s => s.Contains(m))).ToList();
            foreach (var (path, name) in curves)
            {
                var matches = Matches(path);
                IEnumerable<Material> targets = matches.Count == 0 ? materials : matches.SelectMany(i => slots[i]).Concat(loose);
                foreach (var material in targets)
                    if (result.TryGetValue(material, out var names)) names.Add(name);
            }
            return result;
        }
    }
}
