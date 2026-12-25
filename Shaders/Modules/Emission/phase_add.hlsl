// Base pass only. Otherwise every extra realtime light would add the emission again.
#if !defined(UNITY_PASS_FORWARDADD) && !defined(OUTLINE)
if (_Enable && _Emission__N__Enable)
{
    float2 emiUV = vertex.uv[_Emission__N__UV].xy * _Emission__N__Texture_ST.xy + _Emission__N__Texture_ST.zw;
    emiUV += frac(SCTime() * _Emission__N__Scroll.xy);
    half4 emi = SCSampleRepeat(_Emission__N__Texture, emiUV) * _Emission__N__Color;
    emi.rgb = lerp(emi.rgb, emi.rgb * sd.albedoAlpha.rgb, _Emission__N__MultiplyAlbedo);

    half mask = SCRemap(sd.mask[_Emission__N__MaskChannel], _Emission__N__MaskRemap);
    mask *= SCSample(_Emission__N__Mask, sampler_BaseTexture, sd.uv)[_Emission__N__OwnMaskChannel];

    half blink = sin(SCTime() * _Emission__N__BlinkSpeed) * 0.5 + 0.5;
    if (_Emission__N__BlinkSharp) blink = round(blink);
    half dark = saturate(1 - dot(sd.lightColor, 0.333333));

    // Keep every property followed by a symbol: Shader Core does not rename one at the end of a line
    half amount = emi.a * mask * _Emission__N__Strength;
    amount *= lerp(1, blink, _Emission__N__Blink);
    amount *= lerp(1, dark, _Emission__N__DarkOnly);
    #if defined(CONTREJOUR_BODY)
    amount *= _CJEmissionScale;
    #endif
    sd.postadd += emi.rgb * amount;
}
#endif
