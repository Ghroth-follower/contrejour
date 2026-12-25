SC_Foldout(Emission __N__)
SC_uint(_Emission__N__Enable, 0, [SCInHeader][SCToggle][SCConstValue(1,pixel)], "", "")
SC_color(_Emission__N__Color, (1,1,1,1), [SCCache][HDR][SCHDR], "", "")
SC_Texture2D(_Emission__N__Texture, "white", [], "Texture", "")
SC_ScaleOffset(_Emission__N__Texture)
SC_uint(_Emission__N__UV, 0, [SCEnum(UV0, 0, UV1, 1, UV2, 2, UV3, 3)], "UV", "")
SC_float4(_Emission__N__Scroll, (0,0,0,0), [SCVector2], "Scroll Speed", "")
SC_float(_Emission__N__Strength, 1, [SCRange(0,10)], "Strength", "")
SC_float(_Emission__N__MultiplyAlbedo, 0, [SCRange(0,1)], "Multiply Albedo", "")
SC_float(_Emission__N__DarkOnly, 0, [SCRange(0,1)], "Glow in Dark Only", "")
SC_Box
SC_float(_Emission__N__Blink, 0, [SCRange(0,1)], "Blink", "")
SC_float(_Emission__N__BlinkSpeed, 3, [SCRange(0,30)], "Blink Speed", "")
SC_uint(_Emission__N__BlinkSharp, 0, [SCToggle], "Sharp Blink", "")
SC_BoxEnd
SC_Texture2D(_Emission__N__Mask, "white", [SCMask], "Own Mask", "")
SC_uint(_Emission__N__OwnMaskChannel, 0, [SCMaskChannel(_com_ghroth_contrejour_emission_Emission__N__Mask)], "Own Mask Channel", "")
SC_Foldout(SimpleFoldout)
SC_uint(_Emission__N__MaskChannel, 3, [SCInHeader][SCMaskChannel], "Shared Mask Channel", "")
SC_float4(_Emission__N__MaskRemap, (1,0,0,0), [SCRemap], "Remap", "")
SC_FoldoutEnd
SC_FoldoutEnd
