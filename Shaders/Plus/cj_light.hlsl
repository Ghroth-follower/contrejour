// Contrejour lighting for the lilToon based shaders.
// NonToon light model by lilxyzw (zlib), see birp.hlsl one folder up for the original flow.
// Careful: Shader Core's minifier removes spaces around brackets, so "#define X (..)" must not be used here.

uniform float _CJStyle;               // 0: Contrejour, 1: lilToon
uniform float _CJShade;               // use lilToon's shade in Contrejour style
uniform float _CJLilBacklight;        // use lilToon's backlight in Contrejour style
uniform float4 _CJBacklightColor;
uniform float _CJBacklightStrength;
uniform float _CJBacklightSharpness;
uniform float _CJBacklightRange;
uniform float _CJBacklightWidth;
uniform float _CJBacklightShadowless;
uniform uint _CJBacklightMaskChannel;
uniform float _CJBacklightRelief;
uniform float _CJBacklitSoften;
uniform float _CJShadowLightMin;
uniform float _CJShadowReceive;
uniform float _CJLightSpace;
uniform float4 _CJPlayerForward;
uniform float4 _CJPlayerUp;
uniform float _CJBacklightThin;
uniform float _CJBacklightAlways;
uniform float _CJBacklightFront;
uniform float _CJLightYaw;
uniform float _CJLightPitch;
uniform Texture2D _SharedMask;

// Dimmer, neutral by default. lilToon's own _LightMinLimit, _LightMaxLimit, _MonochromeLighting and _AsUnlit do the rest.
uniform float _CJSaturation;
uniform float _CJTemperature;
uniform float _CJEmissionScale;

static float cjBacklight = 0; // share of the final light that comes from the backlit edge
static float cjDimmed = 0;    // share of light that was taken away from the front
static float3 cjPostAdd = 0;  // emission of the module slots
static bool cjFinished = false;

// Same functions as in birp.hlsl one folder up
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
    float3 forward = normalize(mul((float3x3)LIL_MATRIX_M, _CJPlayerForward.xyz));
    float3 up = normalize(mul((float3x3)LIL_MATRIX_M, _CJPlayerUp.xyz));
    return normalize(cross(up, forward) * direction.x + up * direction.y + forward * direction.z);
}

// Rotation around the horizontal axis and then around the up axis. It moves the strongest light of the world
// to the forced direction, or by _CJLightPitch and _CJLightYaw. With the default values every direction stays as it is.
float3x3 CJLightRotation(float3 light, float3 forced)
{
    if (_CJLightSpace < 0.5 && _CJLightYaw == 0 && _CJLightPitch == 0) return float3x3(1,0,0, 0,1,0, 0,0,1);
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
    float3x3 pitch = float3x3(
        c + h.y * h.y * (1 - c), -h.x * s, -h.x * h.y * (1 - c),
        h.x * s, c, h.y * s,
        -h.x * h.y * (1 - c), -h.y * s, c + h.x * h.x * (1 - c));
    return mul(float3x3(turn.y,0,turn.x, 0,1,0, -turn.x,0,turn.y), pitch);
}
static float3x3 cjLightRotation = float3x3(1,0,0, 0,1,0, 0,0,1);

// Runs before anything reads the light direction. fd.origL stays as it is, lilToon fades its received shadow with the distance to it.
void CJRotateLight(inout lilFragData fd)
{
    #if !defined(LIL_PASS_FORWARDADD)
        if (_CJLightSpace > 0.5 || _CJLightYaw != 0 || _CJLightPitch != 0)
        {
            float3 forced = CJForcedLight();
            cjLightRotation = CJLightRotation(LIL_MAINLIGHT_DIRECTION * dot(LIL_MAINLIGHT_COLOR, 0.333333) + (unity_SHAr.xyz + unity_SHAg.xyz + unity_SHAb.xyz) * 0.333333, forced);
            fd.L = mul(cjLightRotation, fd.L);
            if (_CJLightSpace > 0.5) fd.L = forced; // also where the world has no light direction at all
            fd.vl = dot(fd.V, fd.L);
            fd.hl = dot(fd.headV, fd.L);
        }
    #endif
}

// lilToon keeps its values, Contrejour style only decides whether they are used.
// lilToon declares the uniforms of a feature only when the feature is compiled in.
#if defined(LIL_FEATURE_SHADOW)
    bool CJUseShadow() { return _UseShadow && (_CJStyle > 0.5 || _CJShade > 0.5); }
    #define _UseShadow CJUseShadow()
#endif
#if defined(LIL_FEATURE_BACKLIGHT)
    bool CJUseBacklight() { return _UseBacklight && (_CJStyle > 0.5 || _CJLilBacklight > 0.5); }
    #define _UseBacklight CJUseBacklight()
#endif

// Up to 1 the scale fades the emission out in every blend mode, above 1 it brightens the color
float4 CJEmissionScale() { return float2(max(_CJEmissionScale, 1), saturate(_CJEmissionScale)).xxxy; }
#if defined(LIL_FEATURE_EMISSION_1ST)
    float4 CJEmissionColor() { return _EmissionColor * CJEmissionScale(); }
    #define _EmissionColor CJEmissionColor()
#endif
#if defined(LIL_FEATURE_EMISSION_2ND)
    float4 CJEmission2ndColor() { return _Emission2ndColor * CJEmissionScale(); }
    #define _Emission2ndColor CJEmission2ndColor()
#endif

#if defined(CJ_SCREEN_SHADOW)
    // Fur: lilToon compiles it without realtime shadows, Contrejour style needs them to match the body
    UNITY_DECLARE_SCREENSPACE_SHADOWMAP(_ShadowMapTexture);
#endif

float CJAttenuation(lilFragData fd)
{
    #if defined(LIL_PASS_FORWARDADD)
        return fd.attenuation;
    #elif defined(CJ_SCREEN_SHADOW)
        float4 shadowCoord = ComputeScreenPos(mul(UNITY_MATRIX_VP, float4(fd.positionWS, 1)));
        return UNITY_SAMPLE_SCREEN_SHADOW(_ShadowMapTexture, shadowCoord);
    #elif defined(SHADOWS_SCREEN) && !defined(UNITY_NO_SCREENSPACE_SHADOWS)
        float4 shadowCoord = ComputeScreenPos(mul(UNITY_MATRIX_VP, float4(fd.positionWS, 1)));
        return unitySampleShadow(shadowCoord);
    #else
        return 1;
    #endif
}

// Direction and color of the light of this pass
void CJPassLight(lilFragData fd, out float3 direction, out float3 color)
{
    float attenuation = CJAttenuation(fd);
    #if defined(LIL_PASS_FORWARDADD)
        direction = lilGetLightDirection(fd.positionWS);
    #else
        direction = mul(cjLightRotation, LIL_MAINLIGHT_DIRECTION);
        attenuation = lerp(1, attenuation, _CJShadowReceive * saturate(1 - distance(direction, LIL_MAINLIGHT_DIRECTION))); // see birp.hlsl
    #endif
    color = LIL_MAINLIGHT_COLOR * attenuation;
}

float3 CJVertexLighting(float3 positionWS)
{
    float3 sum = 0;
    #if defined(VERTEXLIGHT_ON) && !defined(LIL_PASS_FORWARDADD)
    float4 toLightX = unity_4LightPosX0 - positionWS.x;
    float4 toLightY = unity_4LightPosY0 - positionWS.y;
    float4 toLightZ = unity_4LightPosZ0 - positionWS.z;
    float4 lengthSq = toLightX * toLightX + 0.000001;
    lengthSq += toLightY * toLightY;
    lengthSq += toLightZ * toLightZ;
    float4 atten = saturate(saturate((25.0 - lengthSq * unity_4LightAtten0) * 0.111375) / (0.987725 + lengthSq * unity_4LightAtten0));
    [unroll]
    for (int i = 0; i < 4; i++) sum += unity_LightColor[i].rgb * atten[i];
    #endif
    return sum;
}

float3 CJHeadDirection(float3 positionWS)
{
    float3 forward = LIL_MATRIX_V._m20_m21_m22;
    if (LIL_MATRIX_P._m33 != 0.0) return forward;
    float3 head = lilHeadDirection(positionWS);
    return normalize(head + forward * max(dot(-head, forward) * 2 + 0.25, 0));
}

// Outer contour from the depth texture. 1 when the world provides no depth texture, same as NonToon,
// or an estimate from the angle of the surface, see birp.hlsl one folder up. Also called only where a light can show it.
static float cjScreenRim = -1;
float CJScreenRim(lilFragData fd)
{
    if (cjScreenRim >= 0) return cjScreenRim;
    float rim = 1;
    if (LIL_ENABLED_DEPTH_TEX)
    {
        rim = 0;
        float random = frac(sin(dot(fd.positionCS.xy / _ScreenParams.xy, float2(12.9898,78.233))) * 36203.4357);
        float2 offset = normalize(mul((float3x3)LIL_MATRIX_V, fd.origN)).xy * abs(LIL_MATRIX_P._m00_m11 / fd.positionCS.w) * 0.02 * _CJBacklightWidth;
        offset *= _ScreenParams.xy;
        if (_ProjectionParams.x > 0) offset.y = -offset.y;
        float samples = clamp(ceil(length(offset)), 1, 8);
        [loop]
        for (int i = 0; i < samples; i++)
        {
            float2 pixel = clamp(fd.positionCS.xy + offset * (i + random) / samples, 0, _ScreenParams.xy - 1);
            float depth = lilLinearEyeDepth(LIL_GET_DEPTH_TEX_CS(pixel).r, pixel);
            rim += saturate((depth - fd.positionCS.w - 0.2) * 2) / samples;
        }
        rim = saturate(rim);
    }
    else if (_CJBacklightThin > 0)
    {
        float facing = saturate(dot(normalize(fd.origN), normalize(lilViewDirection(fd.positionWS))));
        float contour = saturate(1 - (1 - sqrt(1 - facing * facing)) / max(0.4 * _CJBacklightWidth, 0.001));
        rim = lerp(1, contour, _CJBacklightThin);
    }
    cjScreenRim = rim;
    return rim;
}

void CJApplyLight(inout lilFragData fd)
{
    if (_CJStyle < 0.5)
    {
        float3 head = CJHeadDirection(fd.positionWS);

        #if !defined(LIL_OUTLINE)
            float mask = LIL_SAMPLE_2D(_SharedMask, sampler_MainTex, fd.uvMain)[_CJBacklightMaskChannel];
        #endif

        // Main light
        float3 direction, color;
        CJPassLight(fd, direction, color);
        float3 directionSum = direction * dot(color, 0.333333);

        bool cast = true;
        #if !defined(SHADOWS_SCREEN) && !defined(CJ_SCREEN_SHADOW) && !defined(SHADOWS_DEPTH) && !defined(SHADOWS_CUBE) && !defined(POINT) && !defined(POINT_COOKIE) && !defined(SPOT)
            cast = _CJBacklightShadowless > 0.5;
        #endif
        if (cast)
        {
            float factor = saturate(dot(direction, head) + 0.25);
            float mix = (_CJBacklightRange - dot(fd.N, head) + dot(fd.N, direction)) * _CJBacklightSharpness + 0.5;
            #if defined(LIL_OUTLINE)
                float rim = 0;
            #else
                float rim = saturate(mix - (factor * 0.75 + 0.25)) * mask;
                if (rim > 0) rim *= CJScreenRim(fd);
            #endif
            float keep = saturate(factor + rim * rim);
            float3 edge = (keep - factor) * _CJBacklightStrength * _CJBacklightColor.rgb;
            float lum = dot(color, 0.333333);
            cjBacklight += lum * dot(edge, 0.333333);
            cjDimmed += lum * (1 - keep) * saturate(0.5 - dot(direction, head) * 2);
            color *= factor + edge;
        }

        // Environment light
        float3 env = 0;
        #if !defined(LIL_PASS_FORWARDADD)
            InitializeSH(fd.positionWS); // also reads VRC Light Volumes
            float3 res = float3(olSHAr.w, olSHAg.w, olSHAb.w) + float3(olSHBr.z, olSHBg.z, olSHBb.z) * 0.333333;
            float3 shR = mul(cjLightRotation, olSHAr.xyz), shG = mul(cjLightRotation, olSHAg.xyz), shB = mul(cjLightRotation, olSHAb.xyz);
            float3 l1 = float3(dot(shR, head), dot(shG, head), dot(shB, head));
            float3 envF = res + max(l1 * 0.666666, 0);
            float3 envB = res - l1 * 0.666666;
            #if defined(UNITY_COLORSPACE_GAMMA)
                envF = LinearToGammaSpace(envF);
                envB = LinearToGammaSpace(envB);
            #endif
            directionSum += (shR + shG + shB) * 0.333333;
            float3 envL = dot(directionSum, directionSum) == 0 ? 0 : normalize(directionSum);
            float NdotL = dot(fd.N, envL);
            float fakerim = saturate((NdotL - dot(head, envL) - 0.5) * 2) * saturate(NdotL * 3);
            #if defined(LIL_OUTLINE)
                fakerim = 0;
            #else
                if (fakerim > 0) fakerim *= fakerim * CJScreenRim(fd);
            #endif
            float3 edgeEnv = saturate(envB - envF) * fakerim * _CJBacklightStrength * _CJBacklightColor.rgb;
            cjBacklight += dot(edgeEnv, 0.333333) * 1.2;
            env = (CJVertexLighting(fd.positionWS) + envF + edgeEnv) * 1.2;
        #endif

        float3 total = env + color;
        #if !defined(LIL_PASS_FORWARDADD)
            // Backlight from every angle, see birp.hlsl
            float always = _CJBacklightAlways * saturate(_CJBacklightStrength);
            if (always > 0)
            {
                float3 edge = 0;
                #if !defined(LIL_OUTLINE)
                    float alwaysRim = saturate((_CJBacklightRange - dot(fd.N, head) * 2) * _CJBacklightSharpness + 0.25) * mask;
                    if (alwaysRim > 0) alwaysRim *= CJScreenRim(fd);
                    edge = (LIL_MAINLIGHT_COLOR + env) * alwaysRim * alwaysRim * _CJBacklightStrength * _CJBacklightColor.rgb * always;
                #endif
                float dim = lerp(1, _CJBacklightFront, always);
                total = total * dim + edge;
                cjBacklight = cjBacklight * dim + dot(edge, 0.333333);
                cjDimmed *= dim;
            }
            total = max(total, LIL_MAINLIGHT_COLOR * _CJShadowLightMin); // see birp.hlsl
        #endif
        float lumTotal = max(dot(total, 0.333333), 0.0001);
        cjBacklight = saturate(cjBacklight / lumTotal);
        cjDimmed = saturate(cjDimmed / (lumTotal + cjDimmed));

        #if defined(LIL_PASS_FORWARDADD)
            total = min(total, _LightMaxLimit);
            total = lerp(total, lilGray(total), _MonochromeLighting);
            total = lerp(total, 0.0, _AsUnlit);
        #else
            LIL_CORRECT_LIGHTCOLOR_VS(total);
        #endif

        fd.lightColor = total;
        fd.addLightColor = 0; // vertex lights are already part of the sum
        fd.invLighting = saturate((1.0 - total) * sqrt(total));
    }

    if (_CJTemperature != 0)
    {
        float3 tint = CJTemperatureTint(_CJTemperature);
        fd.lightColor *= tint;
        fd.addLightColor *= tint;
    }
}

// Once per pixel, after everything that is lit and before emission
void CJFinish(inout lilFragData fd)
{
    if (cjFinished) return;
    cjFinished = true;
    if (_CJSaturation != 1) fd.col.rgb = CJSaturate(fd.col.rgb, _CJSaturation);
    fd.col.rgb += cjPostAdd;
}

// Keeps the shade from covering the backlit edge
void CJAfterShading(inout lilFragData fd)
{
    if (_CJStyle < 0.5 && _CJShade > 0.5)
    {
        float relief = max(saturate(cjBacklight * _CJBacklightRelief), saturate(cjDimmed * _CJBacklitSoften));
        fd.col.rgb = lerp(fd.col.rgb, fd.albedo * fd.lightColor, relief);
    }
}

#define BEFORE_MAIN CJRotateLight(fd);
#define BEFORE_OUTLINE_COLOR CJRotateLight(fd); CJApplyLight(fd);
#define BEFORE_SHADOW CJApplyLight(fd);
#define OVERRIDE_SHADOW lilGetShading(fd LIL_SAMP_IN(sampler_MainTex)); CJAfterShading(fd);
#if defined(LIL_GEM)
    #define BEFORE_ANISOTROPY CJApplyLight(fd);
#endif
#define BEFORE_EMISSION_1ST CJFinish(fd);
#define BEFORE_DISTANCE_FADE CJFinish(fd);
