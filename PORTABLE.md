# LARP v1.1.11 Portable · Windows NVIDIA

便携包下载见 [Releases](https://github.com/miaohaixiang1-netizen/LARP-Portable/releases)。工具箱右上角可切换简体中文和 English；游戏界面、字幕和外部脚本消息的语言单独设置。需要自行提供游戏文件；字幕数据不随包分发。

## 从旧版更新

1. 退出游戏和预热，使用旧工具箱导出迁移包，保留备份。
2. 将新版完整解压到新目录，不要覆盖旧版；在新工具箱设置游戏目录并导入迁移包。硬件或驱动不匹配时，不兼容的缓存会跳过。
3. 跨版本不要使用“更新 LARP”只替换 EXE：该功能不会更新着色器、DLL 和工具箱。只有底包匹配时才适合单独更新 EXE。
4. 字幕需另行安装；F2 设置、F5 开关。F6 或 F9 切换游戏内性能 HUD。可在工具箱启用 GHST 修改器，F4 控制菜单；金钱功能会修改存档，请先备份。
5. 本次下载包不含旧版 EXE 的豪华版回退备份。独立 EXE 补丁的回退文件必须与当前版本匹配；不要用旧版备份覆盖新版程序。

## 源码与致谢

LARP 源码基于 v1.1.11 上游提交 `0ef11a7f9bc6d7fec6b21563cac09da3394b3fbc`，包含便携版游戏内 HUD 变更。使用 Rust MSVC、C++ Build Tools 和 Windows SDK 执行 `cargo build --locked --release -p larp`。工具箱及辅助脚本在 `portable/`。

GHST Trainer 的许可及上游信息见便携包的 `LARP/mods/NOTICE.md` 和 [GHST Trainer 仓库](https://github.com/yrndeen/ghst-trainer)。当前提供的 LARP 源码压缩包不含 GHST Trainer 源码。

汉化致谢 [Veyra-LocalizationPlus](https://github.com/liusihang/Veyra-LocalizationPlus)，[L 组](https://fluxer.gg/4DO7J7CJ)，[LARP](https://github.com/gamingwithhomie/larp/releases/tag/v1.1.7)。豪华版和便携包作者：[miaohaixiang1-netizen](https://github.com/miaohaixiang1-netizen)。
