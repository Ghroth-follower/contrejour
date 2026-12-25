// Ported from lilToon (lilGetShading), Copyright (c) 2020-2024 lilxyzw, MIT License. See THIRD_PARTY_NOTICES.md
// Changed: light is factored out because the shader body multiplies sd.lightColor later,
// and the layers yield to the backlight.
if (_Enable)
{
    half3 shadeL = sd.L;
    half edgeRelief = 0;
    half frontRelief = 0;
    #if defined(CONTREJOUR_BODY)
    shadeL = normalize(lerp(sd.L, cd.rawL, _LightDirectionBlend) + half3(0, 0.0001, 0));
    edgeRelief = saturate(cd.backlight * _BacklightRelief);
    frontRelief = saturate(cd.dimmed * _BacklitSoften);
    #endif

    half strengthMask = 1;
    half3 blurMask = 1;
    half3 ao = 1;
    if (_UseMasks)
    {
        strengthMask = SCSample(_StrengthMask, sampler_BaseTexture, sd.uv).r;
        blurMask = SCSample(_BlurMask, sampler_BaseTexture, sd.uv).rgb;
        ao = saturate(SCSample(_AOMap, sampler_BaseTexture, sd.uv).rgb * _AORemap.x + _AORemap.y);
    }

    // Half Lambert for each layer
    half3 ln;
    ln.x = saturate(dot(shadeL, lerp(vertex.N, sd.N_detail, _Shade1NormalStrength)) * 0.5 + 0.5);
    ln.y = saturate(dot(shadeL, lerp(vertex.N, sd.N_detail, _Shade2NormalStrength)) * 0.5 + 0.5);
    ln.z = saturate(dot(shadeL, lerp(vertex.N, sd.N_detail, _Shade3NormalStrength)) * 0.5 + 0.5);

    half aa = 1;
    if (_UseSDF)
    {
        // R: light from right, G: light from left, B: blend to normal based shade
        half4 sdfMap = SCSample(_SDFMap, sampler_BaseTexture, sd.uv);
        half sdf = dot(shadeL.xz, headBone.left.xz) < 0 ? sdfMap.g : sdfMap.r;
        half3 faceF = headBone.forward;
        half3 faceL = shadeL;
        faceF.y *= _SDFBlendVertical;
        faceL.y *= _SDFBlendVertical;
        faceF = dot(faceF, faceF) == 0 ? 0 : normalize(faceF);
        faceL = dot(faceL, faceL) == 0 ? 0 : normalize(faceL);
        ln = lerp(saturate(dot(faceL, faceF) * 0.5 + sdf * 0.5 + 0.25), ln, sdfMap.b);
        aa = 0;
    }

    ln *= ao;
    half border = CJTooning(ln.x, _Shade1Border, _Shade1Blur * blurMask.r, _BorderRange, aa);
    ln.x = CJTooning(ln.x, _Shade1Border, _Shade1Blur * blurMask.r, 0, aa);
    ln.y = CJTooning(ln.y, _Shade2Border, _Shade2Blur * blurMask.g, 0, aa);
    ln.z = CJTooning(ln.z, _Shade3Border, _Shade3Blur * blurMask.b, 0, aa);

    half backface = vertex.isFront ? 1 : 1 - _BackfaceShade;
    ln *= backface;
    border *= backface;

    // Rim light, hair specular, matcap and glitter read this
    sd.shadow *= lerp(ln.x, 1, edgeRelief);

    half4 tex1 = 0;
    half4 tex2 = 0;
    half4 tex3 = 0;
    if (_UseColorTextures)
    {
        tex1 = SCSample(_Shade1Texture, sampler_BaseTexture, sd.uv);
        tex2 = SCSample(_Shade2Texture, sampler_BaseTexture, sd.uv);
        tex3 = SCSample(_Shade3Texture, sampler_BaseTexture, sd.uv);
    }

    half3 lit = sd.col.rgb;
    half3 shade = lerp(lit, tex1.rgb, tex1.a) * _Shade1Color.rgb;
    shade = lerp(shade, lerp(lit, tex2.rgb, tex2.a) * _Shade2Color.rgb, (1 - ln.y) * _Shade2Color.a);
    shade = lerp(shade, lerp(lit, tex3.rgb, tex3.a) * _Shade3Color.rgb, (1 - ln.z) * _Shade3Color.a);
    shade = lerp(shade, shade * lit, _Contrast);
    shade = lerp(shade, lit, saturate(env * _EnvLift));
    shade = min(shade, lit);
    shade = lerp(shade, lit, border * _BorderColor.rgb);

    half amount = (1 - ln.x) * _Strength * strengthMask * (1 - edgeRelief) * (1 - frontRelief);
    sd.col.rgb = lerp(lit, shade, amount);
}
