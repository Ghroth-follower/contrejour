# Changelog

## 未发布

- README 增加英文（默认）和日文版
- 只需添加一个仓库，NonToon 和 Shader Core 会一起提供

## 0.2.0

- 新增：lilToon 一键转换器，支持整个 Avatar、材质切换动画、还原、转换报告和新旧对比
- 新增：`Contrejour Plus` 着色器 35 个，对应 lilToon 2.4.1 的普通、描边、半透明、毛发、宝石、折射、曲面细分等版本，可在 Contrejour 和 lilToon 光照之间切换
- 新增：调光菜单（需要 Modular Avatar）
- 新增：可以用 VCC / ALCOM 安装
- 新增：光照去色、无光照、色温、饱和度、自发光倍率，默认值不改变现有外观

## 0.1.0

基于 NonToon 0.3.0。

- 新增：三层阴影、额外 MatCap、自发光、闪粉模块
- 新增：背光颜色 / 强度 / 宽度、无阴影平行光背光、最低和最高亮度
- 新增：VRChat Fallback 标签与主贴图自动同步
- 修正：描边的 Stencil 设置在原版中没有生效
- 移除：URP 支持、未被使用的 ForwardAdd 混合属性
