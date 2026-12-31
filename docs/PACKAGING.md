# 发布包格式

## 玩家发布包

GitHub Release 和 SotF Mods 网站使用同一个 ZIP：`dist/TeamTeleport-2.0.0.zip`。压缩包根目录必须是 `Mods/`，不能多套一层目录，也不能包含源码或游戏 DLL。

```text
Mods/
├─ TeamTeleport.dll
└─ TeamTeleport/
   └─ manifest.json
```

`manifest.json` 关键字段：

| 字段 | 值 |
| --- | --- |
| `id` | `TeamTeleport` |
| `name` | `TeamTeleport - 队友传送` |
| `version` | `2.0.0` |
| `type` | `Mod` |
| `platform` | `Client` |
| `loaderVersion` | `0.8.6` |

该布局与 SotF Mods Launcher 的 RedLoader 模组目录约定一致：启动器把 ZIP 解压到游戏目录，`Mods/TeamTeleport.dll` 由加载器扫描，`Mods/TeamTeleport/manifest.json` 提供元数据。源码归档 `TeamTeleport-2.0.0-source.zip` **不是**玩家安装包。

## 校验命令

仓库的 `scripts/validate_release.py` 不依赖游戏安装，检查：

- `manifest.json` 的名称、版本、类型、平台和 `loaderVersion` 等字段；
- 发布 ZIP 只包含上述两个入口、manifest 与仓库一致；
- 源码 ZIP 与仓库内必要文档一致；
- `packaging/sotf-mods/listing.json` 中的名称、版本、来源链接和清单一致；
- `dist/SHA256SUMS.txt` 与 `dist/*.sha256` 的校验值。

```powershell
python scripts/validate_release.py
```

## 生成源码归档和预览

`build-teamteleport.ps1` 负责生成 `dist/TeamTeleport-2.0.0-source.zip`。源码归档包含 README、许可证、更新日志、贡献指南、源码、测试、构建脚本和主要文档，但排除 `dist/`、`bin/`、`obj/`、备份、日志和本地游戏文件。

预览图来自 `tests/preview.py` 的离线渲染结果，写入 `dist/TeamTeleport-2.0.0-preview.png`。网站缩略图副本位于 `packaging/sotf-mods/thumbnail.png`。

## 版本一致性

发布前确认以下位置版本和文件名一致：

- `TeamTeleport.csproj` 的 `<Version>`
- `manifest.json` 的 `version`
- `packaging/sotf-mods/listing.json` 的 `version.version`
- `README.md`、`CHANGELOG.md` 和 GitHub Release 标签
- `dist/` 下的发布 ZIP、源码 ZIP 和 SHA-256 文件

同一版本号一旦发布，不再替换发布包内容。
