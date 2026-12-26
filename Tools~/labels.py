"""Inspector labels for build_plus.py (executed there, it can use PO and label()).

Tables use one entry per line: property|English label|Chinese label
"""
class _Zh(dict):
    """English label -> Chinese label. Remembers what was asked for but not found."""
    missing = set()
    def get(self, k, d=None):
        if k and k not in self: self.missing.add(k)
        return dict.get(self, k, d)
    def add(self, en, zh):
        assert self.setdefault(en, zh) == zh, (en, self[en], zh)

# the Contrejour modules say 遮罩, use one word in the whole inspector
PO['zh'] = {k: v.replace('蒙版', '遮罩') for k, v in PO['zh'].items()}
EN = {'sNone': 'None', 'Atras': 'Atlas'}
ZH = _Zh()
def _pairs(t):
    for l in t.strip().split('\n'): ZH.add(*l.split('|'))

_pairs('''Color|颜色
Offset|偏移
Texture|贴图
Mask|遮罩
Scale|缩放
Border|边界
Blur|模糊
Strength|强度
None|无
Add|相加
Subtract|相减
Multiply|正片叠底
Normal|正常
Screen|滤色
Replace|替换
Off|不剔除（双面）
Front|剔除正面
Back|剔除背面
Alpha|透明度
Position|坐标
Vertex|顶点
Flat|平面化
Mono|单色
LUT|LUT 贴图
SDF|SDF（脸部阴影图）
Rim|边缘
UV|UV
UV0|UV0
UV1|UV1
UV2|UV2
UV3|UV3
UV4|UV4
UV5|UV5
UV6|UV6
UV7|UV7
VertexID|顶点 ID
MatCap|MatCap
Mask Spectrum|遮罩（频谱）
Pixel slower|像素（较慢）
R to Width|R → 宽度
RGBA to Normal and Width|RGBA → 法线和宽度
UV Mode|UV 模式
Cull Mode|剔除模式
Color Mask|颜色写入通道
Color Type|颜色类型
Discard Mode|隐藏方式
ZClip|深度裁剪 (ZClip)
ZWrite|写入深度 (ZWrite)
ZTest|深度测试 (ZTest)
AlphaToMask|AlphaToMask
Offset Factor|深度偏移系数 (Offset Factor)
Offset Units|深度偏移单位 (Offset Units)
Main Color Power|主色强度
Get color from Main|从主色获取颜色
Fresnel Power|菲涅尔强度
Smoothness|平滑度
Metallic|金属度
Blend|混合强度''')

# ---------------------------------------------------------------- groups: lilToon comment|English title|Chinese title
GROUPS = {}
for _l in '''Base|Base and Lighting|基础与光照
Main|Main Color|主色
Main2nd|Main Color 2nd|第二主色
Main3rd|Main Color 3rd|第三主色
Alpha Mask|Alpha Mask|透明度遮罩
NormalMap|Normal Map|法线贴图
NormalMap 2nd|Normal Map 2nd|第二法线贴图
Anisotropy|Anisotropy|各向异性反射
Backlight|lilToon Backlight|lilToon 背光
Shadow|lilToon Shade|lilToon 三层阴影
Rim Shade|Rim Shade|边缘阴影
Reflection|Reflection|反射
MatCap|lilToon MatCap|lilToon MatCap
MatCap 2nd|lilToon MatCap 2nd|lilToon 第二 MatCap
Rim|Rim Light|边缘光
Glitter|lilToon Glitter|lilToon 闪粉
Emmision|lilToon Emission|lilToon 自发光
Emmision2nd|lilToon Emission 2nd|lilToon 第二自发光
Parallax|Parallax High Load|视差（高负载）
Distance Fade|Distance Fade|距离淡化
AudioLink|AudioLink|AudioLink
Dissolve|Dissolve|溶解
ID Mask|ID Mask|ID 遮罩（按顶点 ID 隐藏）
UDIM Discard|UV Tile Discard|UV 分块隐藏 (UDIM)
Outline|Outline|轮廓
Tessellation|Tessellation High Load|曲面细分（高负载）
For Multi|Near Clipping|近距离裁剪
Save (Unused)|Unused|未使用
VRChat|VRChat Fallback|VRChat 备用着色器
Advanced|Rendering and Stencil|渲染与模板测试
Outline Advanced|Outline Rendering|轮廓的渲染设置
Fur|Fur High Load|毛发（高负载）
Fur Advanced|Fur Rendering|毛发的渲染设置
Refraction|Refraction High Load|折射（高负载）
Gem|Gem|宝石
Pre|PrePass|预通道 (PrePass)'''.split('\n'):
    _k, _en, _zh = _l.split('|'); GROUPS[_k] = (_en, _zh)

# Foldouts at the end of the inspector for groups that most materials do not need
SECTIONS = {
    'More Effects': ('Main3rd', 'NormalMap 2nd', 'MatCap 2nd', 'Emmision2nd', 'Rim Shade', 'Anisotropy', 'Parallax', 'Distance Fade', 'Dissolve', 'AudioLink'),
    'Rendering Settings': ('ID Mask', 'UDIM Discard', 'For Multi', 'VRChat', 'Advanced', 'Outline Advanced', 'Fur Advanced', 'Pre'),
}
SECTION_ZH = {'More Effects': '更多效果', 'Rendering Settings': '渲染设置'}

# What a group shows directly. Everything else is in its "Advanced" foldout, groups that are not listed show everything.
KEY = {g: set(p.split()) for g, p in {
    'Base': '_Cutoff _LightMinLimit _LightMaxLimit _MonochromeLighting _AsUnlit',
    'Main': '_Color _MainTex _MainTexHSVG',
    'Backlight': '_UseBacklight _BacklightColor _BacklightColorTex _BacklightMainStrength _BacklightBorder _BacklightBlur _BacklightDirectivity',
    'Shadow': '''_UseShadow _ShadowStrength _ShadowStrengthMask _ShadowColor _ShadowBorder _ShadowBlur _Shadow2ndColor _Shadow2ndBorder _Shadow2ndBlur
        _Shadow3rdColor _Shadow3rdBorder _Shadow3rdBlur _ShadowBorderColor _ShadowBorderRange''',
    'Reflection': '_UseReflection _Smoothness _SmoothnessTex _Metallic _MetallicGlossMap _Reflectance _ReflectionColor _ApplySpecular _SpecularToon _ApplyReflection',
    'Rim': '_UseRim _RimColor _RimColorTex _RimBorder _RimBlur _RimFresnelPower _RimEnableLighting _RimShadowMask _RimBlendMode',
    'Glitter': '_UseGlitter _GlitterColor _GlitterColorTex _GlitterMainStrength _GlitterParams1 _GlitterParams2 _GlitterEnableLighting',
    'Outline': '_OutlineColor _OutlineTex _OutlineTexHSVG _OutlineWidth _OutlineWidthMask _OutlineFixWidth _OutlineEnableLighting',
    'Fur': '_FurNoiseMask _FurMask _FurLengthMask _FurVector _FurGravity _FurAO _FurLayerNum _FurRootOffset _FurCutoutLength',
}.items()}
for _g, _n in ('Main2nd', '2nd'), ('Main3rd', '3rd'):
    KEY[_g] = {f'_UseMain{_n}Tex', f'_Color{_n}'} | {f'_Main{_n}{x}' for x in ('Tex', 'TexAngle', 'Tex_UVMode', 'TexIsDecal', 'BlendMask', 'TexBlendMode', 'EnableLighting')}
for _g, _n in ('MatCap', 'MatCap'), ('MatCap 2nd', 'MatCap2nd'):
    KEY[_g] = {f'_Use{_n}'} | {f'_{_n}{x}' for x in ('Color', 'Tex', 'Blend', 'BlendMask', 'EnableLighting', 'ShadowMask', 'BlendMode')}
for _g, _n in ('Emmision', 'Emission'), ('Emmision2nd', 'Emission2nd'):
    KEY[_g] = {f'_Use{_n}'} | {f'_{_n}{x}' for x in ('Color', 'Map', 'Map_ScrollRotate', 'MainStrength', 'Blend', 'BlendMask', 'Blink')}

# ---------------------------------------------------------------- enums: display name in lilToon -> [title, options]
_cull, _blend, _alpha = ['Cull Mode', 'Off', 'Front', 'Back'], ['Normal', 'Add', 'Screen', 'Multiply'], ['None', 'Replace', 'Multiply', 'Add', 'Subtract']
ENUMS = {
    'sCullModes': _cull, 'sBlendModes': ['sBlendMode'] + _blend, 'sAlphaModes': ['sTransparentMode'] + _alpha, 'sAlphaMaskModes': ['sAlphaMask'] + _alpha,
    'sDistanceFadeModes': ['Mode', 'Vertex', 'Position'], 'sOutlineVertexColorUsages': ['sVertexColor', 'None', 'R to Width', 'RGBA to Normal and Width'],
    'sShadowColorTypes': ['sColorType', 'Normal', 'LUT'], 'sShadowMaskTypes': ['sMaskType', 'Strength', 'Flat', 'SDF'],
    'sAudioLinkUVModes': ['sAudioLinkUVMode', 'None', 'Rim', 'UV', 'Mask', 'Mask Spectrum', 'Position'],
    'sAudioLinkVertexUVModes': ['sAudioLinkUVMode', 'None', 'Position', 'UV', 'Mask'], 'sPreOutTypes': ['sOutType', 'Normal', 'Flat', 'Mono'],
}

# ---------------------------------------------------------------- packed vectors and converted values: Editor/ContrejourDrawers.cs
VECTORS, VECTOR_DRAWERS = {}, {}
def _vectors(d, t):
    for l in t.strip().split('\n'):
        k, attr, en, zh = l.split('|'); d[k] = (en, attr); ZH.add(en, zh)
_vectors(VECTOR_DRAWERS, '''lilUVAnim|CJUVAnimation|UV Animation|UV 动画
lilHSVG|CJHSVG|Tone Correction|色调校正
lilAngle|CJDegrees|Angle|角度
lilLOD|CJLOD|LOD|LOD
lilDecalAnim|CJDecalAnimation|Decal Animation|贴花动画
lilDecalSub|CJDecalSub|Decal Ratio|贴花比例
lilDissolve|CJDissolve|Dissolve|溶解
lilDissolveP|CJDissolvePosition|Dissolve Position|溶解位置
lilFFFB|CJDistanceFade|Distance Fade|距离淡化
lilBlink|CJBlink|Blink|闪烁
lilVec2R|CJSliders(X, Y)|Blend UV1|混合 UV1
lilVec2|CJFloats(Columns, Rows)|Atlas|图集拆分
lilVec3|SCVector3|Start Position|初始位置
lilVec3B|CJVector3Toggle(Direction, Object Following)|Light Direction Override|光照方向覆盖
lilGlitParam1|CJGlitter1|Particles|颗粒
lilGlitParam2|CJGlitter2|Particle Blink|颗粒闪烁
lilFRFR|CJAudioLinkDefault|Default without AudioLink|没有 AudioLink 时的默认值
lilALUVParams|CJAudioLinkUV|UV and Band|UV 与频段
lilALLocal|CJFloats(BPM, Notes, Offset)|Local Map Timing|本地 Map 节拍''')
VECTOR_DRAWERS['lilColorMask'] = ('Color Mask', 'SCEnum(' + ', '.join(f'{n}, {i}' for i, n in enumerate('None A B BA G GA GB GBA R RA RB RBA RG RGA RGB RGBA'.split())) + ')')
for _n in 'A B BA G GA GB GBA R RA RB RBA RG RGA RGB RGBA'.split(): ZH.add(_n, _n)
_vectors(VECTORS, '''_ShadowAOShift|CJFloats(1st Scale, 1st Offset, 2nd Scale, 2nd Offset)|AO Adjustment (1st, 2nd)|AO 调整（第一/二层）
_ShadowAOShift2|CJFloats(3rd Scale, 3rd Offset)|AO Adjustment (3rd)|AO 调整（第三层）
_AlphaMaskScale|SCCache][CJNone|Mask Scale|遮罩倍率
_AlphaMaskValue|CJAlphaMask(_AlphaMaskScale)|Mask Adjustment|遮罩调整
_OutlineLitScale|SCCache][CJNone|Lit Range Scale|受光面范围 倍率
_OutlineLitOffset|CJRemap(_OutlineLitScale)|Lit Range|受光面范围
_BacklightBorder|CJInverse|Border|边界
_RimBorder|CJInverse|Border|边界
_RimIndirBorder|CJInverse|Indirect Light Border|间接光 边界
_AudioLinkVertexUVParams|CJAudioLinkUV|Vertex UV and Band|顶点 UV 与频段
_AudioLinkVertexStart|SCVector3|Vertex Start Position|顶点 初始位置
_AudioLinkVertexStrength|CJVector3Float(Moving Vector, Normal Strength)|Vertex Movement|顶点 运动
_FakeShadowVector|CJVector3Float(Vector, Offset)|Fake Shadow Direction|假阴影方向
_FurVector|CJVector3Float(Vector, Length)|Fur Direction|毛发方向
_EmissionBlendMask_ScrollRotate|CJUVAnimation|Mask UV Animation|遮罩 UV 动画
_Emission2ndBlendMask_ScrollRotate|CJUVAnimation|Mask UV Animation|遮罩 UV 动画
_AudioLinkMask_ScrollRotate|CJUVAnimation|Mask UV Animation|遮罩 UV 动画
_DissolveNoiseMask_ScrollRotate|CJUVAnimation|Noise UV Animation|噪点 UV 动画
_Main2ndDissolveNoiseMask_ScrollRotate|CJUVAnimation|Noise UV Animation|噪点 UV 动画
_Main3rdDissolveNoiseMask_ScrollRotate|CJUVAnimation|Noise UV Animation|噪点 UV 动画''')
# rows inside the drawers, translated through the same po file
DRAWER_LABELS = {}
def _rows(t):
    for l in t.strip().split('\n'): DRAWER_LABELS.update([l.split('|')])
_rows('''Scroll|滚动
Angle|角度
Rotate|旋转
Hue|色相
Saturation|饱和度
Value|亮度
Gamma|伽玛
X Frames|X 轴帧数
Y Frames|Y 轴帧数
Frames|总帧数
FPS|FPS
Ratio X|X 比率
Ratio Y|Y 比率
Fix Border|修复边界
Dissolve Mode|溶解模式
Shape|形状
Point|点
Line|线
None|无
Alpha|透明度
UV|UV
Position|坐标
Border|边界
Blur|模糊
Position or Direction|位置或方向
Angle for UV Line|角度（UV + 线）
Start Distance|开始距离
End Distance|结束距离
Strength|强度
Backface Force Shadow|背面强制阴影
Blink Strength|闪烁强度
Hard Blink|禁用渐变闪烁
Blink Speed|闪烁速度
Blink Offset|闪烁偏移
Blink Threshold|闪烁阈值
Tiling|密度
Particle Size|颗粒大小
Contrast|对比度
Angle Limit|角度限制
Light Direction Strength|光线方向影响
Color Randomness|随机颜色
Scale|缩放
Offset|偏移
Band|频段
Bass|低音 (Bass)
Low Mid|中低音 (Low Mid)
High Mid|中高音 (High Mid)
Treble|高音 (Treble)
Min|最小值
Max|最大值
Invert|反转
Transparency|透明度偏移
Scale (Advanced)|倍率（高级）
Offset (Advanced)|偏移（高级）
X|X
Y|Y
Columns|列数
Rows|行数
Direction|方向
Object Following|跟随对象方向
BPM|BPM
Notes|拍数
1st Scale|第一层 倍率
1st Offset|第一层 偏移
2nd Scale|第二层 倍率
2nd Offset|第二层 偏移
3rd Scale|第三层 倍率
3rd Offset|第三层 偏移
Moving Vector|运动方向
Normal Strength|法线强度
Vector|方向
Length|长度''')

HIDDEN = set('_TransparentMode _UseOutline _AsOverlay _BeforeExposureLimit _lilDirectionalLightStrength'.split())
HEADER = set('''_UseMain2ndTex _UseMain3rdTex _UseBumpMap _UseBump2ndMap _UseAnisotropy _UseBacklight _UseShadow _UseRimShade _UseReflection _UseMatCap
_UseMatCap2nd _UseRim _UseGlitter _UseEmission _UseEmission2nd _UseParallax _UseAudioLink _IDMaskCompile _UDIMDiscardCompile'''.split())
NAMED = {h: '' for h in HEADER}  # the foldout title is the label
def _named(t):
    for l in t.strip().split('\n'):
        k, en, zh = l.split('|'); NAMED[k] = en; ZH.add(en, zh)
_named('''_BackfaceColor|Backface Color|背面颜色
_AsUnlit|As Unlit|Unlit 化（不受光照）
_LightMinLimit|Min Brightness|最低亮度
_LightMaxLimit|Max Brightness|最高亮度
_MonochromeLighting|Monochrome Light|光照去色
_AsUnlit|Unlit|无光照
_VertexLightStrength|Vertex Light Strength|顶点光照强度
_AlphaBoostFA|Alpha Boost for Point and Spot Lights|点光源/聚光灯下的透明度提升
_AAStrength|Anti-aliased Shading|抗锯齿阴影
_Cutoff|Cutoff|透明裁剪阈值 (Cutoff)
_SubpassCutoff|Subpass Cutoff|子通道裁剪阈值
_UseDither|Dither|抖动 (Dither)
_DitherTex|Dither Texture|抖动贴图
_DitherMaxValue|Dither Max Value|抖动最大值
_EnvRimBorder|Light Volumes Rim Border|Light Volumes 光照边界宽度
_EnvRimBlur|Light Volumes Rim Blur|Light Volumes 光照边界模糊
_MainGradationStrength|Gradation Map Strength|渐变映射强度
_MainGradationTex|Gradation Map|渐变映射
_MainColorAdjustMask|Tone Correction Mask|色调校正遮罩
_AlphaMask|Mask Texture|遮罩贴图
_BumpScale|Normal Scale|法线强度
_Bump2ndScale|Normal Scale|法线强度
_Bump2ndScaleMask|Normal Scale Mask|法线强度遮罩
_MatCapBumpScale|Normal Scale|法线强度
_MatCap2ndBumpScale|Normal Scale|法线强度
_AnisotropyTangentMap|Tangent Map|切线贴图
_AnisotropyScale|Anisotropy Scale|各向异性强度
_AnisotropyScaleMask|Anisotropy Scale Mask|各向异性强度遮罩
_AnisotropyTangentWidth|1st Tangent Width|第一高光 切线方向宽度
_AnisotropyBitangentWidth|1st Bitangent Width|第一高光 副切线方向宽度
_AnisotropyShift|1st Specular Offset|第一高光 偏移
_AnisotropyShiftNoiseScale|1st Noise Strength|第一高光 噪点强度
_AnisotropySpecularStrength|1st Strength|第一高光 强度
_Anisotropy2ndTangentWidth|2nd Tangent Width|第二高光 切线方向宽度
_Anisotropy2ndBitangentWidth|2nd Bitangent Width|第二高光 副切线方向宽度
_Anisotropy2ndShift|2nd Specular Offset|第二高光 偏移
_Anisotropy2ndShiftNoiseScale|2nd Noise Strength|第二高光 噪点强度
_Anisotropy2ndSpecularStrength|2nd Strength|第二高光 强度
_AnisotropyShiftNoiseMask|Noise Texture|噪点贴图
_Anisotropy2Reflection|Apply to Reflection|应用到反射
_Anisotropy2MatCap|Apply to MatCap|应用到 MatCap
_Anisotropy2MatCap2nd|Apply to MatCap 2nd|应用到第二 MatCap
_ShadowStrengthMask|Strength Mask|强度遮罩
_ShadowStrengthMaskLOD|Strength Mask LOD Blur|强度遮罩模糊 (LOD)
_ShadowBorderMask|AO Map (RGB: 1st, 2nd, 3rd)|AO 贴图（RGB = 第一/二/三层）
_ShadowBorderMaskLOD|AO Map LOD Blur|AO 贴图模糊 (LOD)
_ShadowBlurMask|Blur Mask (RGB: 1st, 2nd, 3rd)|模糊遮罩（RGB = 第一/二/三层）
_ShadowBlurMaskLOD|Blur Mask LOD Blur|模糊遮罩模糊 (LOD)
_ShadowPostAO|Ignore Border Properties for AO|AO 忽略边界设置
_ShadowColor|1st Color|第一层 颜色
_ShadowColorTex|1st Color Texture|第一层 颜色贴图
_ShadowNormalStrength|1st Normal Map Strength|第一层 法线贴图强度
_ShadowBorder|1st Border|第一层 边界
_ShadowBlur|1st Blur|第一层 模糊
_ShadowReceive|1st Receive Shadow|第一层 接收投影
_Shadow2ndColor|2nd Color (Alpha: Strength)|第二层 颜色（A = 强度）
_Shadow2ndColorTex|2nd Color Texture|第二层 颜色贴图
_Shadow2ndNormalStrength|2nd Normal Map Strength|第二层 法线贴图强度
_Shadow2ndBorder|2nd Border|第二层 边界
_Shadow2ndBlur|2nd Blur|第二层 模糊
_Shadow2ndReceive|2nd Receive Shadow|第二层 接收投影
_Shadow3rdColor|3rd Color (Alpha: Strength)|第三层 颜色（A = 强度）
_Shadow3rdColorTex|3rd Color Texture|第三层 颜色贴图
_Shadow3rdNormalStrength|3rd Normal Map Strength|第三层 法线贴图强度
_Shadow3rdBorder|3rd Border|第三层 边界
_Shadow3rdBlur|3rd Blur|第三层 模糊
_Shadow3rdReceive|3rd Receive Shadow|第三层 接收投影
_ShadowBorderColor|Border Color|边界颜色
_ShadowMainStrength|Shade Contrast|阴影对比度（混入主色）
_ShadowEnvStrength|Environment Strength on Shade Color|阴影颜色受环境光影响
_ShadowFlatBorder|Flat Mask Border|平面化遮罩 边界
_ShadowFlatBlur|Flat Mask Blur|平面化遮罩 模糊
_SmoothnessTex|Smoothness Texture|平滑度贴图
_MetallicGlossMap|Metallic Texture|金属度贴图
_GSAAStrength|GSAA (Specular Anti-aliasing)|GSAA（高光抗锯齿）
_ApplySpecular|Specular|高光
_ApplySpecularFA|Multi Light Specular|多光源高光
_SpecularToon|Toon Specular|卡通高光
_SpecularNormalStrength|Specular Normal Map Strength|高光 法线贴图强度
_SpecularBorder|Specular Border|高光 边界
_SpecularBlur|Specular Blur|高光 模糊
_ReflectionNormalStrength|Reflection Normal Map Strength|环境反射 法线贴图强度
_ReflectionColorTex|Color Texture|颜色贴图
_ReflectionCubeColor|Cubemap Color|Cubemap 颜色
_ReflectionCubeTex|Cubemap Fallback|备用反射 Cubemap
_ReflectionCubeOverride|Override Environment Cubemap|始终使用备用 Cubemap
_ReflectionCubeEnableLighting|Enable Lighting for Fallback|备用 Cubemap 启用照明
_MatCapLod|Texture Blur|贴图模糊
_MatCap2ndLod|Texture Blur|贴图模糊
_MatCapBumpMap|Custom Normal Map|自定义法线贴图
_MatCap2ndBumpMap|Custom Normal Map|自定义法线贴图
_MatCapCustomNormal|Use Custom Normal Map|启用自定义法线贴图
_MatCap2ndCustomNormal|Use Custom Normal Map|启用自定义法线贴图
_RimDirStrength|Light Direction Strength|光线方向影响
_RimDirRange|Direct Light Width|直射光宽度
_RimIndirRange|Indirect Light Width|间接光宽度
_RimIndirColor|Indirect Light Color|间接光 颜色
_RimIndirBlur|Indirect Light Blur|间接光 模糊
_GlitterUVMode|Glitter UV|闪粉 UV
_GlitterColorTex_UVMode|Color Texture UV|颜色贴图 UV
_GlitterColorTex|Color Texture|颜色贴图
_GlitterScaleRandomize|Randomize Size|大小随机化
_GlitterApplyShape|Use Shape Texture|启用形状贴图
_GlitterShapeTex|Shape Texture|形状贴图
_GlitterAngleRandomize|Randomize Angle|角度随机化
_GlitterSensitivity|Sensitivity|视角灵敏度
_EmissionBlendMask|Blend Mask|混合遮罩
_Emission2ndBlendMask|Blend Mask|混合遮罩
_EmissionUseGrad|Use Gradation|启用渐变
_Emission2ndUseGrad|Use Gradation|启用渐变
_EmissionGradTex|Gradation Texture|渐变贴图
_Emission2ndGradTex|Gradation Texture|渐变贴图
_EmissionGradSpeed|Gradation Speed|渐变速度
_Emission2ndGradSpeed|Gradation Speed|渐变速度
_ParallaxMap|Parallax Map|视差贴图
_Parallax|Parallax Scale|视差强度
_UsePOM|Parallax Occlusion Mapping|视差遮蔽 (POM)
_DistanceFadeRimColor|Rim Color|边缘 颜色
_DistanceFadeRimFresnelPower|Rim Fresnel Power|边缘 菲涅尔强度
_AudioLink2Main2nd|Apply to Main Color 2nd|作用于第二主色
_AudioLink2Main3rd|Apply to Main Color 3rd|作用于第三主色
_AudioLink2Emission|Apply to Emission|作用于自发光
_AudioLink2EmissionGrad|Apply to Emission Gradation|作用于自发光渐变
_AudioLink2Emission2nd|Apply to Emission 2nd|作用于第二自发光
_AudioLink2Emission2ndGrad|Apply to Emission 2nd Gradation|作用于第二自发光渐变
_AudioLink2Vertex|Apply to Vertices|作用于顶点
_AudioLinkVertexUVMode|Vertex UV Mode|顶点 UV 模式
_AudioLinkMask_UVMode|Mask UV Mode|遮罩 UV 模式
_AudioLinkMask|Mask (RGB: Delay, Band, Strength)|遮罩（RGB = 延迟/频段/强度）
_AudioLinkAsLocal|Use Local Map|使用本地 Map
_AudioLinkLocalMap|Local Map|本地 Map
_DissolveMask|Dissolve Mask|溶解遮罩
_DissolveNoiseMask|Dissolve Noise|溶解噪点
_DissolveNoiseStrength|Dissolve Noise Strength|溶解噪点强度
_DissolveColor|Dissolve Edge Color|溶解边缘颜色
_IDMaskFrom|ID Source|ID 来源
_IDMaskIsBitmap|IDs Are Bitmaps|ID 作为位掩码
_IDMaskControlsDissolve|Control Dissolve|用于控制溶解
_UDIMDiscardUV|Discard UV|使用的 UV
_OutlineLitColor|Lit Color (Alpha: Strength)|受光面颜色（A = 强度）
_OutlineLitApplyTex|Lit Color from Main|受光面颜色取自主色
_OutlineLitShadowReceive|Lit Side Receives Shadow|受光面接收投影
_OutlineWidth|Width|宽度
_OutlineWidthMask|Width Mask|宽度遮罩
_OutlineVectorTex|Vector Map|方向贴图
_OutlineVectorScale|Vector Strength|方向强度
_OutlineVectorUVMode|Vector Map UV|方向贴图 UV
_OutlineVertexR2Width|Vertex Color|顶点颜色用途
_OutlineZBias|Depth Bias|深度偏移
_OutlineDeleteMesh|Remove Zero Width Vertices|删除宽度为 0 的顶点
_TessStrength|Smoothing Strength|平滑强度
_TessEdge|Edge Threshold|边长阈值
_UseClippingCanceller|Distance Clipping Canceller|近距离裁剪消除
_Ramp|Shadow Ramp for Toon Standard Fallback|备用 Toon Standard 的阴影渐变
_lilShadowCasterBias|Shadow Caster Bias|投影偏移 (Shadow Caster Bias)
_FurNoiseMask|Fur Noise|毛发噪点
_FurMask|Fur Mask|毛发遮罩
_FurLengthMask|Length Mask|长度遮罩
_FurVectorTex|Vector Map|方向贴图
_FurVectorScale|Vector Strength|方向强度
_VertexColor2FurVector|Vertex Color to Vector|用顶点颜色作为方向
_FurAO|Ambient Occlusion|毛发根部变暗 (AO)
_FurLayerNum|Layer Count|层数
_FurRootOffset|Root Width|根部厚度
_FurCutoutLength|Length for Cutout|镂空部分长度
_FurTouchStrength|Touch Strength|触摸影响强度
_FurRimColor|Rim Color|边缘 颜色
_FurRimFresnelPower|Rim Fresnel Power|边缘 菲涅尔强度
_FurRimAntiLight|Rim Fades in Bright Light|边缘 亮处减弱
_RefractionStrength|Refraction Strength|折射强度
_RefractionFresnelPower|Refraction Fresnel Power|折射菲涅尔强度
_GemEnvContrast|Environment Contrast|环境反射对比度
_GemEnvColor|Environment Color|环境反射颜色
_GemParticleColor|Particle Color|粒子颜色
_PreColor|PrePass Color|预通道颜色
_PreCutoff|PrePass Cutoff|预通道裁剪阈值''')
for _i in range(1, 9):
    _named(f'''_IDMask{_i}|Hide Part {_i}|隐藏第 {_i} 部分
_IDMaskIndex{_i}|Part {_i} Start ID|第 {_i} 部分起始 ID
_IDMaskPrior{_i}|Part {_i} Previous State|第 {_i} 部分切换前的状态''')
for _v in range(4):
    for _u in range(4): _named(f'_UDIMDiscardRow{_v}_{_u}|Hide Tile U{_u} V{_v}|隐藏 U{_u} V{_v}')
for _n, _zh in ('2nd', '第二'), ('3rd', '第三'):
    _named(f'''_Color{_n}|{_n} Color|{_zh}主色 颜色
_Main{_n}Tex|{_n} Texture|{_zh}主色 贴图
_Main{_n}TexIsDecal|As Decal|作为贴花
_Main{_n}TexIsLeftOnly|Decal: Left Only|贴花 仅左侧
_Main{_n}TexIsRightOnly|Decal: Right Only|贴花 仅右侧
_Main{_n}TexShouldCopy|Decal: Copy to Other Side|贴花 复制到另一侧
_Main{_n}TexShouldFlipMirror|Decal: Flip Mirrored UV|贴花 翻转镜像侧
_Main{_n}TexShouldFlipCopy|Decal: Flip Copy|贴花 翻转复制侧
_Main{_n}DissolveMask|Dissolve Mask|溶解遮罩
_Main{_n}DissolveNoiseMask|Dissolve Noise|溶解噪点
_Main{_n}DissolveNoiseStrength|Dissolve Noise Strength|溶解噪点强度
_Main{_n}DissolveColor|Dissolve Edge Color|溶解边缘颜色''')
# render states repeat in Advanced, Outline Advanced, Fur Advanced and Pre
for _p in '', '_Outline', '_Fur', '_Pre':
    for _s, _z in ('', '基础光照'), ('FA', '附加光照'):
        _q = _p or '_'
        _t = 'ForwardAdd ' if _s else 'Forward '
        for _k, _en in ('SrcBlend', 'SrcBlend RGB'), ('DstBlend', 'DstBlend RGB'), ('SrcBlendAlpha', 'SrcBlend Alpha'), ('DstBlendAlpha', 'DstBlend Alpha'), ('BlendOp', 'BlendOp RGB'), ('BlendOpAlpha', 'BlendOp Alpha'):
            _named(f'{_q}{_k}{_s}|{_t}{_en}|{_z} {_en}')
    for _k, _en, _zh in (('Ref', 'Stencil Reference', '参考值'), ('ReadMask', 'Stencil Read Mask', '读取掩码'), ('WriteMask', 'Stencil Write Mask', '写入掩码'), ('Comp', 'Stencil Compare', '比较函数'),
                         ('Pass', 'Stencil Pass', '通过时'), ('Fail', 'Stencil Fail', '失败时'), ('ZFail', 'Stencil ZFail', '深度失败时')):
        _named(f'{_q}Stencil{_k}|{_en}|模板 {_zh}')
SYNC = HEADER | set('''_MainTexHSVG _MainGradationStrength _AlphaMaskMode _Main2ndTexDecalAnimation _Main3rdTexDecalAnimation _Main2ndDissolveParams _Main3rdDissolveParams
_MatCapCustomNormal _MatCap2ndCustomNormal _RimDirStrength _UsePOM _DistanceFade _AudioLinkAsLocal _DissolveParams _UseDither _OutlineTexHSVG _UseClippingCanceller _IDMaskIsBitmap'''.split())
SYNC |= {f'_IDMask{x}{i}' for x in ('', 'Prior') for i in range(1, 9)}

# Same as lilToon's inspector: parts without effect in a rendering mode are not shown. For build_plus.py's property_block()
def HIDE(shader, group, prop):  # shader: lilToon file name, group: lilToon comment header
    outline, gem, opaque = 'Outline' in NAMES[shader], shader == 'lts_gem', NAMES[shader].replace('Tessellation ', '').startswith('Opaque')
    if group in ('Outline', 'Outline Advanced'): return not outline
    if group == 'Tessellation': return 'tess' not in shader
    if group in ('Alpha Mask', 'Dissolve') and opaque: return True
    if prop in ('_UseDither', '_DitherTex', '_DitherMaxValue'): return 'cutout' not in shader
    if prop == '_Cutoff': return opaque or gem or 'ref' in shader
    if prop == '_AlphaBoostFA': return opaque or gem or 'cutout' in shader or 'ref' in shader
    if gem:
        if group in ('Main2nd', 'Main3rd', 'Alpha Mask', 'Backlight', 'Shadow', 'Rim Shade', 'Distance Fade'): return True
        if group == 'Reflection': return prop not in ('_Smoothness', '_SmoothnessTex', '_Reflectance') and not prop.startswith('_ReflectionCube')
    return False

# lilToon's own names that NAMED always replaces
_REPLACED = {w + x for w in ('SrcBlend', 'DstBlend', 'BlendOp') for x in (' RGB', ' Alpha')} | {'Comp', 'Pass', 'Fail', 'ZFail', 'Ref', 'ReadMask', 'WriteMask', '_IDMaskFrom'}
for _en, _zh in DRAWER_LABELS.items():
    if dict.get(ZH, _en) != _zh: ZH.add(_en, _zh)

def MISSING_ZH(used): return ZH.missing - set(used) - _REPLACED
