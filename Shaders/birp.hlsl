// Modified from NonToon 0.3.0 by lilxyzw. See LICENSE.
// Dimmer (see Editor/Dimmer). Neutral values return the input untouched.
half3 CJTemperatureTint(float t)
{
    if (t == 0) return 1;
    half3 tint = t > 0 ? lerp(half3(1,1,1), half3(1,0.78,0.52), t) : lerp(half3(1,1,1), half3(0.62,0.82,1), -t);
    return tint / dot(tint, half3(0.2126,0.7152,0.0722));
}

half3 CJSaturate(half3 color, float saturation)
{
    if (saturation == 1) return color;
    return max(lerp(dot(color, half3(0.2126,0.7152,0.0722)), color, saturation), 0);
}

// Direction that the light is forced to come from, zero while it only follows the world's light.
// _CJLightSpace: 0 = world's light, turned by the angles. 1 = angles in the world. 2 = angles seen from the player, 0 is the front.
float3 CJForcedLight()
{
    if (_CJLightSpace < 0.5) return 0;
    float2 yaw, pitch;
    sincos(radians(_CJLightYaw), yaw.x, yaw.y);
    sincos(clamp(radians(_CJLightPitch), -1.570796, 1.570796), pitch.x, pitch.y);
    float3 direction = float3(yaw.x * pitch.y, pitch.x, yaw.y * pitch.y);
    if (_CJLightSpace < 1.5) return direction;
    // The front and the top of the player in object space, set by the light menu because every mesh has its own axes
    float3 forward = normalize(mul((float3x3)unity_ObjectToWorld, _CJPlayerForward.xyz));
    float3 up = normalize(mul((float3x3)unity_ObjectToWorld, _CJPlayerUp.xyz));
    return normalize(cross(up, forward) * direction.x + up * direction.y + forward * direction.z);
}

// Rotation around the horizontal axis and then around the up axis. It moves the strongest light of the world
// to the forced direction, or by _CJLightPitch and _CJLightYaw. With the default values every direction stays as it is.
half3x3 CJLightRotation(float3 light, float3 forced)
{
    if (_CJLightSpace < 0.5 && _CJLightYaw == 0 && _CJLightPitch == 0) return half3x3(1,0,0, 0,1,0, 0,0,1);
    light += float3(0.001,0.002,0.001);
    float flatLength = length(light.xz);
    float2 h = flatLength > 0.01 * length(light) ? light.xz / flatLength : float2(0,1);
    float height = atan2(light.y, flatLength);
    float target = clamp(height + radians(_CJLightPitch), -1.570796, 1.570796);
    float2 turn;
    sincos(radians(_CJLightYaw), turn.x, turn.y);
    if (_CJLightSpace > 0.5)
    {
        float forcedFlat = length(forced.xz);
        float2 f = forcedFlat > 0.0001 ? forced.xz / forcedFlat : h;
        target = atan2(forced.y, forcedFlat);
        turn = float2(f.x * h.y - f.y * h.x, dot(f, h));
    }
    float s, c;
    sincos(target - height, s, c);
    // Around the horizontal axis (-h.y, 0, h.x)
    half3x3 pitch = half3x3(
        c + h.y * h.y * (1 - c), -h.x * s, -h.x * h.y * (1 - c),
        h.x * s, c, h.y * s,
        -h.x * h.y * (1 - c), -h.y * s, c + h.x * h.x * (1 - c));
    return mul(half3x3(turn.y,0,turn.x, 0,1,0, -turn.x,0,turn.y), pitch);
}
static half3x3 cjLightRotation = half3x3(1,0,0, 0,1,0, 0,0,1);
static half3 cjForcedLight = 0;

// Screen space contour. Only computed where a light can show it, and only once per pixel.
// One sample per pixel of its width is enough, so avatars in the distance need less than the 8 samples of NonToon.
static half cjScreenRim = -1;
half CJScreenRim(SCVertexData vertex)
{
    if (cjScreenRim >= 0) return cjScreenRim;
    half rim = 0;
    if (SCIsFrameDepthGenerated())
    {
        float random = frac(sin(dot(vertex.uvDepth.xy,float2(12.9898,78.233))) * 36203.4357);
        float2 normalVS = normalize(mul((float3x3)SC_W2V(), vertex.N)).xy * abs(SC_V2P()._m00_m11/vertex.positionRaw.w) * 0.02 * _BacklightWidth;
        float maxcount = clamp(ceil(length(normalVS * _ScreenParams.xy)), 1, 8);
        [loop]
        for (int count = 0; count < maxcount; count++)
        {
            float2 uv = vertex.uvDepth + normalVS * (count + random) / maxcount;
            float depth = SCGetFrameDepth(uv);
            rim += saturate((depth - vertex.positionRaw.w - 0.2) * 2) / maxcount;
        }
        rim = saturate(rim);
    }
    else
    {
        // Without a depth texture only the angle of the surface tells where the silhouette is.
        // Same band as above (4 cm at width 1) on a limb with a radius of 10 cm. Edges inside the silhouette stay lit.
        half facing = saturate(dot(vertex.N, vertex.V));
        half contour = saturate(1 - (1 - sqrt(1 - facing * facing)) / max(0.4 * _BacklightWidth, 0.001));
        rim = lerp(1, contour, _CJBacklightThin);
    }
    cjScreenRim = rim;
    return rim;
}

void SCCalculateEnvironmentLight(inout SCLightData lightSum, inout half3 env, inout SCShadingData sd, inout SCCustomData cd, SCVertexData vertex, half4 SHAr, half4 SHAg, half4 SHAb, half4 SHBr, half4 SHBg, half4 SHBb, half4 SHC)
{
    SHAr.xyz = mul(cjLightRotation, SHAr.xyz);
    SHAg.xyz = mul(cjLightRotation, SHAg.xyz);
    SHAb.xyz = mul(cjLightRotation, SHAb.xyz);

    half4 vB = vertex.Head.xyzz * vertex.Head.yzzx;
    // L0 L2 average
    half3 res = float3(SHAr.w,SHAg.w,SHAb.w);
    res += float3(SHBr.z, SHBg.z, SHBb.z) * 0.333333;
    // L1
    half3 l1;
    l1.r = dot(SHAr.rgb, vertex.Head);
    l1.g = dot(SHAg.rgb, vertex.Head);
    l1.b = dot(SHAb.rgb, vertex.Head);
    half3 envF = res + max(l1 * 0.666666, 0);
    half3 envB = res - l1 * 0.666666;
    #if defined(UNITY_COLORSPACE_GAMMA)
        envF = LinearToGammaSpace(envF);
        envB = LinearToGammaSpace(envB);
    #endif
    sd.L = lightSum.direction + SHAr.rgb * 0.333333 + SHAg.rgb * 0.333333 + SHAb.rgb * 0.333333;
    cd.rawL = normalize(sd.L + half3(0.001,0.002,0.001));
    if (_CJLightSpace > 0.5) sd.L = cd.rawL = cjForcedLight; // also where the world has no light direction at all
    sd.L = dot(sd.L,sd.L) == 0 ? 0 : normalize(sd.L);

    half NdotL = dot(sd.N,sd.L);
    half VdotL = dot(vertex.Head,sd.L);
    half fakerim = saturate((NdotL - VdotL - 0.5) * 2) * saturate(NdotL*3);
    if (fakerim > 0) fakerim *= fakerim * CJScreenRim(vertex);
    half3 edgeEnv = saturate(envB - envF) * fakerim * _BacklightStrength * _BacklightColor.rgb;
    env += envF + edgeEnv;
    cd.backlight += dot(edgeEnv, 0.333333) * 1.2;

    // Rampの影を乗算するので少し明るくしてバランスをとる
    env *= 1.2;
}

void SCCalculateLight(inout SCLightData lightSum, inout SCShadingData sd, inout SCCustomData cd, SCVertexData vertex, SCLightData light)
{
    #if !defined(UNITY_PASS_FORWARDADD)
    // The main light is always directional, its attenuation is nothing but shadows.
    // They still come from the original direction, so they fade out when the light is turned away from it (60 degrees).
    half3 turned = mul(cjLightRotation, light.direction);
    light.color = lerp(_LightColor0.rgb, light.color, _CJShadowReceive * saturate(1 - distance(turned, light.direction)));
    light.direction = turned;
    #endif

    __SC_PHASE_light__

    lightSum.direction += light.direction * dot(light.color, 0.333333);

    // 影なしDirectionalでは逆光時の処理をしない
    if (light.useShadow || light.type != 1 || _BacklightShadowless)
    {
        half factor = saturate(dot(light.direction,vertex.Head) * 1 + 0.25);
        half NdotL = dot(sd.N,light.direction);
        half NdotH = dot(sd.N,vertex.Head);
        half mix = (_BacklightRange-NdotH+NdotL)*_BacklightSharpness+0.5;
        #ifdef OUTLINE
        half rim = 0;
        #else
        half rim = saturate((mix - (factor*0.75+0.25))) * sd.mask[_BacklightMaskChannel];
        if (rim > 0) rim *= CJScreenRim(vertex);
        #endif

        // keep = NonToon's original result. Only the part restored on the edge is tinted and scaled,
        // so the default settings are identical to NonToon.
        half keep = saturate(factor + rim * rim);
        half3 edge = (keep - factor) * _BacklightStrength * _BacklightColor.rgb;
        half lum = dot(light.color, 0.333333);
        cd.backlight += lum * dot(edge, 0.333333);
        cd.dimmed += lum * (1 - keep) * saturate(0.5 - dot(light.direction,vertex.Head) * 2); // only when lit from behind
        light.color *= factor + edge;
    }

    lightSum.color += light.color;
}

#define VRCLV_MODULE_POINTLIGHT_NORMAL normalize(lerp(vertex.Head, sd.N_detail, CJScreenRim(vertex)))
#define VRCLV_MODULE_POINTLIGHT_SHADING 1
#include "Packages/jp.lilxyzw.shadercore/ShaderLibrary/birp_lighting.hlsl"

half4 frag(v2f i, bool isFront : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    SCPositionAndDirection camera = SCGetCameraData();
    SCPositionAndDirection head = SCGetHeadData();
    SCPositionAndDirection headBone = SCGetHeadBoneData();
    SCVertexData vertex = FromPixelInput(i, camera, head, headBone, SCTangentScale(), isFront);
    vertex.shadowOffset = _NTShadowBias * 0.5;

    // Custom Data
    SCCustomData cd = (SCCustomData)0;

    // Main Texture
    SCShadingData sd;
    sd.L = 0;
    sd.lightColor = 0;
    sd.shadow = 1;
    sd.add = 0;
    sd.postadd = 0;
    sd.uv = vertex.uv[0].xy;
    sd.albedoAlpha = SCSample(_BaseTexture, sampler_BaseTexture, sd.uv);
    sd.mask = SCSample(_SharedMask, sampler_BaseTexture, sd.uv);
    sd.roughness = _Roughness;
    sd.normalMapWithRoughness = _NormalMapWithRoughness;
    sd.N = SCUnpackNormalAndRoughness(SCSample(_NormalMap, sampler_BaseTexture, sd.uv), _NormalScale, sd.roughness, sd.normalMapWithRoughness);
    sd.N_detail = sd.N;
    sd.maskTexture = _SharedMask;
    sd.gradientsTexture = _SharedGradients;

    __SC_PHASE_base__

    sd.albedoAlpha = saturate(sd.albedoAlpha);
    sd.col = sd.albedoAlpha;

    sd.N = normalize(mul(sd.N, vertex.TBN));
    sd.N_detail = normalize(mul(sd.N_detail, vertex.TBN));
    sd.T = normalize(vertex.T - sd.N_detail * dot(sd.N_detail, vertex.T));
    sd.B = normalize(cross(sd.N_detail, sd.T) * vertex.crossDirection * SCTangentScale());

    sd.roughness = saturate(_NormalMapWithRoughness ? sd.roughness : _Roughness);

    half3 dx = ddx(sd.N);
    half3 dy = ddy(sd.N);
    half dxy = max(dot(dx,dx), dot(dy,dy));
    half roughnessGSAA = saturate(dxy / (dxy * 5 + 0.002) * 0.5);

    sd.roughness = max(sd.roughness, roughnessGSAA);

    SCLightData lightSum = (SCLightData)0;
    half3 env = 0;
    #if !defined(UNITY_PASS_FORWARDADD)
    cjForcedLight = CJForcedLight();
    cjLightRotation = CJLightRotation(_WorldSpaceLightPos0.xyz * dot(_LightColor0.rgb, 0.333333) + (unity_SHAr.xyz + unity_SHAg.xyz + unity_SHAb.xyz) * 0.333333, cjForcedLight);
    #endif
    SCCalculateAllLights(lightSum, env, sd, cd, vertex, i);

    sd.L = normalize(sd.L + vertex.Head * 1.5 + float3(0,1,0));

    half3 lightTotal = env + lightSum.color;
    #if !defined(UNITY_PASS_FORWARDADD)
    // The edge as if all light came from right behind, seen from the camera. The shader runs once for every viewer,
    // so everyone sees it from where they are. The front is dimmed, the edge would not stand out otherwise.
    half always = _CJBacklightAlways * saturate(_BacklightStrength);
    if (always > 0)
    {
        half3 edge = 0;
        #ifndef OUTLINE
        half alwaysRim = saturate((_BacklightRange - dot(sd.N, vertex.Head) * 2) * _BacklightSharpness + 0.25) * sd.mask[_BacklightMaskChannel];
        if (alwaysRim > 0) alwaysRim *= CJScreenRim(vertex);
        edge = (_LightColor0.rgb + env) * alwaysRim * alwaysRim * _BacklightStrength * _BacklightColor.rgb * always;
        #endif
        half dim = lerp(1, _CJBacklightFront, always);
        lightTotal = lightTotal * dim + edge;
        cd.backlight = cd.backlight * dim + dot(edge, 0.333333);
        cd.dimmed *= dim;
    }

    // Realtime shadows and light from behind, above or below can take the whole main light away.
    // Relative to that light, so that dark worlds stay dark, and without effect where other light is enough.
    lightTotal = max(lightTotal, _LightColor0.rgb * _CJShadowLightMin);
    #endif
    half lumTotal = max(dot(lightTotal, 0.333333), 0.0001);
    cd.backlight = saturate(cd.backlight / lumTotal);
    cd.dimmed = saturate(cd.dimmed / (lumTotal + cd.dimmed));

    sd.lightColor = clamp(lightTotal, 0, _LightMax);
    #if !defined(UNITY_PASS_FORWARDADD)
    sd.lightColor = max(sd.lightColor, _LightMin);
    #endif
    sd.lightColor = lerp(sd.lightColor, dot(sd.lightColor, 0.333333), _CJMonochrome);
    #if defined(UNITY_PASS_FORWARDADD)
    sd.lightColor = lerp(sd.lightColor, 0, _CJUnlit);
    #else
    sd.lightColor = lerp(sd.lightColor, 1, _CJUnlit);
    #endif
    sd.lightColor *= CJTemperatureTint(_CJTemperature);

    __SC_PHASE_modifylight__

    __SC_PHASE_shade__

    __SC_PHASE_reflection__

    __SC_PHASE_add__

    #ifdef NT_FUR
    sd.add += i.customV2f.furVector.z * pow(saturate(1-abs(dot(normalize(sd.N), vertex.V))), _FurRimFresnelPower) * lerp(1, saturate(1-sd.lightColor), _FurRimAntiLight) * _FurRimColor.rgb;
    #endif

    sd.col.rgb += sd.add;
    sd.col.rgb *= sd.lightColor;
    sd.col.rgb = CJSaturate(sd.col.rgb, _CJSaturation);
    sd.col.rgb += sd.postadd;

    __SC_PHASE_postpixel__

    #ifdef OUTLINE
    sd.col.rgb *= _OutlineColor.rgb;
    #endif

    #ifdef NT_FUR
    sd.col.a = saturate((SCSampleRepeat(_FurNoiseMask, sd.uv * _FurNoiseTiling).r - i.customV2f.furVector.z * abs(i.customV2f.furVector.z)) * 3);
    if (sd.col.a == 0) discard;
    #else
    if (_RenderingMode == 0)
    {
        sd.col.a = 1;
    }
    else if (_RenderingMode == 1)
    {
        if (_NTDitherTex[uint2(0,0)].a != 0)
        {
            clip(sd.col.a - (_NTDitherTex[uint2(i.pos.xy)%4].r * 255 + 1) / (15+2));
        }
        else
        {
            sd.col.a = saturate((sd.col.a - _Cutoff) / max(fwidth(sd.col.a), 0.0001) + 0.5);
            if (sd.col.a == 0) discard;
        }
    }
    else if (_RenderingMode == 2)
    {
        clip(sd.col.a - _Cutoff);
    }
    #endif

    UNITY_APPLY_FOG(i.fogCoord, sd.col);
    return sd.col;
}
