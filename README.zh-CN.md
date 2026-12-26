[English](README.md) | **简体中文** | [日本語](README.ja.md)

# Contrejour（逆光）

[![添加到 VCC / ALCOM](https://img.shields.io/badge/%E6%B7%BB%E5%8A%A0%E5%88%B0%20VCC%20/%20ALCOM-0b62c4?style=for-the-badge)](https://ghroth-follower.github.io/contrejour/?add)

面向 **VRChat PC** 的卡通 shader，改自 [lilxyzw/NonToon](https://github.com/lilxyzw/NonToon) 0.3.0。保留 NonToon 的背光，加上 lilToon 式的三层阴影。
这是**非官方的修改版**，与 lilxyzw 无关，问题请不要反馈给原作者。

- **背光**：颜色、强度、宽度可调
- **三层阴影**、**自发光**、**闪粉**、**额外 MatCap**，都可以按需开关
- **[lilToon 转换器](#转换-liltoon-模型)**：一键转换整个 Avatar，含毛发、宝石、折射，不改动原文件
- **[调光菜单](#调光菜单)**：在游戏里调亮度、光照角度、背光等

## 安装

需要 Unity 2022.3 的 VRChat Avatars 工程（内置渲染管线）。

1. 点上面的按钮，把仓库添加到 VCC 或 ALCOM。没有反应时手动添加这个地址：

   ```
   https://raw.githubusercontent.com/Ghroth-follower/contrejour/vpm/vpm.json
   ```

2. 在工程的包管理里安装 **Contrejour**，NonToon 和 Shader Core 会自动装好。
3. 把材质的 shader 换成 `Contrejour`。材质面板顶部的 Language 可以选中文。

以前用 `git clone` 安装过的话，请先关闭 Unity，删掉 `Packages/com.ghroth.contrejour`，再按上面的步骤安装。

## 转换 lilToon 模型

在场景里**右键 Avatar > Contrejour > Convert lilToon Avatar（转换 lilToon 模型）**。只转材质时，在 Project 窗口右键材质或文件夹 > Contrejour > Convert lilToon Materials（转换 lilToon 材质）。

- 转换前会问是否保留原版。保留时，转换后的模型是场景里的一个克隆，原版只会被隐藏。
- 新材质放在原材质旁边的 `Contrejour` 文件夹。会切换材质的动画也会自动处理。
- 三层阴影和 lilToon 背光的数值会一起转换，但默认关闭。需要时在材质面板顶部打开，可以多选材质一起改。
- 想要和原来一样的外观，把材质面板顶部的"光照风格"改成 `lilToon`。
- 转换之后又做了新动画的话，请右键 Avatar > Contrejour > Refresh after New Animations（新增动画后刷新），否则动画打开的功能在游戏里可能没有效果。

## 调光菜单

需要 [Modular Avatar](https://modular-avatar.nadena.dev/) 1.13 或更新。选中 Avatar，点 `GameObject > Contrejour > Add Light Menu（添加调光菜单）`，勾选想要的项目即可。上传时自动生成，不改动原文件。

- 也能控制还没转换的 lilToon 材质，但它们不支持光照角度和背光。
- **不要和 Light Limit Changer 同时使用**，两者会互相冲突。

## 常见问题

| 情况 | 解决方法 |
|---|---|
| 看不到背光 | 世界的光没有阴影。打开"高级"里的"无阴影的光也产生背光" |
| 背光太宽，内侧也亮 | 世界没有深度图。打开"高级"里的"始终使用细背光"，或者调小"背光范围" |
| 背光不够亮 | 把"背光强度"和"最高亮度"一起调高 |
| 阴影里太黑 | 调高"阴影中的最低亮度" |
| 影子太暗 | "Shade"和"三层阴影"只开一个 |
| 模块没有启用 | `Tools > Contrejour > Advanced（高级） > Enable Recommended Modules（启用推荐模块）` |
| 想要更多 MatCap、自发光、闪粉 | 材质面板点 `Select Modules`，改模块后面的数字 |
| 动画无法开关模块 | 保持模块开启，用动画控制"强度" |

### 实验性和高负载的选项

| 选项 | 说明 |
|---|---|
| 全角度背光（实验性） | 别人从任何角度看你都有背光，正面会变暗 |
| 外轮廓背光（实验性，高负载） | 在调光菜单里。加一盏几乎不发光的灯，让背光始终是最外圈的细线。性能评级最高只能是 Poor，人多时请关掉 |
| 毛发、曲面细分、折射、视差（高负载） | 效果本身比较费性能，不需要时请使用普通版本 |

## 已知限制

- 不支持 URP、Quest 和安卓。毛发、宝石、折射只在 `Contrejour Plus` 里有。
- lilToon Lite 不转换，请先在 lilToon 里改成普通版本。第三方改版的 lilToon 只转换标准部分。
- 转换器以 lilToon 2.4.1 为准。
- 专门识别 lilToon 的工具（贴图优化、材质合并等）可能认不出 `Contrejour Plus`。

想修改或扩展着色器，请看 [Tools~/README.md](https://github.com/Ghroth-follower/contrejour/blob/main/Tools~/README.md)（英文）。

## 许可

本修改版沿用 NonToon 的 zlib 许可，见 [LICENSE](LICENSE)。`Shaders/Plus` 里的 lilToon 源码和移植自 lilToon 的部分为 MIT，见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
