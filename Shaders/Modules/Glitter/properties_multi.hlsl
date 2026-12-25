SC_Foldout(Glitter __N__)
SC_uint(_Glitter__N__Enable, 0, [SCInHeader][SCToggle][SCConstValue(1,pixel)], "", "")
SC_color(_Glitter__N__Color, (1,1,1,1), [SCCache][HDR][SCHDR], "", "")
SC_Texture2D(_Glitter__N__Texture, "white", [], "Color Texture", "")
SC_float(_Glitter__N__Strength, 1, [SCRange(0,10)], "Strength", "")
SC_float(_Glitter__N__MultiplyAlbedo, 0, [SCRange(0,1)], "Multiply Albedo", "")
SC_float(_Glitter__N__Lighting, 1, [SCRange(0,1)], "Receive Lighting", "")
SC_float(_Glitter__N__ShadeMask, 0, [SCRange(0,1)], "Hide in Shade", "")
SC_Box
SC_uint(_Glitter__N__UV, 0, [SCEnum(UV0, 0, UV1, 1, UV2, 2, UV3, 3)], "UV", "")
SC_float4(_Glitter__N__Tiling, (256,256,0,0), [SCVector2], "Tiling", "")
SC_float(_Glitter__N__Size, 0.16, [SCRange(0,1)], "Particle Size", "")
SC_float(_Glitter__N__SizeRandom, 0, [SCRange(0,1)], "Random Size", "")
SC_float(_Glitter__N__ColorRandom, 0, [SCRange(0,1)], "Random Color", "")
SC_BoxEnd
SC_Box
SC_float(_Glitter__N__Speed, 0.25, [], "Twinkle Speed", "")
SC_float(_Glitter__N__Sensitivity, 0.25, [], "Sensitivity", "")
SC_float(_Glitter__N__Contrast, 50, [], "Contrast", "")
SC_float(_Glitter__N__PostContrast, 1, [], "Post Contrast", "")
SC_float(_Glitter__N__AngleLimit, 0, [SCRange(0,1)], "Angle Limit", "")
SC_float(_Glitter__N__LightFollow, 0, [SCRange(0,1)], "Follow Light Direction", "")
SC_float(_Glitter__N__NormalStrength, 1, [SCRange(0,1)], "Normal Strength", "")
SC_float(_Glitter__N__Parallax, 0, [SCRange(0,1)], "VR Parallax", "")
SC_BoxEnd
SC_Foldout(Shape __N__)
SC_uint(_Glitter__N__UseShape, 0, [SCInHeader][SCToggle][SCConstValue(1,pixel)], "", "")
SC_Texture2D(_Glitter__N__Shape, "white", [], "Shape Texture", "")
SC_float4(_Glitter__N__ShapeAtlas, (1,1,0,0), [SCVector2], "Atlas Columns and Rows", "")
SC_float(_Glitter__N__ShapeScale, 1, [SCRange(0.1,4)], "Shape Tiling", "")
SC_uint(_Glitter__N__ShapeRotate, 0, [SCToggle], "Random Rotation", "")
SC_FoldoutEnd
SC_Texture2D(_Glitter__N__Mask, "white", [SCMask], "Own Mask", "")
SC_uint(_Glitter__N__OwnMaskChannel, 0, [SCMaskChannel(_com_ghroth_contrejour_glitter_Glitter__N__Mask)], "Own Mask Channel", "")
SC_Foldout(SimpleFoldout)
SC_uint(_Glitter__N__MaskChannel, 3, [SCInHeader][SCMaskChannel], "Shared Mask Channel", "")
SC_float4(_Glitter__N__MaskRemap, (1,0,0,0), [SCRemap], "Remap", "")
SC_FoldoutEnd
SC_FoldoutEnd
