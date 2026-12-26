# Developing Contrejour

- **Number of slots:** click `Select Modules` in the material inspector and change the number after a module. More slots make the inspector longer, but slots that are off cost no performance.
- **New modules:** copy any folder in `Shaders/Modules` and change its `uniqueID`. See the [Shader Core documentation](https://github.com/lilxyzw/Shader-Core/tree/main/docs).
- **Extra data from the base shader**, available in every phase after the shade: `cd.rawL` is the light direction without offset, `cd.backlight` the share of light from the backlit edge, and `cd.dimmed` the share removed by backlighting. Check `#if defined(CONTREJOUR_BODY)` first.

`Shaders/Plus` is generated, so do not edit it by hand. Change `cj_light.hlsl`, `cj_modules.hlsl` or the scripts in `Tools~`, then run `python3 Tools~/build_plus.py <lilToon repository>/Assets/lilToon`.

Pitfalls when writing modules:

- `properties.hlsl` must not contain comments. Box and Foldout of modules with several slots belong in `properties_multi.hlsl`.
- A property name must not be the last thing on a line, and two uses of the same name need at least two characters between them (`_A * _A`, not `_A*_A`). Otherwise they are not replaced.
- `befores` / `afters` take the module's **display name**, not the uniqueID the documentation mentions.
- Wrap anything added to `sd.postadd` in `#if !defined(UNITY_PASS_FORWARDADD)`. Otherwise every realtime light adds it again.
