[English](README.md) | **简体中文** | [日本語](README.ja.md)

# Contrejour（逆光）

[![添加到 VCC / ALCOM](https://img.shields.io/badge/%E6%B7%BB%E5%8A%A0%E5%88%B0%20VCC%20/%20ALCOM-0b62c4?style=for-the-badge)](https://ghroth-follower.github.io/contrejour/?add)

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
| [lilToon 一键转换](#从-liltoon-一键转换) | 整个 Avatar 或单个材质，含毛发、宝石、折射，原文件不改动 |
| [调光菜单](#调光菜单) | 游戏内调最低 / 最高亮度、光照角度、背光、去色、饱和度、色温、自发光，作用类似 Light Limit Changer |

NonToon 自带的模块（细节、高光、边缘光、Ramp 阴影等）可以照常使用。

## 安装

需要 Unity 2022.3、内置渲染管线（VRChat Avatars 工程）。

1. 点上面的按钮，把仓库添加到 VCC 或 ALCOM。没有反应时手动添加这个地址（VCC 在 Settings > Packages > Add Repository）：

   ```
   https://raw.githubusercontent.com/Ghroth-follower/contrejour/vpm/vpm.json
   ```

2. 在工程的包管理里安装 **Contrejour**，NonToon 和 Shader Core 0.3.0 会自动装好。
3. 打开工程，材质的 shader 选 `Contrejour`。首次导入会自动启用推荐模块；没有生效时点菜单 `Tools > Contrejour > Enable Recommended Modules（启用推荐模块）`。
4. 材质面板顶部的 Language 可以选中文。转换器和调光菜单支持中文、英文、日文，默认跟随这个设置，也可以在转换器窗口或调光组件顶部单独选择。

**以前用 `git clone` 安装过：** 先关闭 Unity，删掉 `Packages/com.ghroth.contrejour` 文件夹，再按上面的步骤安装。材质不会丢失引用。

从 NonToon 切换过来的材质会保留原有参数。切换前请先备份材质。

**更新：** 在 VCC 或 ALCOM 里把 Contrejour 换成新版本。

## 从 lilToon 一键转换

在场景里**右键 Avatar > Contrejour > Convert lilToon on Avatar（一键转换整个 Avatar）**。只想转材质时，在 Project 窗口右键材质或文件夹 > Contrejour > Convert lilToon Materials（一键转换材质）。

- 新材质放在原材质旁边的 `Contrejour` 文件夹，原材质、动画和控制器都不会被修改。
- 会切换材质的动画会复制一份并指向新材质；改数值的动画不用动，属性名和 lilToon 完全相同。
- 转换场景里的模型时，会先询问**是否保留原版**。保留时，转换后的模型以克隆的形式出现在场景里，名字是 `… (Contrejour)`，原版只是隐藏；不保留则直接在原模型上转换。
- 场景里的改动可以 Ctrl+Z，也可以右键 Avatar > Contrejour > Restore Original Materials（还原为转换前的材质）。
- 转换后会弹出报告，列出默认关闭的功能和没能处理的内容。点"新旧对比"可以在相同光照下逐个比较。

转换后的材质使用 `Contrejour Plus/…` 着色器，每个 lilToon 着色器都有一个对应版本。面板最上方是 Contrejour 自己的设置：

| 设置 | 作用 |
|---|---|
| 光照风格 | `Contrejour`（默认）使用 NonToon 的光照和背光；`lilToon` 与原版一致 |
| 启用三层阴影 | 默认关。原来的颜色、边界等数值已经转换好，打开即可 |
| 启用 lilToon 背光 | 默认关，因为和 Contrejour 背光作用重复 |

这三项也在右键菜单里，可以对选中的多个材质或整个 Avatar 一起切换。

- **转换之后新做的动画**如果会打开某个原本关闭的功能，请右键 Avatar > Contrejour > Update Animated Features（更新动画用到的功能），否则游戏里没有效果。
- **额外插槽**（MatCap×2、自发光×2、闪粉×1）排在 lilToon 自带的之后，用 `Select Modules` 增减。

## 调光菜单

Light Limit Changer 不支持本着色器，所以自带了一个。需要先安装 [Modular Avatar](https://modular-avatar.nadena.dev/) 1.13 或更新。

1. 选中 Avatar，点 `GameObject > Contrejour > Add Light Menu（添加调光菜单）`。
2. 勾选需要的项目，默认只开最低亮度和最高亮度。每项可以设置范围、默认值、是否保存和同步。
   "游戏内菜单语言"决定 VRChat 里显示的语言，"自动"表示使用上传时编辑器的语言。
3. 上传或进入 Play 模式时自动生成菜单，原文件不改动。

同时控制 Contrejour、Contrejour Plus 和还没转换的 lilToon 材质，整个 Avatar 会一起变化。不碰菜单时保持材质原本的数值。默认占用 17 bit 同步参数，全部打开是 86 bit。

- **光照角度**是单独的子菜单，带自己的开关。开关关闭时，光照方向和世界原本的一样。
  - "相对于玩家"关闭时，角度固定在世界里；打开时，光跟着你转身，0° 是正前方，90° 是右边，±180° 是背后。
  - 组件里的"相对于世界的方式"可以从固定方向改成旋转世界原本的光。
  - 身体投在自己身上的阴影转不了，所以角度转开时会逐渐淡出。还没转换的 lilToon 材质不支持。
- **背光**是单独的子菜单，有开关、强度和**全角度背光**（实验性）：每个人从自己的角度看你，都会看到背光。材质面板里也有这个开关。为了让亮边明显，正面会变暗，亮度用"全角度背光时的正面亮度"调整。光照风格为 `lilToon` 的材质不支持。
- **深度光**（实验性，在背光子菜单里）：平行光开了阴影的世界里，背光只是最外圈的一条细线；没有阴影的世界里会变宽，内侧的边缘也会亮。差别来自深度图，只有开阴影的平行光才会让 Unity 生成它。勾选后会在 Avatar 上加一盏几乎不发光的平行光，让这些世界也有深度图。
  - 世界里完全没有平行光时，背光没有光源，请同时打开"全角度背光"。
  - 代价：性能评级最高只能是 Poor；看到你的每个人都要多渲染一次深度和阴影，人多时建议在菜单里关掉。
  - 对方屏蔽了 Avatar 灯光或关闭了阴影时没有效果。
- **不要和 Light Limit Changer 同时使用**，两者会争抢同一批属性。
- 动画会作用于一个 Renderer 的所有材质槽。各槽的亮度限制不同时，统一使用第一个的值。

## 使用提示

- **两种阴影：** "Shade"（NonToon 的 Ramp）和"三层阴影"通常只开一个，都开会叠加变暗。
- **光照方向：** `0` 是 NonToon 的光感，正面偏亮；`1` 接近 lilToon，明暗更分明。
- **阴影死黑：** 在没有环境光的世界里，光从背后、正上方或正下方来时，身体可能整片变黑。"阴影最低亮度"会保留一部分平行光（默认 0.1，设为 0 就是 NonToon 的效果）。"接收阴影强度"可以减淡投在身上的阴影。
- **背光：** 默认值与 NonToon 一致。背光消失时，多半是世界的平行光没开阴影，可以打开"无阴影平行光也启用背光"。
- **背光宽度：** 在世界提供深度图时有效。没有深度图时用"背光范围"调整，或者打开"没有深度图时也用细背光"。
- **没有深度图时也用细背光：** 按表面角度估算轮廓，让背光收窄成接近有深度图时的细边，不增加灯光，也不影响性能评级。手臂、衣褶等内侧的边缘仍然会亮；只要外轮廓时请用调光菜单的深度光。
- **背光强度：** 最终亮度受"最高亮度"限制，想让亮边超过 1 需要一起调高。
- **游戏内动画：** 模块和槽位的开关是编译期关键字，动画改不了。请保持槽位开启，用动画控制**强度**。
- **Fallback：** 保存材质时会自动把主贴图同步给 VRChat 的备用 shader。旧材质可以用 `Tools > Contrejour > Sync VRChat Fallback（同步备用着色器）` 批量同步。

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

`Shaders/Plus` 是生成的，不要手改：修改 `cj_light.hlsl`、`cj_modules.hlsl` 或 `Tools~` 里的脚本，再执行 `python3 Tools~/build_plus.py <lilToon 仓库>/Assets/lilToon`。

写模块时要避开的坑：

- `properties.hlsl` 里不能写注释；多槽位模块的 `properties.hlsl` 里不能有 Box 或 Foldout。
- 属性名不能放在行尾，两个相同的属性名之间要隔至少两个字符（写 `_A * _A`，不要写 `_A*_A`），否则不会被替换。
- `befores` / `afters` 填的是模块**显示名**，不是文档写的 uniqueID。
- 会加到 `sd.postadd` 的效果要用 `#if !defined(UNITY_PASS_FORWARDADD)` 包起来，否则每盏实时光都会重复叠加。

## 已知限制

- 不支持 URP 和 Quest / 安卓模型。毛发、宝石、折射只在 `Contrejour Plus` 里有。
- lilToon Lite 不转换，请先在 lilToon 面板里改成普通版本。第三方改版的 lilToon 只转换标准部分，多出来的效果会列在报告里。
- 转换器以 lilToon 2.4.1 为准。你的 lilToon 更新时，新增或改动的效果可能不同。
- 专门识别 lilToon 的工具（贴图优化、材质合并等）可能认不出 `Contrejour Plus`。
- 投射阴影沿用 NonToon 的做法，直接压暗光照，不会进入三层阴影的颜色。
- NonToon 的 `Lighten` 模块勾选"As Emission"后，会在每盏附加实时光下重复叠加。发光请改用自发光模块。

## 许可

本修改版沿用 NonToon 的 zlib 许可，见 [LICENSE](LICENSE)。`Shaders/Plus` 里的 lilToon 源码和移植自 lilToon 的部分为 MIT，见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
