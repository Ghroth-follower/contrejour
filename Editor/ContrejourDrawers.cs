using System;
using System.Collections.Generic;
using System.Linq;
using jp.lilxyzw.shadercore;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

#if UNITY_6000_1_OR_NEWER
using MaterialProperty = UnityEditor.MaterialProperty;
#else
using MaterialProperty = jp.lilxyzw.shadercore.MaterialProperty;
#endif

namespace Ghroth.Contrejour
{
    /// <summary>
    /// Drawers for the "Contrejour Plus" shaders. lilToon packs several settings into one vector and stores angles in radians.
    /// These show the same rows and units as lilToon's inspector, the stored values are lilToon's.
    /// Row names are translated by the lang folder next to the shader (Tools~/labels.py, DRAWER_LABELS).
    /// </summary>
    [InitializeOnLoad]
    internal static class ContrejourDrawers
    {
        static ContrejourDrawers()
        {
            // One value in another unit
            AddSlider("CJInverse", 0, 1, v => 1 - v, v => 1 - v);
            AddSlider("CJDegrees", -180, 180, CJUnits.ToDegrees, CJUnits.ToRadians);
            AddSlider("CJLOD", 0, 1, v => (float)Math.Pow(Math.Max(v, 0), 0.25), v => (float)Math.Pow(v, 4));

            // Drawn by the next property (together with SCCache)
            AttributeActions.AddDrawer("CJNone", (_, _, _, _) => { });

            AddPacked("CJUVAnimation", (f, _) => f
                .Vector2("Scroll", 0)
                .Slider("Angle", 2, -180, 180, CJUnits.ToDegrees, CJUnits.ToRadians)
                .Float("Rotate", 3, CJUnits.ToTurns, CJUnits.FromTurns));

            AddPacked("CJHSVG", (f, _) => f
                .Slider("Hue", 0, -0.5f, 0.5f).Slider("Saturation", 1, 0, 2).Slider("Value", 2, 0, 2).Slider("Gamma", 3, 0.01f, 2));

            AddPacked("CJDecalAnimation", (f, _) => f
                .Int("X Frames", 0).Int("Y Frames", 1).Int("Frames", 2).Float("FPS", 3));

            AddPacked("CJDecalSub", (f, _) => f
                .Slider("Ratio X", 0, 0, 1).Slider("Ratio Y", 1, 0, 1).Slider("Fix Border", 2, 0, 1));

            AddPacked("CJDissolve", (f, _) => f
                .Popup("Dissolve Mode", 0, "None", "Alpha", "UV", "Position")
                .Popup("Shape", 1, "Point", "Line").If(v => v.x > 1.5f)
                .Slider("Border", 2, -1, 2).If(v => Mathf.RoundToInt(v.x) == 1)
                .Slider("Blur", 3, 0, 1).If(v => Mathf.RoundToInt(v.x) == 1)
                .Float("Border", 2).If(v => v.x > 1.5f)
                .Float("Blur", 3).If(v => v.x > 1.5f));

            // lilToon turns the UV by w when the shape is a line
            AddPacked("CJDissolvePosition", (f, _) => f
                .Vector3("Position or Direction")
                .Slider("Angle for UV Line", 3, -180, 180, CJUnits.ToDegrees, CJUnits.ToRadians));

            AddPacked("CJDistanceFade", (f, _) => f
                .Float("Start Distance", 0).Float("End Distance", 1).Float("Strength", 2).Toggle("Backface Force Shadow", 3));

            AddPacked("CJBlink", (f, _) => f
                .Slider("Blink Strength", 0, 0, 1)
                .Toggle("Hard Blink", 1, 0.5f).If(v => v.x != 0)
                .Float("Blink Speed", 2, CJUnits.ToPi, CJUnits.FromPi).If(v => v.x != 0)
                .Float("Blink Offset", 3, CJUnits.ToPi, CJUnits.FromPi).If(v => v.x != 0));

            AddPacked("CJGlitter1", (f, _) => f
                .Vector2("Tiling", 0)
                .Slider("Particle Size", 2, 0, 2, v => (float)Math.Sqrt(Math.Max(v, 0)), v => v * v)
                .Float("Contrast", 3));

            AddPacked("CJGlitter2", (f, _) => f
                .Float("Blink Speed", 0).Float("Angle Limit", 1).Float("Light Direction Strength", 2).Slider("Color Randomness", 3, 0, 1));

            AddPacked("CJAudioLinkDefault", (f, _) => f
                .Float("Strength", 0).Slider("Blink Strength", 1, 0, 1).Float("Blink Speed", 2).Slider("Blink Threshold", 3, 0, 1));

            AddPacked("CJAudioLinkUV", (f, _) => f
                .Float("Scale", 0).Float("Offset", 1)
                .Slider("Angle", 2, -180, 180, CJUnits.ToDegrees, CJUnits.ToRadians)
                .Popup("Band", 3, CJUnits.ToBand, CJUnits.FromBand, "Bass", "Low Mid", "High Mid", "Treble"));

            // Names of the rows are arguments
            AddPacked("CJFloats", (f, names) =>
            {
                for (int i = 0; i < names.Length; i++) f.Float(names[i], i);
            });
            AddPacked("CJSliders", (f, names) =>
            {
                for (int i = 0; i < names.Length; i++) f.Slider(names[i], i, 0, 1);
            });
            AddPacked("CJVector3Float", (f, names) => f.Vector3(names[0]).Float(names[1], 3));
            AddPacked("CJVector3Toggle", (f, names) => f.Vector3(names[0]).Toggle(names[1], 3));

            // Two properties that lilToon shows as one setting: x = the property in the argument, y = the property itself
            AddPair("CJRemap", f => f
                .Slider("Min", v => CJUnits.RemapMin(v.x, v.y), (v, n) => Remap(n, CJUnits.RemapMax(v.x, v.y)), -0.01f, 1.01f)
                .Slider("Max", v => CJUnits.RemapMax(v.x, v.y), (v, n) => Remap(CJUnits.RemapMin(v.x, v.y), n), -0.01f, 1.01f));

            AddPair("CJAlphaMask", f => f
                .Toggle("Invert", v => v.x < 0, (v, on) => v.x < 0 == on ? v : new Vector4(v.x == 0 ? -1 : -v.x, v.y + (on ? 1 : -1)))
                .Slider("Transparency", v => v.y - (v.x < 0 ? 1 : 0), (v, n) => new Vector4(v.x, n + (v.x < 0 ? 1 : 0)), -1, 1)
                .Float("Scale (Advanced)", 0)
                .Float("Offset (Advanced)", 1));
        }

        private static Vector4 Remap(float min, float max)
        {
            CJUnits.Remap(min, max, out var scale, out var offset);
            return new Vector4(scale, offset);
        }

        private static void AddSlider(string key, float min, float max, Func<float, float> show, Func<float, float> store) =>
            AttributeActions.AddDrawer(key, (_, property, _, container) => container.Add(new CJSlider(property, min, max, show, store)));

        private static void AddPacked(string key, Action<CJPackedField, string[]> build) =>
            AttributeActions.AddDrawer(key, (_, property, args, container) =>
            {
                var field = new CJPackedField(property, null);
                build(field, string.IsNullOrEmpty(args) ? Array.Empty<string>() : args.Split(',').Select(a => a.Trim()).ToArray());
                field.Initialize(property);
                container.Add(field);
            });

        private static void AddPair(string key, Action<CJPackedField> build) =>
            AttributeActions.AddDrawer(key, (_, property, other, container) =>
            {
                var field = new CJPackedField(property, other.Trim());
                build(field);
                field.Initialize(property);
                container.Add(field);
            });
    }

    /// <summary>Conversions between stored and shown values, same as in lilToon's inspector</summary>
    internal static class CJUnits
    {
        public static float Round(double v) => (float)(Math.Floor(v * 1000000.0 + 0.5) / 1000000.0);

        public static float ToDegrees(float v) => Round(v / Math.PI * 180.0);
        public static float ToRadians(float v) => (float)(v * Math.PI / 180.0);
        public static float ToTurns(float v) => Round(v / Math.PI * 0.5);
        public static float FromTurns(float v) => (float)(v * Math.PI * 2.0);
        public static float ToPi(float v) => Round(v / Math.PI);
        public static float FromPi(float v) => (float)(v * Math.PI);

        public static int ToBand(float v) => (int)Math.Floor((v - 0.125f) * 4 + 0.001f);
        public static float FromBand(int v) => v / 4f + 0.125f;

        public static float RemapMin(float scale, float offset) => Limit(-offset / scale);
        public static float RemapMax(float scale, float offset) => Limit((1 - offset) / scale);
        public static void Remap(float min, float max, out float scale, out float offset)
        {
            if (min == max) max += 0.001f;
            scale = 1 / (max - min);
            offset = min / (min - max);
        }

        private static float Limit(float v) => float.IsNaN(v) ? 0 : Round(Math.Min(Math.Max(v, -0.01f), 1.01f));
    }

    /// <summary>A slider that shows a converted value</summary>
    internal class CJSlider : Slider, IMaterialPropertyElement
    {
        public MaterialProperty Property { get; set; }
        public string ModuleID { get; set; }
        public string LocalizedLabel { get; set; }
        private readonly Func<float, float> show;

        public CJSlider(MaterialProperty property, float min, float max, Func<float, float> show, Func<float, float> store) : base(min, max)
        {
            this.show = show;
            showInputField = true;
            // Registered before Shader Core's callbacks, those expect that the value is already stored
            this.RegisterValueChangedCallback(e =>
            {
                if (e.target == this) Property.floatValue = store(e.newValue);
            });
            ((IMaterialPropertyElement)this).InitializeVisualElement(this, UpdateUI, property);
        }

        public void UpdateUI()
        {
            showMixedValue = false;
            SetValueWithoutNotify(show(Property.floatValue));
            showMixedValue = Property.hasMixedValue;
        }
    }

    /// <summary>Several rows for the parts of one vector, or for two floats. The heading has Shader Core's context menu and override state.</summary>
    internal class CJPackedField : BaseField<Vector4>, IMaterialPropertyElement
    {
        public MaterialProperty Property { get; set; }
        public string ModuleID { get; set; }
        public string LocalizedLabel { get; set; }

        private class Row
        {
            public Action<Vector4[]> refresh;
            public Action<bool> relabel; // true: show the property name
            public Func<Vector4, bool> visible;
            public VisualElement element;
        }

        private static readonly string[] Parts = {".x", ".y", ".z", ".w"};
        private readonly string name1;
        private readonly string name2; // null: Property is a vector
        private readonly VisualElement rowParent;
        private readonly List<Row> rows = new();

        public CJPackedField(MaterialProperty property, string other) : base("", new VisualElement {name = "cj-rows"})
        {
            name1 = property.name;
            name2 = other;
            Property = property;
            style.flexDirection = FlexDirection.Column;
            rowParent = this.Q("cj-rows");
            rowParent.style.flexDirection = FlexDirection.Column;
            rowParent.style.alignItems = Align.Stretch;
            rowParent.style.marginLeft = 12;
        }

        /// <summary>Call when all rows are added</summary>
        public void Initialize(MaterialProperty property)
        {
            ((IMaterialPropertyElement)this).InitializeVisualElement(this, UpdateUI, property);
            RegisterCallback<SCLocalizeEvent>(_ =>
            {
                SCL10n.Load(ModuleID);
                foreach (var row in rows) row.relabel(false);
                UpdateUI();
            });
            RegisterCallback<SCKeyEvent>(e =>
            {
                if (e.keyCode != KeyCode.LeftAlt) return;
                if (!e.isDown) SCL10n.Load(ModuleID);
                foreach (var row in rows) row.relabel(e.isDown);
            });
        }

        // ---------------------------------------------------------------- rows
        public CJPackedField Float(string label, int part, Func<float, float> show = null, Func<float, float> store = null) =>
            Add(new FloatField(), label, Part(part), Get(part, show), Set(part, store));

        public CJPackedField Slider(string label, int part, float min, float max, Func<float, float> show = null, Func<float, float> store = null) =>
            Add(new Slider(min, max) {showInputField = true}, label, Part(part), Get(part, show), Set(part, store));

        public CJPackedField Slider(string label, Func<Vector4, float> get, Func<Vector4, float, Vector4> set, float min, float max) =>
            Add(new Slider(min, max) {showInputField = true}, label, null, get, set);

        public CJPackedField Int(string label, int part) =>
            Add(new IntegerField(), label, Part(part), v => (int)v[part], (v, n) => With(v, part, n));

        public CJPackedField Toggle(string label, int part, float threshold = 0) =>
            Add(new Toggle(), label, Part(part), v => threshold > 0 ? v[part] > threshold : v[part] != 0, (v, on) => With(v, part, on ? 1 : 0));

        public CJPackedField Toggle(string label, Func<Vector4, bool> get, Func<Vector4, bool, Vector4> set) =>
            Add(new Toggle(), label, null, get, set);

        public CJPackedField Vector2(string label, int part)
        {
            var field = new Vector2Field();
            SCStyles.ApplyVectorStyle(field);
            return Add(field, label, ".xy", v => new Vector2(v[part], v[part + 1]), (v, n) => With(With(v, part, n.x), part + 1, n.y));
        }

        public CJPackedField Vector3(string label)
        {
            var field = new Vector3Field();
            SCStyles.ApplyVectorStyle(field);
            return Add(field, label, ".xyz", v => new Vector3(v.x, v.y, v.z), (v, n) => new Vector4(n.x, n.y, n.z, v.w));
        }

        public CJPackedField Popup(string label, int part, params string[] options) =>
            Popup(label, part, v => Mathf.RoundToInt(v), v => v, options);

        public CJPackedField Popup(string label, int part, Func<float, int> show, Func<int, float> store, params string[] options)
        {
            string[] names = options;
            string Name(int i) => i >= 0 && i < names.Length ? names[i] : "";
            var field = new PopupField<int>
            {
                choices = Enumerable.Range(0, options.Length).ToList(),
                formatListItemCallback = Name,
                formatSelectedValueCallback = Name,
            };
            SCStyles.ApplyPopupStyle(field);
            return Add(field, label, Part(part), v => show(v[part]), (v, n) => With(v, part, store(n)),
                () => names = options.Select(SCL10n.L).ToArray());
        }

        /// <summary>Only shows the last row while the condition is met</summary>
        public CJPackedField If(Func<Vector4, bool> condition)
        {
            rows[rows.Count - 1].visible = condition;
            return this;
        }

        private CJPackedField Add<T>(BaseField<T> field, string label, string part, Func<Vector4, T> get, Func<Vector4, T, Vector4> set, Action localize = null)
        {
            var row = new Row {element = field};
            row.relabel = showName =>
            {
                if (!showName) localize?.Invoke();
                field.label = !showName ? SCL10n.L(label) : part == null ? name2 + ", " + name1 : part.StartsWith("_") ? part : name1 + part;
            };
            row.refresh = values =>
            {
                var first = get(values[0]);
                field.showMixedValue = false; // otherwise the text of the first material stays visible
                field.SetValueWithoutNotify(first);
                field.showMixedValue = values.Any(v => !EqualityComparer<T>.Default.Equals(get(v), first));
            };
            field.RegisterValueChangedCallback(e =>
            {
                if (e.target == field) Write(row, v => set(v, e.newValue));
            });
            field.style.marginRight = 0;
            row.relabel(false);
            rowParent.Add(field);
            rows.Add(row);
            return this;
        }

        // For two floats the name of the property, for a vector its component
        private string Part(int part) => name2 == null ? Parts[part] : part == 0 ? name2 : name1;
        private static Func<Vector4, float> Get(int part, Func<float, float> show) => v => show == null ? v[part] : show(v[part]);
        private static Func<Vector4, float, Vector4> Set(int part, Func<float, float> store) => (v, n) => With(v, part, store == null ? n : store(n));
        private static Vector4 With(Vector4 v, int part, float n)
        {
            v[part] = n;
            return v;
        }

        // ---------------------------------------------------------------- values
        private static MaterialProperty Fetch(Object target, string name) => MaterialEditor.GetMaterialProperty(new[] {target}, name);

        private Vector4 Read(Object target) => name2 == null
            ? Fetch(target, name1).vectorValue
            : new Vector4(Fetch(target, name2).floatValue, Fetch(target, name1).floatValue);

        // Goes through MaterialProperty for undo, material variants and animation recording.
        // One material at a time, so that parts that were not edited keep the value of each material.
        private void Write(Row source, Func<Vector4, Vector4> change)
        {
            var targets = Property.targets;
            foreach (var target in targets)
            {
                var before = Read(target);
                var after = change(before);
                if (name2 == null)
                {
                    if (!after.Equals(before)) Fetch(target, name1).vectorValue = after;
                    continue;
                }
                if (after.x != before.x) Fetch(target, name2).floatValue = after.x;
                if (after.y != before.y) Fetch(target, name1).floatValue = after.y;
            }

            Property = MaterialEditor.GetMaterialProperty(targets, name1);
            Refresh(source);
            ((IMaterialPropertyElement)this).SetupVisualElement(this);

            InvokeActions(Property);
            if (name2 != null) InvokeActions(MaterialEditor.GetMaterialProperty(targets, name2));
        }

        private static void InvokeActions(MaterialProperty property)
        {
            if (property.targets[0] is not Material material || !material.shader) return;
            foreach (var attribute in material.shader.GetPropertyAttributes(material.shader.FindPropertyIndex(property.name)))
                AttributeActions.TryInvokeValueChangeAction(attribute, property);
        }

        // The edited row keeps its text, converting the value back would disturb typing
        private void Refresh(Row source)
        {
            var values = Property.targets.Select(Read).ToArray();
            base.SetValueWithoutNotify(values[0]);
            foreach (var row in rows)
            {
                if (row != source) row.refresh(values);
                row.element.style.display = row.visible == null || values.Any(row.visible) ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        public void UpdateUI() => Refresh(null);

        // Every row shows its own state
        protected override void UpdateMixedValueContent() { }
    }
}
