SC_uint(_Enable, 0, [SCInHeader][SCToggle][SCConstValue(1,pixel)], "", "")
SC_float(_Strength, 1, [SCRange(0,1)], "Strength", "")

SC_Box
SC_color(_Shade1Color, (0.82,0.76,0.85,1), [], "Shade 1 Color", "")
SC_float(_Shade1Border, 0.5, [SCRange(0,1)], "Border", "")
SC_float(_Shade1Blur, 0.1, [SCRange(0,1)], "Blur", "")
SC_BoxEnd

SC_Box
SC_color(_Shade2Color, (0.68,0.66,0.79,1), [], "Shade 2 Color", "")
SC_float(_Shade2Border, 0.15, [SCRange(0,1)], "Border", "")
SC_float(_Shade2Blur, 0.1, [SCRange(0,1)], "Blur", "")
SC_BoxEnd

SC_Box
SC_color(_Shade3Color, (0,0,0,0), [], "Shade 3 Color", "")
SC_float(_Shade3Border, 0.25, [SCRange(0,1)], "Border", "")
SC_float(_Shade3Blur, 0.1, [SCRange(0,1)], "Blur", "")
SC_BoxEnd

SC_Box
SC_color(_BorderColor, (1,0.1,0,1), [], "Border Color", "")
SC_float(_BorderRange, 0.08, [SCRange(0,1)], "Border Range", "")
SC_BoxEnd

SC_Foldout(Color Textures)
SC_uint(_UseColorTextures, 0, [SCInHeader][SCToggle][SCConstValue(1,pixel)], "", "")
SC_Texture2D(_Shade1Texture, "black", [], "Shade 1 Texture", "")
SC_Texture2D(_Shade2Texture, "black", [], "Shade 2 Texture", "")
SC_Texture2D(_Shade3Texture, "black", [], "Shade 3 Texture", "")
SC_FoldoutEnd

SC_Foldout(Masks and AO)
SC_uint(_UseMasks, 0, [SCInHeader][SCToggle][SCConstValue(1,pixel)], "", "")
SC_Texture2D(_StrengthMask, "white", [SCMask], "Strength Mask R", "")
SC_Texture2D(_BlurMask, "white", [SCMask], "Blur Mask RGB", "")
SC_Texture2D(_AOMap, "white", [SCMask], "AO Map RGB", "")
SC_float4(_AORemap, (1,0,0,0), [SCRemap], "AO Remap", "")
SC_FoldoutEnd

SC_Foldout(Face SDF)
SC_uint(_UseSDF, 0, [SCInHeader][SCToggle][SCConstValue(1,pixel)], "", "")
SC_Texture2D(_SDFMap, "white", [], "SDF Map", "")
SC_float(_SDFBlendVertical, 0, [SCRange(0,1)], "Blend Vertical Light", "")
SC_FoldoutEnd

SC_Foldout(Advanced)
SC_Box
SC_float(_Contrast, 0, [SCRange(0,1)], "Contrast", "")
SC_float(_EnvLift, 0, [SCRange(0,1)], "Environment Lift", "")
SC_float(_BackfaceShade, 0, [SCRange(0,1)], "Backface Shade", "")
SC_BoxEnd

SC_Box
SC_float(_LightDirectionBlend, 0, [SCRange(0,1)], "lilToon Light Direction", "")
SC_float(_BacklightRelief, 1, [SCRange(0,1)], "Fade at Backlit Edges", "")
SC_float(_BacklitSoften, 0.5, [SCRange(0,1)], "Fade against the Light", "")
SC_BoxEnd

SC_Box
SC_float(_Shade1NormalStrength, 1, [SCRange(0,1)], "Shade 1 Normal Strength", "")
SC_float(_Shade2NormalStrength, 1, [SCRange(0,1)], "Shade 2 Normal Strength", "")
SC_float(_Shade3NormalStrength, 1, [SCRange(0,1)], "Shade 3 Normal Strength", "")
SC_BoxEnd
SC_FoldoutEnd
