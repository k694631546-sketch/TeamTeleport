# 贡献指南

感谢你愿意改进 TeamTeleport！提交 Issue 或 Pull Request 前，请先阅读以下约定。

## 开始之前

- 先搜索已有的 Issue，避免重复报告。
- 报告问题时请附上游戏版本、模组版本、你是房主还是客机、房间是否允许作弊，以及相关日志。请勿上传账号令牌、Cookie 或其他敏感信息。
- 模组只移动本地玩家，不会绕过房间权限，也不通过篡改联机数据来强行移动他人。涉及这类改动的 PR 不会被接受。
- 行为变更请保持向后兼容，并在 `CHANGELOG.md` 中记录。

## 本地开发

需要 .NET 8 SDK（离线测试）以及一部已启动过 SotF Mods Launcher 的《森林之子》安装（真实编译）。游戏程序集和 SDK 二进制不随仓库分发。

```powershell
# 运行离线模拟测试
dotnet run --project tests/Offline.csproj -c Release

# 编译、测试并生成发布包（先替换游戏路径）
powershell -NoProfile -ExecutionPolicy Bypass -File .\build-teamteleport.ps1 -GameDir 'E:\steam\steamapps\common\Sons Of The Forest' -Test
```

更多说明见 [docs/BUILDING.md](docs/BUILDING.md)。Windows CI 不依赖游戏安装，只运行离线测试和发布包校验。

## 修改源码时

- `TeamTeleport.csproj` 显式列出源码文件；新增 `.cs` 文件时请同步更新项目文件和 `build-teamteleport.ps1` 的源码包清单。
- 测试项目直接编译 `src/*.cs`，使用 `tests/` 下的模拟对象。请为规则、面板状态和落点校验补充测试。
- 不要把真实游戏 DLL、`_Redloader/` 目录、日志、个人配置或密钥提交到仓库。
- 真正涉及游戏 API 的改动应在游戏内确认至少一次；离线测试通过不等于联机实测通过。

## 版本与发布

- 版本号遵循 SemVer。发布时同步更新 `TeamTeleport.csproj`、`manifest.json`、`packaging/sotf-mods/listing.json`、`CHANGELOG.md` 和 README 中的下载文件名。
- 发布 ZIP 必须保持以下结构，文件名使用正斜杠：

```text
Mods/TeamTeleport.dll
Mods/TeamTeleport/manifest.json
```

- 更新网站版本时只上传新的发布 ZIP，不把源码、游戏 DLL 或本地构建产物一起打进发布包。
- 推送 `v*` 标签前运行 `python scripts/validate_release.py`。

## 提交 Pull Request

1. 从 `main` 创建分支，保持提交聚焦。
2. 说明动机、行为变化、测试方式和实机验证情况。
3. 确认没有提交密钥、日志或个人路径。
4. 维护者会检查行为边界、测试结果和发布包是否保持一致。

参与本项目即表示同意遵守 [行为准则](CODE_OF_CONDUCT.md)。
