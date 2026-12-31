# TeamTeleport · 队友传送

[![CI](https://github.com/k694631546-sketch/TeamTeleport/actions/workflows/ci.yml/badge.svg)](https://github.com/k694631546-sketch/TeamTeleport/actions/workflows/ci.yml)
[![GitHub release](https://img.shields.io/github/v/release/k694631546-sketch/TeamTeleport)](https://github.com/k694631546-sketch/TeamTeleport/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)
[![SotF Mods](https://img.shields.io/badge/SotF%20Mods-TeamTeleport-2ea44f)](https://sotf-mods.com/mods/hunningtuu/teamteleport)

适用于 Windows 版《森林之子》的 **SotF Mods Launcher** 客户端模组，构建目标为 RedLoader 0.8.6、SonsSdk 0.8.6 和 .NET 6。按 **F9** 打开面板，查看在线队友和距离，一键传送到队友身边，发送集合邀请，或返回传送前的位置。

同一个安装包可用于**自己创建的房间**和**加入别人的房间**，无须专用服务器插件，也不依赖其他传送模组。其他队友即便不安装本模组，也不影响你把自己的角色传送到对方附近。

![TeamTeleport 控制面板预览](dist/TeamTeleport-2.0.0-preview.png)

> 上图为离线模拟界面，实际画面以游戏内为准。

## 功能

- **F9 控制面板**：自己的名字固定在第一行并标记「我」；其他玩家显示名字、距离和「过去 / 过来」按钮。名单和距离每 0.35 秒刷新，支持鼠标滚动和翻页。
- **过去**：把你的角色移到所选队友附近，自动寻找坡度合适、有站立空间的落点。成功后可以按「返回原位」或 F11 回到传送前的位置。
- **过来**：向所选队友发送集合邀请。对方也安装了本模组时，会在面板中看到邀请并自行选择「接受 / 忽略」；对方未安装时，可按邀请中的坐标使用原版控制台指令。
- **面板内改键**：点击右上角「改键 F9」，按下新按键即可。支持 F2–F12、字母、数字、小键盘数字、Home、End、Insert、Delete、PageUp、PageDown，也可一键「恢复 F9」。
- **房主和客机都能邀请**：房主发出定向聊天邀请；客机先看到坐标预览，确认后再公开发送。两种身份都使用同一份安装包。

> **安全边界：模组只移动安装者自己的角色。** 远端队友是否过来由本人按键确认；没有传送权限且未安装本模组的玩家不能被自动拉过来。模组不会修改房间设置，也不会绕过游戏限制。

## 下载与安装

从 [GitHub Releases](https://github.com/k694631546-sketch/TeamTeleport/releases/latest) 下载 **`TeamTeleport-2.0.0.zip`**，或访问 [SotF Mods 页面](https://sotf-mods.com/mods/hunningtuu/teamteleport)（网站条目审核通过后可下载同一发布包）。

1. 退出游戏。在 Steam 中打开《森林之子》→ 管理 → 浏览本地文件。
2. 把 `TeamTeleport-2.0.0.zip` 解压到**含 `SonsOfTheForest.exe` 的游戏根目录**，不要解压到 `Mods` 文件夹内部。
3. 压缩包内只有两个文件，解压后应为：

   ```text
   Mods/TeamTeleport.dll
   Mods/TeamTeleport/manifest.json
   ```

4. 从 Steam 启动游戏，在 SotF Mods Launcher 中选择 Default 等非 Vanilla 配置，确认「TeamTeleport - 队友传送」已开启。
5. 进入允许传送的多人房间，与朋友站在同一片空地并拉开约 20 米，存档后按 F9 打开面板，点击队友旁的「过去」，等待至少 1.5 秒后再测试「返回原位」。

**从 1.0.0 升级：** 先退出游戏并备份，再替换 `Mods/TeamTeleport.dll` 和 `Mods/TeamTeleport/manifest.json`，不要同时保留两个 DLL。如果旧版本在启动器中被禁用，请先在启动器里重新启用，退出游戏后再升级。

**卸载：** 先在启动器中禁用；彻底移除时退出游戏，仅删除 `Mods/TeamTeleport.dll` 与 `Mods/TeamTeleport/manifest.json`（禁用后可能位于 `Mods-disabled`）。不要删除整个 `Mods` 文件夹。

> 不需要安装源码包。源码包用于阅读代码、自行编译或提交贡献。

## 使用方法

### 控制面板

按 **F9**（可改键）打开或关闭面板。鼠标移动到玩家行即可操作按钮；游戏不会因为打开面板而暂停。

| 面板中的操作 | 作用 |
| --- | --- |
| 过去 | 把自己传送到该队友附近；成功后关闭面板，并保存一个返回点。 |
| 过来 | 向该队友发送集合邀请。房主发送定向聊天；客机先预览坐标，可选择「公开发送」。 |
| 改键 F9 | 按下新的单键完成改键；Esc 取消。可用「恢复 F9」还原。 |
| 返回原位 | 回到上次确认成功的传送起点附近，并恢复朝向。 |
| 接受 / 忽略 | 收到其他玩家通过本模组发来的邀请后，在 30 秒内选择。 |

面板右侧或底部可切换分页；超过 7 位队友时，可用滚轮或点击翻页。长名字可将鼠标悬停查看。

### 面板关闭时的快捷键

| 按键 | 作用 |
| --- | --- |
| F8 / Shift+F8 | 按网络 ID 顺序选择下一名 / 上一名在线队友，并在屏幕提示名字、序号和距离。 |
| F9（可改） | 开关控制面板。若把面板键改为 F8、F10 或 F11，相应旧快捷操作让位给面板。 |
| F11 | 返回上次确认成功的传送位置附近。只保存一个返回点，返回成功后清除。 |
| F10（房主） | 向所选队友发送定向集合邀请。找不到可用连接时只显示指令，不会改为公开发送。 |
| F10（客机） | 只在本机预览 `goto x y z`，方便语音告诉队友。 |
| Shift+F10 | 在**全房间可见的公共聊天**中发送带目标名字和集合坐标的邀请，房主和客机均可用。 |
| Shift+F9 / Shift+F11 | 收到本模组的邀请后，在 30 秒内接受 / 忽略。需要接收方也安装了本模组。 |

### 对方没有安装模组，怎样过来？

收件人应先确认邀请人和坐标可信、房间允许作弊，并且自己可以使用控制台。然后执行邀请消息里的 **`goto` 指令**，例如：

```text
goto 123 45 -678
```

上面的数字只是示例，请使用聊天中显示的实际坐标。如果控制台尚未启用，请在允许使用指令的房间中关闭聊天框和菜单，在正常游戏画面切换英文输入法输入 `cheatstick`，再按 F1 打开控制台。**不要把整段聊天文字复制进控制台。** 如果服务器禁用控制台，或当前版本不接受该指令，仅靠发件人安装模组无法让未安装者过来。

坐标指向发出邀请时房主或发件人身边找到的落点。对方也安装 TeamTeleport 时，接受邀请会根据邀请人**当时的角色位置**重新寻找落点，不读取或执行聊天中的坐标/指令；只有接收方按键确认后，才会尝试移动其本地角色。30 秒内已有一条有效邀请时，新的邀请不会覆盖它。

## 限制与排查

- 传送间隔 1.5 秒，邀请发送间隔 8 秒。聊天框、菜单、背包、控制台或过场输入期间不会触发操作；倒地、滑索、驾驶等状态由游戏限制。
- 落点会检查多个方向的坡度、落差、障碍和站立空间。目标太远或地形尚未加载、被墙体阻挡时可能提示找不到安全落点，请先靠近或让队友走到开阔平地重试。检查不能保证避开所有危险，在洞穴、陷阱或移动建筑附近请谨慎。
- 如果游戏把角色纠正回原处，未确认的到达不会覆盖原有返回点；原位置未加载时可稍后再返回。换世界、角色实体变化或退出后，返回记录会失效。
- 「已提交邀请」表示已调用游戏聊天接口，不代表对方一定收到。如果没收到，请先确认原版聊天正常。邀请监听器无法安装时，仍可在面板中对邀请人点「过去」。
- 打开游戏目录下的 `_Redloader/Latest.log`，搜索 `[TeamTeleport]`。正常应看到 `2.0.0 loaded | panel: F9`（改键后显示对应键位）和进入世界后的 `World loaded`。如果看到 `optional invite listener unavailable`，请保留该行和相关报错。

本模组不会修改或依赖其他模组；如果同时使用其他包含传送功能的模组，请自行确认按键和房间权限不冲突。

## 从源码构建

真实编译需要 .NET SDK 8 或更高版本（推荐 .NET SDK 8）以及已启动过一次 SotF Mods Launcher 的《森林之子》安装目录。首次还原可能需要网络访问 NuGet。源码仓库不包含任何游戏或 SDK 程序集。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build-teamteleport.ps1 `
  -GameDir 'E:\steam\steamapps\common\Sons Of The Forest' -Test
```

脚本会在 `dist/` 生成：

- `TeamTeleport-2.0.0.zip`：网站和玩家使用的发布包；
- `TeamTeleport-2.0.0-source.zip`：可直接阅读、编译的源码归档；
- `TeamTeleport-2.0.0-preview.png`：界面预览图。

常用参数：

| 参数 | 作用 |
| --- | --- |
| `-Test` | 先运行离线模拟测试。 |
| `-Install` | 测试、编译并在确认游戏已关闭后安装；只写入或更新本模组的两个文件。 |
| `-CheckUpgrade` | 只检查升级条件，不写入游戏目录。 |
| 不加参数 | 只编译并生成 `dist/` 下的发布包。 |

只运行离线测试不需要游戏安装：

```powershell
dotnet run --project tests/Offline.csproj -c Release
```

离线测试用模拟的游戏对象验证规则、面板状态、落点校验和消息逻辑，**不能代替双人联机实测**。真实输入、字体与鼠标、聊天投递、原版控制台指令、远距离地形加载和服务器同步仍应在游戏内确认。更完整的构建、发布和网站上传流程见 [docs/BUILDING.md](docs/BUILDING.md)、[docs/PACKAGING.md](docs/PACKAGING.md) 和 [docs/SOTF_MODS_UPLOAD.md](docs/SOTF_MODS_UPLOAD.md)。

## 项目结构

```text
.
├─ src/                       模组源码（主逻辑、规则、落点、面板）
├─ tests/                     离线模拟测试与界面预览生成器
├─ docs/                      构建、打包、架构和上架说明
├─ packaging/sotf-mods/       SotF Mods 网站上架元数据、描述和图库文件
├─ scripts/                   发布包一致性校验
├─ .github/                   Actions CI、Issue 与 PR 模板
├─ dist/                      已构建的发布包、源码包和预览图
├─ TeamTeleport.csproj        模组项目文件（显式引用本地游戏程序集）
├─ manifest.json              RedLoader 模组清单
├─ build-teamteleport.ps1     编译、测试、打包和可选安装脚本
└─ Install-TeamTeleport.cmd   本机一键升级/安装入口
```

## 贡献、安全与许可

- 参与贡献前请阅读 [CONTRIBUTING.md](CONTRIBUTING.md) 和 [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md)。
- 发现安全问题请按 [SECURITY.md](SECURITY.md) 私下报告，不要在公开 Issue 里披露未修复细节。
- 本项目以 [MIT License](LICENSE) 开源，版权归 2026 HunNingTuu 所有。
- 《森林之子》、RedLoader、SonsSdk 及相关名称和资源归各自权利人所有；本项目不重新分发游戏或 SDK 的二进制文件。

## 状态

- 最新版本：2.0.0（2026-12-31）
- 适用平台：Windows / 客户端（房主和客机同一安装包）
- 需要：SotF Mods Launcher（RedLoader 0.8.6）与允许传送的多人房间
- 已知约束：不能强制移动未同意的远端玩家；具体限制见上文。
