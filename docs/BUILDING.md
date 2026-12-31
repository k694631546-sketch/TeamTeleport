# 构建与测试

## 环境

- Windows 10/11（实际运行平台）。
- [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0) 或更高版本。运行模组项目目标为 `net6.0`；离线测试项目目标为 `net8.0`。
- 已启动过一次 SotF Mods Launcher 的《森林之子》安装目录，包含 `_Redloader/net6` 和生成的 `_Redloader/Game` 程序集。

游戏程序集、RedLoader 与 SonsSdk 的二进制文件**不会**提交到仓库或重新分发。CI 只运行不依赖游戏安装的离线测试和发布包校验。

## 离线测试

不需要游戏安装：

```powershell
dotnet run --project tests/Offline.csproj -c Release
```

测试使用 `tests/StandIns.cs` 和 `tests/GuiStandIns.cs` 模拟 SDK、Unity 和网络对象，验证规则、面板交互、改键持久化、目标离开/重连、权限限制、落点检查、邀请确认与返回点逻辑。测试通过不代表真实联机已验证。

生成界面预览图还需要 Python 3 与 Pillow：

```powershell
dotnet run --project tests/Offline.csproj -c Release
python tests/preview.py
```

## 真实编译

在仓库根目录执行，按实际游戏路径替换 `-GameDir`：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build-teamteleport.ps1 `
  -GameDir 'E:\steam\steamapps\common\Sons Of The Forest' -Test
```

脚本会：

1. 检查游戏目录、`_Redloader/net6` 和 `_Redloader/Game` 程序集，以及 .NET SDK。
2. 如果传入 `-Test`，先运行离线测试。
3. 使用显式 `HintPath` 编译 `TeamTeleport.csproj` 为 Release `net6.0` 程序集。
4. 核对程序集名称、版本与 `manifest.json`。
5. 生成并校验 `dist/TeamTeleport-2.0.0.zip` 和 `dist/TeamTeleport-2.0.0-source.zip`。

如果脚本找不到 .NET SDK，可以显式使用已安装 SDK 的 `dotnet.exe` 运行测试和编译命令。首次还原 NuGet 可能依赖网络。

## 安装与升级测试

```powershell
# 只检查能否安装，不写入游戏目录
powershell -NoProfile -ExecutionPolicy Bypass -File .\build-teamteleport.ps1 -GameDir '<游戏目录>' -CheckUpgrade

# 运行测试、编译并安装（要求游戏已关闭）
powershell -NoProfile -ExecutionPolicy Bypass -File .\build-teamteleport.ps1 -GameDir '<游戏目录>' -Test -Install
```

安装逻辑只处理 `Mods/TeamTeleport.dll` 和 `Mods/TeamTeleport/manifest.json`。遇到未知版本、禁用副本或游戏运行时停止，不会覆盖不明文件。也可以直接使用 `Install-TeamTeleport.cmd` 一键测试和安装，它依赖本机已有环境。

## 手工验证清单

1. 启动游戏，在 SotF Mods Launcher 中确认模组已启用（非 Vanilla 配置）。
2. 在 `_Redloader/Latest.log` 搜索 `[TeamTeleport]`，确认加载版本和 `World loaded`。
3. 单人进入世界，确认不报错；再与朋友进行房主 + 客机测试。
4. 测试房主/客机各自打开面板、切换目标、过去、返回原位、改键重启后保持。
5. 分别测试房主定向邀请、客机预览/公开发送、接收方接受/忽略/过期，以及未安装模组时的原版 `goto` 流程。
6. 测试房间关闭作弊、目标离开、地形未加载、角色倒地/滑索/驾驶等限制情况。
