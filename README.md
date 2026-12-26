**English** | [简体中文](README.zh-CN.md) | [日本語](README.ja.md)

# Contrejour

[![Add to VCC / ALCOM](https://img.shields.io/badge/Add%20to%20VCC%20/%20ALCOM-0b62c4?style=for-the-badge)](https://ghroth-follower.github.io/contrejour/?add)

A toon shader for **VRChat on PC**, based on [lilxyzw/NonToon](https://github.com/lilxyzw/NonToon) 0.3.0. It keeps NonToon's backlight and adds lilToon-style three-layer shade.
This is an **unofficial modified version** and is not affiliated with lilxyzw. Please do not report its problems to the original author.

- **Backlight** with adjustable color, strength and width
- **Tri Shade**, **Emission**, **Glitter** and **extra MatCaps**, each of them optional
- **[lilToon converter](#converting-liltoon-avatars)**: converts a whole avatar in one click, including fur, gem and refraction. Original files are not changed
- **[Light menu](#light-menu)**: brightness, light angle, backlight and more, adjustable in the game

## Installation

Requires a VRChat Avatars project with Unity 2022.3 (built-in render pipeline).

1. Click the button above to add the repository to VCC or ALCOM. If nothing happens, add this address by hand:

   ```
   https://raw.githubusercontent.com/Ghroth-follower/contrejour/vpm/vpm.json
   ```

2. Install **Contrejour** in your project's package manager. NonToon and Shader Core are installed with it.
3. Set a material's shader to `Contrejour`. The Language setting at the top of the material inspector offers English and Chinese for Contrejour's settings.

Installed with `git clone` before? Close Unity, delete `Packages/com.ghroth.contrejour`, then follow the steps above.

## Converting lilToon avatars

In the scene, **right-click the avatar > Contrejour > Convert lilToon Avatar**. For materials only, right-click them or their folder in the Project window > Contrejour > Convert lilToon Materials.

- You are asked whether to keep the original. If you do, the converted model is a clone in the scene and the original is only hidden.
- New materials are saved in a `Contrejour` folder next to the originals. Animations that swap materials are handled as well.
- The values of lilToon's shade and backlight are converted too, but both are off by default. Turn them on at the top of the material inspector. This also works with several materials selected.
- For the same look as before, set "Lighting Style" at the top of the inspector to `lilToon`.
- After making new animations for a converted avatar, right-click it > Contrejour > Refresh after New Animations. Otherwise features they turn on may not work in the game.

## Light menu

Requires [Modular Avatar](https://modular-avatar.nadena.dev/) 1.13 or newer. Select the avatar, use `GameObject > Contrejour > Add Light Menu` and tick what you want to control. The menu is generated when you upload, your files are not changed.

- It also controls lilToon materials that are not converted, except for the light angle and the backlight.
- **Do not use it together with Light Limit Changer.** The two conflict with each other.

## Troubleshooting

| Problem | Solution |
|---|---|
| No backlight | The world's light has no shadows. Turn on "Backlight on Shadowless Lights" under Advanced |
| The backlight is too wide and inner edges light up | The world has no depth texture. Turn on "Always Thin Backlight" under Advanced or lower "Backlight Range" |
| The backlight is not bright enough | Raise both "Backlight Strength" and "Max Brightness" |
| Too dark in the shadow | Raise "Min Brightness in Shadow" |
| The shade is too dark | Use only one of "Shade" and "Tri Shade" |
| Modules are not enabled | `Tools > Contrejour > Advanced > Enable Recommended Modules` |
| More matcaps, emissions or glitter | Click `Select Modules` in the material inspector and change the number after the module |
| Animations cannot switch a module | Leave the module on and animate its strength |

### Experimental and high load options

| Option | Notes |
|---|---|
| Backlight from Every Angle (Experimental) | Everyone sees the backlight on you from any angle. The front gets darker |
| Outer Edge Backlight (Experimental, High Load) | In the light menu. Adds a light that hardly shines, so that the backlight is always a thin line on the outer edge. The performance rank is Poor at best. Switch it off in crowded places |
| Fur, Tessellation, Refraction, Parallax (High Load) | These effects are expensive by nature. Use the regular variants if you do not need them |

## Known limitations

- No URP, Quest or Android support. Fur, gem and refraction only exist in `Contrejour Plus`.
- lilToon Lite is not converted. Switch those materials to the regular version in lilToon first. For customized versions of lilToon only the standard part is converted.
- The converter is based on lilToon 2.4.1.
- Tools that look for lilToon specifically (texture optimizers, material mergers and so on) may not recognize `Contrejour Plus`.

To change or extend the shader, see [Tools~/README.md](https://github.com/Ghroth-follower/contrejour/blob/main/Tools~/README.md).

## License

This modified version keeps NonToon's zlib license, see [LICENSE](LICENSE). The lilToon sources in `Shaders/Plus` and the code ported from lilToon are under the MIT license, see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
