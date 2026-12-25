# Contrejour（逆光）

面向 **VRChat PC** 的卡通 shader，改自 [lilxyzw/NonToon](https://github.com/lilxyzw/NonToon) 0.3.0。
这是**非官方的修改版**，与 lilxyzw 无关，问题请不要反馈给原作者。

*Contre-jour* 是摄影里"逆光"的意思。目标是保留 NonToon 的背光，再加上 lilToon 式的三层阴影和更多可叠加的槽位。

## 功能

| 模块 | 内容 |
|---|---|
| 三层阴影 Tri Shade | 移植自 lilToon：三层颜色、边界、模糊、边界色、颜色贴图、遮罩、AO、面部 SDF，会给背光让位 |
| 额外 MatCap | 可叠加槽位，普通 / 加算 / 滤色 / 乘算 |
| 自发光 Emission | 可叠加槽位，HDR、滚动、闪烁、仅暗处发光 |
| 闪粉 Glitter | 可叠加槽位，移植自 lilToon：随视角闪烁、随机大小和颜色、形状贴图 |
| 本体 | 背光颜色 / 强度 / 宽度、无阴影平行光也启用背光、最低和最高亮度 |

NonToon 自带的模块（细节、高光、边缘光、Ramp 阴影等）可以照常使用。

## 安装

需要 Unity 2022.3、内置渲染管线（VRChat Avatars 工程）。

1. 用 VCC 或 ALCOM 安装 **NonToon 0.3.0** 和 **Shader Core 0.3.0**。
2. 在工程的 `Packages` 文件夹里执行：

   ```
   git clone https://github.com/Ghroth-follower/contrejour.git com.ghroth.contrejour
   ```

   文件夹名必须是 `com.ghroth.contrejour`，否则 Shader Core 找不到文件。
3. 打开工程，材质的 shader 选 `Contrejour`。首次导入会自动启用推荐模块；没有生效时点菜单 `Tools > Contrejour > Enable Recommended Modules`。
4. 材质面板顶部的 Language 可以选中文。

从 NonToon 切换过来的材质会保留原有参数。切换前请先备份材质。

## 使用提示

- **两种阴影：** "Shade"（NonToon 的 Ramp）和"三层阴影"通常只开一个，都开会叠加变暗。
- **光照方向：** `0` 是 NonToon 的光感，正面偏亮；`1` 接近 lilToon，明暗更分明。
- **背光：** 默认值与 NonToon 一致。背光消失时，多半是世界的平行光没开阴影，可以打开"无阴影平行光也启用背光"。
- **背光宽度：** 只在世界提供深度图时有效，没有深度图时用"背光范围"调整。
- **背光强度：** 最终亮度受"最高亮度"限制，想让亮边超过 1 需要一起调高。
- **游戏内动画：** 模块和槽位的开关是编译期关键字，动画改不了。请保持槽位开启，用动画控制**强度**。
- **Fallback：** 保存材质时会自动把主贴图同步给 VRChat 的备用 shader。旧材质可以用 `Tools > Contrejour > Sync VRChat Fallback` 批量同步。

### 从 lilToon 搬阴影参数

| lilToon | 三层阴影 |
|---|---|
| 1 / 2 / 3 影颜色、边界、模糊、法线强度 | 同名参数，数值直接照抄 |
| 边界颜色 / 范围 | 边界颜色 / 边界颜色范围 |
| 对比度（`_ShadowMainStrength`） | 对比度 |
| 环境光强度（`_ShadowEnvStrength`） | 环境光提亮 |

照抄后把"光照方向"调到 `1` 最接近原效果。

## 自定义

- **增减槽位：** 材质面板点 `Select Modules`，修改模块后面的数字。数量越多，材质面板越长；没开启的槽位不影响性能。
- **新增模块：** 复制 `Shaders/Modules` 里的任意文件夹，改掉 `uniqueID`。写法见 [Shader Core 文档](https://github.com/lilxyzw/Shader-Core/tree/main/docs)。
- **本体提供的额外数据**（阴影之后的阶段都能用）：`cd.rawL` 未偏移的光照方向，`cd.backlight` 背光亮边的占比，`cd.dimmed` 逆光被压暗的占比。先用 `#if defined(CONTREJOUR_BODY)` 判断。

写模块时要避开的坑：

- `properties.hlsl` 里不能写注释；多槽位模块的 `properties.hlsl` 里不能有 Box 或 Foldout。
- 属性名不能放在行尾，两个相同的属性名之间要隔至少两个字符（写 `_A * _A`，不要写 `_A*_A`），否则不会被替换。
- `befores` / `afters` 填的是模块**显示名**，不是文档写的 uniqueID。
- 会加到 `sd.postadd` 的效果要用 `#if !defined(UNITY_PASS_FORWARDADD)` 包起来，否则每盏实时光都会重复叠加。

## 已知限制

- 不支持 URP 和 Quest / 安卓模型，没有毛发版本。
- 投射阴影沿用 NonToon 的做法，直接压暗光照，不会进入三层阴影的颜色。
- NonToon 的 `Lighten` 模块勾选"As Emission"后，会在每盏附加实时光下重复叠加。发光请改用自发光模块。

## 许可

本修改版沿用 NonToon 的 zlib 许可，见 [LICENSE](LICENSE)。移植自 lilToon 的部分为 MIT，见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
