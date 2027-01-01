![Wardrobe Relay — seven outfit slots, one panel](docs/relay.svg)

# KK Wardrobe Relay · 恋活衣橱

[下载预览版 / Releases](https://github.com/maestricomacini/KK-WardrobeRelay/releases) · [English](#english) · [更新记录](CHANGELOG.md)

在一个面板里切换人物卡已有的七套衣服、调整服装部件和配饰，再一键换回去。角色按当前场景中的实例区分，不靠名字匹配。仅适用于一代 **Koikatu** 本体，不支持 Studio、Party 或 Sunshine。

## 安装和使用

1. 先安装 [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) 和 [KKAPI](https://github.com/IllusionMods/IllusionModdingAPI/releases) 及其依赖。实测版本：BepInEx 5.4.22、KKAPI 1.36。
2. 关闭游戏，将发行版 ZIP 里的 `BepInEx` 文件夹合并到游戏根目录。最终路径应为 `BepInEx/plugins/KK_WardrobeRelay.dll`。升级时替换同名 DLL，不要同时保留两个版本，也不要把 ZIP 放进 `mods`。
3. 进入编辑器后点屏幕上方的 **衣橱**，或按 **左 Shift + F8**。其他场景使用快捷键。拖动标题栏移动窗口，右上角切换中英文。
4. 点击角色名展开名单；同名角色按序号区分。选定后点 1–7 切换套装。蓝底和薄荷色竖线表示当前选项，滚轮可浏览更多配饰。

**试试叠穿：** 如果上衣提供变体，先点「变体 / Shift」，再点「上衣部件 1」。有的衣服只在特定状态显示部件，有的根本没有可选部件。插件不拆模型，也不添加新服装。

首次操作前，衣橱会自动记住当前套装编号、穿着状态、可选部件及配饰显隐。**记住搭配**会覆盖该角色的临时记录；**还原**会重新应用记录。换到另一套时，穿着重置为常规、配饰设为显示。记录不包含服装模型、颜色或未保存的编辑内容。

## 自定义名称

点角色名右侧的 **命名**，可以一次编辑七套名称。往下滚动，编辑当前套装的衣物、上衣状态、可选部件及配饰名称。可以直接输入，或先复制文字再点对应行的「粘贴」。每项上限 36 个 UTF-16 单元。点「×」清空该项，再点 **保存名称** 即可恢复默认显示。关闭、取消或换角色会丢弃未保存的改动。

名称和「记住搭配」是两回事：名称会保存在 `BepInEx/config/WardrobeRelay/` 的本地 UTF-8 文本文件中，搭配快照仍只存在内存里。备份名称时复制整个目录即可。名称只在衣橱面板生效，不写入人物卡或模组。

角色名、性别和脸型参数共同决定命名档案。同名、同性别、同脸型的副本共享名称；改名、换脸或翻译插件改写姓名后可能匹配到另一份档案。套装名按槽位保存，衣物别名还要匹配该槽位上的资源，换一件衣服不会沿用原来的标签。给衣物命名不会增加新的开关。

## 预览版验证范围

| 场景 | 目标选择 | v0.2.0 验证 |
| --- | --- | --- |
| 人物编辑器 | 当前正在编辑的角色 | 游戏内验证面板、命名保存与重启读取、两套往返、部件、配饰和还原 |
| 日常对话 | 对话对象，或有明确焦点的 ADV 角色 | 模拟测试，未实机验证 |
| H 场景 | 已加载的参与者，多人时手动选择 | 模拟测试，未实机验证 |
| 校园自由走动 | 已加载且标记为可见的角色 | 实验性，未实机验证 |

游戏或其他插件可能在换场、切换动作、时间推进或编辑器刷新时重设衣服。衣橱不会锁定状态。记录仅在内存中，换场、重新读卡或目标离开后可能失效。仅支持前七个原生套装槽，扩展槽请用原菜单。遇到「等待可用的角色」时，先等场景加载完成，确认人物已显示。

衣橱不调用存卡、存档或网络接口，但游戏本身仍可能保存当前状态。建议先备份，试穿后还原再存卡。插件设置保存在 `BepInEx/config/io.github.maestricomacini.wardroberelay.cfg`：`Toggle` 改快捷键，`Maker button` 控制顶部入口，`Chinese` 切换语言。卸载时关闭游戏，移除上述插件 DLL 即可。

## English

Wardrobe Relay is a **Koikatu (original game)** plugin for BepInEx 5 and KKAPI. It does not target Studio, Party or Sunshine. Download the plugin ZIP from [Releases](https://github.com/maestricomacini/KK-WardrobeRelay/releases) and merge its `BepInEx` directory into the game root while the game is closed. Remove `BepInEx/plugins/KK_WardrobeRelay.dll` to uninstall.

Press **Left Shift + F8** or click the launcher at the top of Maker. Select **EN** for English. Drag the title bar to move the panel. Pick a character by row, choose a stock outfit (1–7), then toggle available garment options or accessory slots. Switching outfits resets clothing to normal and enables accessories. Some optional parts are only visible in the alternate top state.

Select **Names** next to the character picker to label all seven outfits. Scroll down for the current outfit's garments, top states, optional parts and accessories. Type or use **Paste**, then **Save names**. Clear a field with **×** and save to restore its default. Labels only affect this panel. They persist as UTF-8 files under `BepInEx/config/WardrobeRelay/`. Profiles use name, sex and face sliders, not filenames. Identical copies share labels; renaming or changing facial features may select a different profile. Item labels also depend on the outfit slot, item position and asset.

The first outfit edit creates a per-character checkpoint. **Remember** replaces it; **Restore** reapplies the slot and visibility settings, not unsaved garment edits. Changing scenes, losing the actor or reloading a card can discard the checkpoint. The plugin does not save cards or games, but the game itself may persist live changes. Restore before saving if you are just trying things on.

**Preview:** Maker was smoke-tested in game with BepInEx 5.4.22 and KKAPI 1.36. Talk/ADV, H scene participants and experimental campus selection were tested with in-memory doubles only. Scene scripts can override changes. No automatic outfit rules, cards, game files or third-party assets are included. The header is an illustration, not a game screenshot.

## Build / 开发

Use the .NET 8 SDK. The logic suite runs without a game install and exercises the same targeting, outfit and snapshot code against test doubles:

```sh
dotnet run --project tests/Relay.Tests.csproj -c Release
```

To build the .NET Framework 3.5 plugin, point `KK_GAME_DIR` at your own game root (or pass `-p:GameDir=...`). The project references the local `Koikatu_Data/Managed` assemblies, `BepInEx/core/BepInEx.dll` and `BepInEx/plugins/KKAPI.dll`. No game assemblies are copied to the release. Run these commands from the repository root:

```sh
dotnet build KK_WardrobeRelay.csproj -c Release
python3 pack.py
```

`dist/` contains the ZIP and SHA-256 checksum. To report a bug, include the plugin versions, scene type, steps and a redacted error message. Please do not post cards, saves or full logs.

[MIT](LICENSE) applies to this project's original code and documentation. Unofficial, not affiliated with the game or its authors.
