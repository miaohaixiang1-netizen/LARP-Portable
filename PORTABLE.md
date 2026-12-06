# LARP v1.1.6 Portable (NVIDIA)

本仓库包含基于 LARP v1.1.6 的便携版源码、便携工具箱与脚本。下载 Windows 便携包请查看 Releases。工具箱目前为中文；游戏内 F10 设置支持切换语言。便携包不包含游戏本体或字幕资源。

The source in this repository is based on LARP v1.1.6. The portable toolbox is currently in Chinese; the in-game F10 menu supports language selection. The portable download does not include the game or subtitle assets.

## Build

Use Rust 1.98.1, MSVC Build Tools and Windows SDK DXC, then run `cargo build --locked --release -p larp`. The portable modifications, including upstream PR #452 and HUD telemetry, are included in the source tree. The distributed executable additionally has the deluxe patch applied; its source is `portable/patch_larp.py`.

See [credits](CREDITS-portable.md) and [LICENSE](LICENSE).
