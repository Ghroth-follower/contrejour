#if !defined(OUTLINE)
if (_Enable && _Glitter__N__Enable)
{
    float3 lookDirection = normalize(lerp(head.forward, vertex.V, _Glitter__N__Parallax));
    float2 pos = CJGlitterPosition(vertex.uv[_Glitter__N__UV].xy, _Glitter__N__Tiling.xy);
    CJGlitterCell cell = CJFindGlitter(pos, _Glitter__N__SizeRandom);

    half twinkle = CJTwinkle(cell, lookDirection, _Glitter__N__Size, _Glitter__N__Speed, _Glitter__N__Sensitivity, _Glitter__N__Contrast, _Glitter__N__PostContrast);
    half3 glitterN = normalize(lerp(vertex.N, sd.N_detail, _Glitter__N__NormalStrength));
    half3 glitterH = normalize(lerp(vertex.Head, vertex.V, _Glitter__N__Parallax) + sd.L * _Glitter__N__LightFollow);
    twinkle *= lerp(1, saturate(dot(glitterN, glitterH)), _Glitter__N__AngleLimit);

    half4 glitter = SCSample(_Glitter__N__Texture, sampler_BaseTexture, sd.uv) * _Glitter__N__Color;
    glitter.rgb = lerp(glitter.rgb, glitter.rgb * sd.albedoAlpha.rgb, _Glitter__N__MultiplyAlbedo);
    glitter.rgb *= twinkle - twinkle * frac(cell.id * 278.436) * _Glitter__N__ColorRandom;
    if (_Glitter__N__UseShape)
    {
        half4 shape = CJGlitterShape(_Glitter__N__Shape, cell, pos, _Glitter__N__Size, _Glitter__N__SizeRandom, _Glitter__N__ShapeAtlas.xy, _Glitter__N__ShapeScale, _Glitter__N__ShapeRotate);
        glitter.rgb *= shape.rgb * shape.a;
    }

    half mask = SCRemap(sd.mask[_Glitter__N__MaskChannel], _Glitter__N__MaskRemap);
    mask *= SCSample(_Glitter__N__Mask, sampler_BaseTexture, sd.uv)[_Glitter__N__OwnMaskChannel];
    glitter.rgb *= glitter.a * _Glitter__N__Strength * mask * lerp(1, sd.shadow, _Glitter__N__ShadeMask);

    sd.add += glitter.rgb * _Glitter__N__Lighting;
    #if !defined(UNITY_PASS_FORWARDADD)
    sd.postadd += glitter.rgb * (1 - _Glitter__N__Lighting);
    #endif
}
#endif
