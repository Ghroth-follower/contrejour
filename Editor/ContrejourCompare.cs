using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Ghroth.Contrejour.ContrejourText;
using Object = UnityEngine.Object;

namespace Ghroth.Contrejour
{
    /// <summary>
    /// Renders lilToon materials and their conversions with the same mesh, camera and lights, and measures the difference.
    /// The measured image uses the lilToon style, because the Contrejour style is meant to look different.
    /// </summary>
    internal class ContrejourCompare : EditorWindow
    {
        private const int Size = 192;
        private const float MeanLimit = 1f, PeakLimit = 12f; // of 255

        private class Shot
        {
            public string name;
            public Texture2D original, same, difference, current;
            public float mean, peak;
            public bool Different => mean > MeanLimit || peak > PeakLimit;
        }

        [Serializable]
        private class Pair
        {
            public Material original, converted;
            public bool open;
            [NonSerialized] public List<Shot> shots;
            [NonSerialized] public string error;
        }

        [SerializeField] private List<Pair> pairs = new();
        [SerializeField] private Mesh mesh;
        [SerializeField] private float yaw;
        [SerializeField] private Vector2 scroll;

        [MenuItem(ContrejourMenu.Tools + ContrejourMenu.Compare, false, 40)]
        private static void Open() => Show(ContrejourPlus.SelectedMaterials().Where(ContrejourPlus.IsPlus)
            .Select(m => (ContrejourConverter.SourceOf(m) as Material, m)).Where(p => p.Item1));

        public static void Show(IEnumerable<(Material original, Material converted)> materials)
        {
            var window = GetWindow<ContrejourCompare>();
            window.titleContent = new GUIContent(T("新旧材质对比", "Compare Materials", "マテリアル比較"));
            window.minSize = new Vector2(Size * 4 + 60, 400);
            var list = materials.Select(m => new Pair {original = m.original, converted = m.converted}).ToList();
            if (list.Count == 0) return;
            window.Clear();
            window.pairs = list;
            window.RenderAll();
        }

        private void OnDisable() => Clear();

        private void Clear()
        {
            foreach (var pair in pairs) Clear(pair);
        }

        private static void Clear(Pair pair)
        {
            if (pair.shots != null)
                foreach (var shot in pair.shots)
                    foreach (var texture in new[] {shot.original, shot.same, shot.difference, shot.current}) DestroyImmediate(texture);
            pair.shots = null;
            pair.error = null;
        }

        // ---------------------------------------------------------------- window
        private void OnGUI()
        {
            EditorGUILayout.HelpBox(T("前三列用来检查转换是否准确：原材质、新材质的 lilToon 风格、两者差异（放大 8 倍）。最后一列是新材质现在的样子，Contrejour 风格本来就和原版不同。\n会动的效果（闪粉、滚动、AudioLink）每次渲染时间不同，有少量差异是正常的。", "The first three columns check the conversion: original, new material in lilToon style, difference (8x). The last column shows the new material as it is now. The Contrejour style is meant to look different.\nMoving effects (glitter, scrolling, AudioLink) always differ a little.", "左の 3 列は変換の確認用です：元のマテリアル、新しいマテリアルの lilToon スタイル、両者の差（8 倍）。最後の列は新しいマテリアルの現在の見た目で、Contrejour スタイルが元と違うのは正常です。\n動く効果（ラメ、スクロール、AudioLink）には常にわずかな差が出ます。"), MessageType.Info);
            EditorGUILayout.BeginHorizontal();
            mesh = (Mesh)EditorGUILayout.ObjectField(T("模型（空 = 球体）", "Mesh (empty = sphere)", "メッシュ（空 = 球）"), mesh, typeof(Mesh), true);
            yaw = EditorGUILayout.Slider(T("旋转", "Rotation", "回転"), yaw, -180, 180);
            if (GUILayout.Button(T("重新渲染", "Render", "再描画"), GUILayout.Width(90)))
            {
                RenderAll();
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndHorizontal();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var pair in pairs)
            {
                EditorGUILayout.BeginHorizontal();
                pair.open = EditorGUILayout.Foldout(pair.open, Status(pair), true);
                EditorGUILayout.ObjectField(pair.original, typeof(Material), false);
                EditorGUILayout.ObjectField(pair.converted, typeof(Material), false);
                EditorGUILayout.EndHorizontal();
                if (!pair.open || pair.shots == null) continue;
                foreach (var shot in pair.shots)
                {
                    EditorGUILayout.LabelField(shot.name + T($"　平均差 {shot.mean:0.00}，最大差 {shot.peak:0}（满分 255）", $"  mean {shot.mean:0.00}, max {shot.peak:0} of 255", $"  平均差 {shot.mean:0.00}、最大差 {shot.peak:0}（最大 255）") + (shot.Different ? "　⚠" : ""));
                    var rect = GUILayoutUtility.GetRect(Size * 4, Size, GUILayout.ExpandWidth(false));
                    rect.width = Size;
                    foreach (var texture in new[] {shot.original, shot.same, shot.difference, shot.current})
                    {
                        if (texture) GUI.DrawTexture(rect, texture);
                        rect.x += Size;
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private static string Status(Pair pair)
        {
            if (pair.error != null) return "✕ " + pair.error;
            if (pair.shots == null) return T("未渲染", "Not rendered", "未描画");
            int count = pair.shots.Count(s => s.Different);
            return count == 0 ? T("✓ 一致", "✓ Same", "✓ 一致") : T($"⚠ {count} 种光照下有差异", $"⚠ {count} light setup(s) differ", $"⚠ {count} 種類のライトで差があります");
        }

        // ---------------------------------------------------------------- rendering
        private void RenderAll()
        {
            // Otherwise the first image would show the placeholder of a shader that is still compiling
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            PreviewRenderUtility preview = null;
            try
            {
                preview = new PreviewRenderUtility();
                for (int i = 0; i < pairs.Count; i++)
                {
                    var pair = pairs[i];
                    Clear(pair);
                    if (!pair.original || !pair.converted) { pair.error = T("材质丢失", "Missing material", "マテリアルが見つかりません"); continue; }
                    if (EditorUtility.DisplayCancelableProgressBar("Contrejour", pair.converted.name, (float)i / pairs.Count)) break;
                    try { pair.shots = RenderPair(preview, pair); }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                        pair.error = e.Message;
                    }
                    pair.open |= pair.shots != null && pair.shots.Any(s => s.Different);
                }
            }
            finally
            {
                preview?.Cleanup();
                ShaderUtil.allowAsyncCompilation = async;
                EditorUtility.ClearProgressBar();
            }
            Repaint();
        }

        private static (string name, Action<PreviewRenderUtility> setup)[] Setups => new (string, Action<PreviewRenderUtility>)[]
        {
            (T("正面光", "Front light", "正面光"), p => Lights(p, Quaternion.Euler(30, 20, 0), 1, 0.2f)),
            (T("侧光", "Side light", "横からの光"), p => Lights(p, Quaternion.Euler(10, 90, 0), 1, 0.2f)),
            (T("逆光", "Backlight", "逆光"), p => Lights(p, Quaternion.Euler(20, 170, 0), 1, 0.2f)),
            (T("只有环境光", "Ambient only", "環境光のみ"), p => Lights(p, Quaternion.identity, 0, 0.35f)),
            (T("暗处 + 点光源", "Dark with a point light", "暗所 + ポイントライト"), p =>
            {
                Lights(p, Quaternion.Euler(50, -30, 0), 0.1f, 0.05f);
                var light = p.lights[1];
                light.type = LightType.Point;
                light.renderMode = LightRenderMode.ForcePixel;
                light.transform.position = new Vector3(1.2f, 0.8f, -1.2f);
                light.range = 5;
                light.color = new Color(1, 0.8f, 0.6f);
                light.intensity = 1.5f;
            }),
        };

        // The camera looks along +Z
        private static void Lights(PreviewRenderUtility preview, Quaternion rotation, float intensity, float ambient)
        {
            preview.lights[0].type = LightType.Directional;
            preview.lights[0].transform.rotation = rotation;
            preview.lights[0].color = Color.white;
            preview.lights[0].intensity = intensity;
            preview.lights[1].type = LightType.Directional;
            preview.lights[1].renderMode = LightRenderMode.Auto;
            preview.lights[1].intensity = 0;
            preview.ambientColor = new Color(ambient, ambient, ambient);
        }

        private List<Shot> RenderPair(PreviewRenderUtility preview, Pair pair)
        {
            var same = new Material(pair.converted) {hideFlags = HideFlags.HideAndDontSave};
            var result = new List<Shot>();
            try
            {
                if (same.HasProperty("_CJStyle")) same.SetFloat("_CJStyle", 1);
                ContrejourPlus.Sync(same);
                foreach (var (name, setup) in Setups)
                {
                    setup(preview);
                    var shot = new Shot
                    {
                        name = name,
                        original = Render(preview, pair.original),
                        same = Render(preview, same),
                        current = Render(preview, pair.converted),
                    };
                    result.Add(shot);
                    Measure(shot);
                }
                return result;
            }
            finally { DestroyImmediate(same); }
        }

        private Texture2D Render(PreviewRenderUtility preview, Material material)
        {
            var target = mesh ? mesh : Sphere();
            var bounds = target.bounds;
            float scale = 1 / Mathf.Max(bounds.extents.magnitude, 0.0001f);
            if (!mesh) scale = 2; // radius 1

            var camera = preview.camera;
            camera.transform.SetPositionAndRotation(new Vector3(0, 0, -6), Quaternion.identity);
            camera.fieldOfView = 22;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 30;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.25f, 0.25f, 0.28f, 1);
            camera.depthTextureMode = DepthTextureMode.Depth;

            preview.BeginPreview(new Rect(0, 0, Size, Size), GUIStyle.none);
            var rotation = Quaternion.Euler(0, 180 + yaw, 0);
            var matrix = Matrix4x4.TRS(rotation * bounds.center * -scale, rotation, Vector3.one * scale);
            for (int i = 0; i < target.subMeshCount; i++) preview.DrawMesh(target, matrix, material, i);
            preview.Render();
            var rendered = preview.EndPreview();

            var copy = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var active = RenderTexture.active;
            Graphics.Blit(rendered, copy);
            RenderTexture.active = copy;
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) {hideFlags = HideFlags.HideAndDontSave};
            texture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            // The window blends with alpha
            var pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++) pixels[i].a = 255;
            texture.SetPixels32(pixels);
            texture.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(copy);
            return texture;
        }

        private static Mesh sphere;
        private static Mesh Sphere()
        {
            if (sphere) return sphere;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere = go.GetComponent<MeshFilter>().sharedMesh;
            DestroyImmediate(go);
            return sphere;
        }

        private static void Measure(Shot shot)
        {
            var a = shot.original.GetPixels32();
            var b = shot.same.GetPixels32();
            var d = new Color32[a.Length];
            long sum = 0;
            int peak = 0;
            for (int i = 0; i < a.Length; i++)
            {
                int red = Math.Abs(a[i].r - b[i].r), green = Math.Abs(a[i].g - b[i].g), blue = Math.Abs(a[i].b - b[i].b);
                sum += red + green + blue;
                peak = Math.Max(peak, Math.Max(red, Math.Max(green, blue)));
                d[i] = new Color32((byte)Math.Min(red * 8, 255), (byte)Math.Min(green * 8, 255), (byte)Math.Min(blue * 8, 255), 255);
            }
            shot.mean = sum / (a.Length * 3f);
            shot.peak = peak;
            shot.difference = new Texture2D(Size, Size, TextureFormat.RGBA32, false) {hideFlags = HideFlags.HideAndDontSave};
            shot.difference.SetPixels32(d);
            shot.difference.Apply();
        }
    }
}
