// Ported from lilToon (lilTooningScale), Copyright (c) 2020-2024 lilxyzw, MIT License. See THIRD_PARTY_NOTICES.md
float CJTooning(float value, float border, float blur, float range, float aa)
{
    float borderMin = saturate(border - blur * 0.5 - range);
    float borderMax = saturate(border + blur * 0.5);
    return saturate((value - borderMin) / clamp(borderMax - borderMin + fwidth(value) * aa, 0.0001, 1.0));
}
