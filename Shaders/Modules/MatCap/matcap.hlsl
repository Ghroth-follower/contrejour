if (_Enable && _MatCap__N__Enable)
{
    // Same view space as NonToon's MatCaps module
    half3 viewN = vertex.Head;
    half3 viewB = normalize(half3(0,1,0) - viewN * viewN.y * 0.9);
    half3 viewT = cross(viewN, viewB);
    half3 matN = normalize(lerp(vertex.N, lerp(sd.N, sd.N_detail, _MatCap__N__Detail), _MatCap__N__NormalStrength));
    half2 matUV = half2(dot(viewT, matN), dot(viewB, matN)) * 0.5 + 0.5;

    half4 mat = SCSampleClamp(_MatCap__N__Texture, matUV) * _MatCap__N__Color;
    mat.rgb = lerp(mat.rgb, mat.rgb * sd.albedoAlpha.rgb, _MatCap__N__MultiplyAlbedo);

    half mask = SCRemap(sd.mask[_MatCap__N__MaskChannel], _MatCap__N__MaskRemap);
    mask *= SCSample(_MatCap__N__Mask, sampler_BaseTexture, sd.uv)[_MatCap__N__OwnMaskChannel];
    half amount = saturate(mat.a) * _MatCap__N__Strength * mask * lerp(1, sd.shadow, _MatCap__N__ShadeMask);

    // result = base * keep + gain
    half3 keep = 1;
    half3 gain = mat.rgb * amount;
    if (_MatCap__N__BlendMode == 0) keep = 1 - amount;
    if (_MatCap__N__BlendMode == 2) keep = 1 - saturate(mat.rgb) * amount;
    if (_MatCap__N__BlendMode == 3)
    {
        keep = lerp(1, mat.rgb, amount);
        gain = 0;
    }

    #if defined(CONTREJOUR_PLUS)
    // The colour is already lit there, sd.add is lit afterwards
    sd.col.rgb *= keep;
    sd.add = sd.add * keep + gain * _MatCap__N__Lighting;
    #else
    sd.col.rgb = sd.col.rgb * keep + gain * _MatCap__N__Lighting;
    #endif
    #if !defined(UNITY_PASS_FORWARDADD)
    sd.postadd += gain * (1 - _MatCap__N__Lighting);
    #endif
}
