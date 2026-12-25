// Runs Shader Core modules (extra matcap / emission / glitter slots, NonToon modules) on top of lilToon's result.
// Phases: light, shade, reflection, add
#define CONTREJOUR_BODY 1
#define CONTREJOUR_PLUS 1
#define sampler_BaseTexture sampler_MainTex
#define _BaseTexture _MainTex
#include "Packages/jp.lilxyzw.shadercore/ShaderLibrary/structs.hlsl"

uniform Texture2DArray _SharedGradients;

__SC_BIRP_properties__

struct SCCustomData
{
    half screenrim;
    half3 rawL;
    half backlight;
    half dimmed;
};

float4 SCSample(Texture2D tex, SamplerState smp, float2 uv) { return tex.Sample(smp, uv); }
float4 SCSampleRepeat(Texture2D tex, float2 uv) { return tex.Sample(lil_sampler_linear_repeat, uv); }
float4 SCSampleClamp(Texture2D tex, float2 uv) { return tex.Sample(lil_sampler_linear_clamp, uv); }
float4 SCSample(Texture2DArray tex, SamplerState smp, float2 uv, float index) { return tex.Sample(smp, float3(uv, index)); }
float4 SCSampleRepeat(Texture2DArray tex, float2 uv, float index) { return tex.Sample(lil_sampler_linear_repeat, float3(uv, index)); }
float4 SCSampleClamp(Texture2DArray tex, float2 uv, float index) { return tex.Sample(lil_sampler_linear_clamp, float3(uv, index)); }
half SCRemap(half a, half4 remap) { return saturate(a * remap.x + remap.y); }
float SCTime() { return _Time.y; }
float SCTime_Div20() { return _Time.x; }
bool SCIsPerspective() { return unity_OrthoParams.w == 0; }
bool SCIsVR() { return abs(UNITY_MATRIX_P._m02) > 0.000001; }
bool SCIsGamma()
{
    #if defined(UNITY_COLORSPACE_GAMMA)
        return true;
    #else
        return false;
    #endif
}

SCPositionAndDirection CJBasis(float3 position, float3 right, float3 up, float3 forward)
{
    SCPositionAndDirection p;
    p.position = position;
    p.right = right;
    p.left = -right;
    p.up = up;
    p.down = -up;
    p.forward = forward;
    p.back = -forward;
    return p;
}

__SC_INCLUDES__

void CJModules(inout lilFragData fd)
{
    float3 headPosition = lilHeadDirection(fd.positionWS) + fd.positionWS;
    SCPositionAndDirection camera = CJBasis(_WorldSpaceCameraPos.xyz, LIL_MATRIX_V._m00_m01_m02, LIL_MATRIX_V._m10_m11_m12, LIL_MATRIX_V._m20_m21_m22);
    SCPositionAndDirection head = camera;
    head.position = headPosition;
    SCPositionAndDirection headBone = CJBasis(LIL_MATRIX_M._m03_m13_m23, LIL_MATRIX_M._m00_m10_m20, LIL_MATRIX_M._m01_m11_m21, LIL_MATRIX_M._m02_m12_m22);

    SCVertexData vertex = (SCVertexData)0;
    vertex.uv[0].xy = fd.uv0;
    vertex.uv[1].xy = fd.uv1;
    vertex.uv[2].xy = fd.uv2;
    vertex.uv[3].xy = fd.uv3;
    vertex.position = fd.positionWS;
    vertex.N = fd.origN;
    vertex.T = normalize(fd.TBN[0]);
    vertex.B = normalize(fd.TBN[1]);
    vertex.TBN = half3x3(vertex.T, vertex.B, vertex.N);
    vertex.crossDirection = fd.isRightHand ? 1 : -1;
    vertex.V = fd.V;
    vertex.Head = CJHeadDirection(fd.positionWS);
    vertex.cameraDepth = length(camera.position - fd.positionWS);
    vertex.headDepth = length(headPosition - fd.positionWS);
    vertex.isFront = fd.facing > 0;
    vertex.positionRaw = fd.positionCS;
    vertex.uvColor = fd.uvScn;
    vertex.uvDepth = fd.uvScn;

    SCCustomData cd = (SCCustomData)0;
    cd.screenrim = 1;
    cd.rawL = fd.L;
    cd.backlight = cjBacklight;
    cd.dimmed = cjDimmed;

    SCShadingData sd;
    sd.add = 0;
    sd.postadd = 0;
    sd.normalMapWithRoughness = false;
    sd.albedoAlpha = float4(fd.albedo, fd.col.a);
    sd.col = fd.col;
    sd.mask = LIL_SAMPLE_2D(_SharedMask, sampler_MainTex, fd.uvMain);
    sd.uv = fd.uvMain;
    sd.N = fd.N;
    sd.N_detail = fd.N;
    sd.T = normalize(vertex.T - sd.N * dot(sd.N, vertex.T));
    sd.B = normalize(cross(sd.N, sd.T) * vertex.crossDirection);
    sd.L = normalize(fd.L + vertex.Head * 1.5 + float3(0,1,0));
    sd.lightColor = fd.lightColor;
    sd.shadow = fd.shadowmix;
    sd.roughness = 0.5;
    sd.maskTexture = _SharedMask;
    sd.gradientsTexture = _SharedGradients;

    {
        SCLightData light = (SCLightData)0;
        #if defined(LIL_PASS_FORWARDADD)
            light.direction = lilGetLightDirection(fd.positionWS);
            light.type = 2;
        #else
            light.direction = LIL_MAINLIGHT_DIRECTION;
            light.type = 1;
        #endif
        light.color = LIL_MAINLIGHT_COLOR * CJAttenuation(fd);

        __SC_PHASE_light__
    }

    __SC_PHASE_shade__

    __SC_PHASE_reflection__

    __SC_PHASE_add__

    float opacity = 1;
    #if LIL_RENDER == 2 && !defined(LIL_REFRACTION)
        opacity = fd.col.a;
    #endif
    fd.col.rgb = sd.col.rgb + sd.add * fd.lightColor * opacity;
    cjPostAdd = sd.postadd * opacity;
}

#define BEFORE_GLITTER CJModules(fd);
