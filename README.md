**English** | [简体中文](README.zh-CN.md) | [日本語](README.ja.md)

# Contrejour

[![Add to VCC / ALCOM](https://img.shields.io/badge/Add%20to%20VCC%20/%20ALCOM-0b62c4?style=for-the-badge)](https://ghroth-follower.github.io/contrejour/?add)

A toon shader for **VRChat on PC**, based on [lilxyzw/NonToon](https://github.com/lilxyzw/NonToon) 0.3.0.
This is an **unofficial modified version** and is not affiliated with lilxyzw. Please do not report its problems to the original author.

*Contre-jour* is the photography term for shooting against the light. The goal is to keep NonToon's backlight and add lilToon-style three-layer shade and more stackable slots.

## Features

| Module | What it does |
|---|---|
| Tri Shade | Ported from lilToon: three shade colors with border, blur, border color, color textures, masks, AO and face SDF. Gives way to the backlight |
| Extra MatCap | Stackable slots: normal, add, screen, multiply |
| Emission | Stackable slots: HDR, scrolling, blinking, glow only in the dark |
| Glitter | Stackable slots, ported from lilToon: sparkles with the view angle, random size and color, shape texture |
| Base shader | Backlight color, strength and width, backlight for shadowless directional lights, minimum and maximum brightness |
| [lilToon converter](#one-click-liltoon-conversion) | Whole avatars or single materials, including fur, gem and refraction. Original files are not changed |
| [Light menu](#light-menu) | In-game control of brightness limits, light angle, backlight, monochrome light, saturation, color temperature and emission, similar to Light Limit Changer |

NonToon's own modules (details, specular, rim light, ramp shade and so on) work as usual.

## Installation

Requires Unity 2022.3 with the built-in render pipeline (a VRChat Avatars project).

1. Click the button above to add the repository to VCC or ALCOM. If nothing happens, add this address by hand (VCC: Settings > Packages > Add Repository):

   ```
   https://raw.githubusercontent.com/Ghroth-follower/contrejour/vpm/vpm.json
   ```

2. Install **Contrejour** in your project's package manager. NonToon and Shader Core 0.3.0 are installed with it.
3. Open the project and set a material's shader to `Contrejour`. The recommended modules are enabled on the first import. If they are not, use `Tools > Contrejour > Enable Recommended Modules`.
4. The Language setting at the top of the material inspector selects the display language. Contrejour's own settings are available in English and Chinese.

**Installed with `git clone` before?** Close Unity, delete the folder `Packages/com.ghroth.contrejour`, then follow the steps above. Materials keep their references.

Materials switched over from NonToon keep their settings. Back them up first.

**Updating:** select the new version of Contrejour in VCC or ALCOM.

**Language:** the converter and the light menu are in English, Chinese and Japanese. They follow the Language setting of the material inspector, and the drop-down at the top of the converter window and of the light menu component overrides it. Menu commands are always in English with the Chinese name behind it.

## One-click lilToon conversion

In the scene, **right-click the avatar > Contrejour > Convert lilToon on Avatar**. To convert only materials, right-click them or their folder in the Project window > Contrejour > Convert lilToon Materials.

- New materials are saved in a `Contrejour` folder next to the originals. Original materials, animations and controllers are never modified.
- Animations that swap materials are copied and pointed to the new materials. Animations that change values need no work, because the property names are the same as in lilToon.
- For models in the scene, the converter asks whether to **keep the original**. If you do, the converted model appears as a clone named `… (Contrejour)` and the original is only hidden. Otherwise the model itself is converted.
- Undo scene changes with Ctrl+Z, or right-click the avatar > Contrejour > Restore Original Materials.
- A report lists what is off by default and what could not be converted. Its Compare button shows old and new materials under the same lights.

Converted materials use the `Contrejour Plus/…` shaders. Every regular lilToon shader has a counterpart. Contrejour's own settings are at the top of the inspector:

| Setting | Effect |
|---|---|
| Lighting Style | `Contrejour` (default) uses NonToon's lighting and backlight, `lilToon` looks like the original |
| Use lilToon Shade in Contrejour Style | Off by default. Colors, borders and other values are already converted, just turn it on |
| Use lilToon Backlight in Contrejour Style | Off by default, because it does the same job as Contrejour's backlight |

The right-click menu has the same three settings and applies them to all selected materials or a whole avatar.

- **Animations made after the conversion** that turn on a disabled feature need one more step: right-click the avatar > Contrejour > Update Animated Features. Without it they have no effect in game.
- **Extra slots** (2 matcaps, 2 emissions, 1 glitter) come after lilToon's own. Change their number with `Select Modules`.

## Light menu

Light Limit Changer does not support this shader, so Contrejour has its own menu. It requires [Modular Avatar](https://modular-avatar.nadena.dev/) 1.13 or newer.

1. Select the avatar and use `GameObject > Contrejour > Add Light Menu`.
2. Tick the controls you want. Only minimum and maximum brightness are on by default. Each control has a range, a default value, and saved and synced options.
   `In-Game Menu Language` sets the language of the menu in VRChat. Automatic uses the language of your editor when you upload.
3. The menu is generated when you upload or enter Play mode. Your files are not changed.

It controls Contrejour, Contrejour Plus and unconverted lilToon materials together, so the whole avatar changes evenly. Materials keep their own values until you touch the menu. It uses 17 bits of synced parameters by default and 86 with everything on.

- **Light Angle** is a submenu with its own switch. While the switch is off, the light comes from where the world's light is.
  - `Relative to Player` off: the angles are fixed in the world. On: the light turns with you, 0° is in front of you, 90° on your right and ±180° behind you.
  - In the component, "Relative to World Means" can be changed to turning the world's own light instead of a fixed direction.
  - The shadows the avatar casts on itself cannot be turned, so they fade out as the light is turned. Not available for unconverted lilToon materials.
- **Backlight** is a submenu with a switch, the strength, and **Backlight from Every Angle** (experimental): everyone sees the backlight on you from where they are. It is also a setting of the material. The front gets darker so that the edge stands out, see "Front Brightness with Backlight from Every Angle". Not available for materials with the `lilToon` lighting style.
- **Depth Light** (experimental, in the backlight submenu): in worlds whose directional light casts shadows, the backlight is a thin line on the outer edge. Without shadows it gets wider and inner edges light up too. The difference is the depth texture, which Unity only creates for a directional light with shadows. This option adds a directional light to the avatar that hardly shines, so that those worlds have a depth texture as well.
  - In worlds without any directional light the backlight has no source. Turn on Backlight from Every Angle too.
  - The cost: the performance rank is Poor at best, and everyone who sees you renders depth and shadows once more. Switch it off in crowded places.
  - It does nothing for people who hide avatar lights or turned shadows off.
- **Do not use it together with Light Limit Changer.** Both would drive the same properties.
- Animations affect every material slot of a renderer. If the slots have different brightness limits, the first slot's values are used for all of them.

## Tips

- **Two kinds of shade:** use either "Shade" (NonToon's ramp) or "Tri Shade". Together they get too dark.
- **Light direction:** `0` is NonToon's look with a brighter front, `1` is closer to lilToon with clearer light and shadow.
- **Black shadows:** in worlds without ambient light, light from behind, above or below can leave the avatar in the dark. "Shadow Light Min" keeps a share of that light (0.1 by default, 0 is NonToon's result). "Received Shadow Strength" weakens the shadows the avatar and the world cast on it.
- **Backlight:** the defaults match NonToon. If the backlight disappears, the world's directional light probably has no shadows. Turn on "Backlight on Shadowless Lights".
- **Backlight width:** works in worlds that provide a depth texture. Elsewhere, use the backlight range or turn on "Thin Backlight without Depth Texture".
- **Thin Backlight without Depth Texture:** estimates the outline from the angle of the surface, which narrows the backlight to about the same thin edge. It needs no light and does not change the performance rank. Inner edges such as arms and folds still light up. For the outer edge only, use the light menu's Depth Light.
- **Backlight strength:** the result is limited by the maximum brightness. Raise both to get edges brighter than 1.
- **In-game animation:** the switches of modules and slots are compile-time keywords and cannot be animated. Leave the slot on and animate its **strength**.
- **Fallback:** saving a material copies the main texture to VRChat's fallback shader. Use `Tools > Contrejour > Sync VRChat Fallback` for older materials.

### Copying shade values from lilToon by hand

| lilToon | Tri Shade |
|---|---|
| Color, border, blur and normal strength of shadow 1 / 2 / 3 | Same settings, copy the values |
| Border color / range | Border Color / Border Range |
| Contrast (`_ShadowMainStrength`) | Contrast |
| Environment strength (`_ShadowEnvStrength`) | Environment Lift |

Then set the light direction to `1` to get closest to the original.

## Customizing

- **Number of slots:** click `Select Modules` in the material inspector and change the number after a module. More slots make the inspector longer, but slots that are off cost no performance.
- **New modules:** copy any folder in `Shaders/Modules` and change its `uniqueID`. See the [Shader Core documentation](https://github.com/lilxyzw/Shader-Core/tree/main/docs).
- **Extra data from the base shader**, available in every phase after the shade: `cd.rawL` is the light direction without offset, `cd.backlight` the share of light from the backlit edge, and `cd.dimmed` the share removed by backlighting. Check `#if defined(CONTREJOUR_BODY)` first.

`Shaders/Plus` is generated, so do not edit it by hand. Change `cj_light.hlsl`, `cj_modules.hlsl` or the scripts in `Tools~`, then run `python3 Tools~/build_plus.py <lilToon repository>/Assets/lilToon`.

Pitfalls when writing modules:

- `properties.hlsl` must not contain comments. In modules with several slots it must not contain Box or Foldout either.
- A property name must not be the last thing on a line, and two uses of the same name need at least two characters between them (`_A * _A`, not `_A*_A`). Otherwise they are not replaced.
- `befores` / `afters` take the module's **display name**, not the uniqueID the documentation mentions.
- Wrap anything added to `sd.postadd` in `#if !defined(UNITY_PASS_FORWARDADD)`. Otherwise every realtime light adds it again.

## Known limitations

- No URP and no Quest / Android support. Fur, gem and refraction only exist in `Contrejour Plus`.
- lilToon Lite is not converted. Switch those materials to the regular version in lilToon first. For customized versions of lilToon only the standard part is converted, and the report lists the rest.
- The converter is based on lilToon 2.4.1. Effects added or changed in newer versions may look different.
- Tools that look for lilToon specifically (texture optimizers, material mergers and so on) may not recognize `Contrejour Plus`.
- Cast shadows darken the light directly, as in NonToon. They do not use the Tri Shade colors.
- NonToon's `Lighten` module with "As Emission" is added again for every additional realtime light. Use the emission module instead.

## License

This modified version keeps NonToon's zlib license, see [LICENSE](LICENSE). The lilToon sources in `Shaders/Plus` and the code ported from lilToon are under the MIT license, see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
