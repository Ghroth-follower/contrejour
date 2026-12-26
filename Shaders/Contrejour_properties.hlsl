SC_uint(_RenderingMode, 0, [NTRenderingMode], "Rendering Mode", "")
SC_Texture2D(_BaseTexture, "white", [SCMainTexture], "Base Texture", "")
SC_SamplerState(sampler_BaseTexture)
SC_float(_Cutoff, 0.5, [SCRange(-0.001,1.001)], "Cutoff", "")
SC_float(_NormalScale, 1, [SCCache][SCRange(-10,10)], "", "")
SC_Texture2D(_NormalMap, "bump", [], "Normal Map", "")
SC_Texture2D(_SharedMask, "white", [SCMask], "Shared Mask", "")
SC_Texture2DArray(_SharedGradients, "white", [SCGradients], "Shared Gradients", "")

SC_Box
SC_color(_OutlineColor, (0.6,0.45,0.55,1), [], "Outline Color", "")
SC_float(_OutlineWidth, 0.1, [], "Outline Width", "")
SC_BoxEnd

SC_Box
SC_color(_BacklightColor, (1,1,1,1), [], "Backlight Color", "")
SC_float(_BacklightStrength, 1, [SCRange(0,5)], "Backlight Strength", "")
SC_float(_BacklightWidth, 1, [SCRange(0,4)], "Backlight Width", "")
SC_float(_BacklightRange, 0.75, [], "Backlight Range", "")
SC_BoxEnd

SC_Box
SC_float(_LightMin, 0, [SCRange(0,1)], "Min Brightness", "")
SC_float(_LightMax, 1, [SCRange(0,5)], "Max Brightness", "")
SC_float(_CJShadowLightMin, 0.1, [SCRange(0,1)], "Min Brightness in Shadow", "")
SC_BoxEnd

SC_Foldout(Advanced)
SC_Box
SC_float(_BacklightSharpness, 1.5, [], "Backlight Sharpness", "")
SC_uint(_BacklightMaskChannel, 3, [SCMaskChannel], "Backlight Mask Channel", "")
SC_uint(_BacklightShadowless, 0, [SCToggle], "Backlight on Shadowless Lights", "")
SC_float(_CJBacklightThin, 0, [SCToggle], "Always Thin Backlight", "")
SC_float(_CJBacklightAlways, 0, [SCToggle], "Backlight from Every Angle (Experimental)", "")
SC_float(_CJBacklightFront, 0.5, [SCRange(0,1)], "Every Angle Front Brightness", "")
SC_BoxEnd

SC_Box
SC_float(_CJLightSpace, 0, [SCEnum(Follow World Light, 0, Fixed in World, 1, Follow Player, 2)], "Light Angle", "")
SC_float(_CJLightYaw, 0, [SCRange(-180,180)], "Light Direction", "")
SC_float(_CJLightPitch, 0, [SCRange(-180,180)], "Light Height", "")
SC_float4(_CJPlayerForward, (0,0,1,0), [HideInInspector], "", "")
SC_float4(_CJPlayerUp, (0,1,0,0), [HideInInspector], "", "")
SC_float(_CJShadowReceive, 1, [SCRange(0,1)], "Received Shadows", "")
SC_float(_NTShadowBias, 0.1, [], "Shadow Bias", "")
SC_BoxEnd

SC_Box
SC_float(_CJSaturation, 1, [SCRange(0,2)], "Saturation", "")
SC_float(_CJTemperature, 0, [SCRange(-1,1)], "Color Temperature", "")
SC_float(_CJMonochrome, 0, [SCRange(0,1)], "Monochrome Light", "")
SC_float(_CJUnlit, 0, [SCRange(0,1)], "Unlit", "")
SC_float(_CJEmissionScale, 1, [SCRange(0,2)], "Emission Strength", "")
SC_BoxEnd

SC_Box
SC_float(_Roughness, 0.5, [SCRange(0.002,1)], "Roughness", "")
SC_uint(_NormalMapWithRoughness, 0, [SCToggle], "Roughness in Normal Map", "")
SC_float(_OutlineZOffset, 0.0, [], "Outline Z Offset", "")
SC_uint(_OutlineFromVertexColor, 0, [SCToggle], "Outline from Vertex Color", "")
SC_Texture2D(_NTDitherTex, "black", [], "Dither", "")
SC_BoxEnd
SC_FoldoutEnd
