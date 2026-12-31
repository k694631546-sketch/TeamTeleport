# 上传到 SotF Mods

SotF Mods 网站（<https://sotf-mods.com/>）的标准上架流程由「上传发布 ZIP」和「填写商店资料」两部分组成。网站会从 ZIP 中读取 `manifest.json` 并检查 RedLoader 结构；请使用 `dist/TeamTeleport-2.0.0.zip`，不要上传源码归档。

## 上架资料

仓库在 `packaging/sotf-mods/` 准备了完整资料：

| 文件 | 用途 |
| --- | --- |
| `listing.meta.json` | 名称、短描述、分类、标签、许可证、来源链接、兼容性和版本等元数据源。 |
| `description.md` | 网站「描述」字段。 |
| `changelog.md` | 版本更新说明。 |
| `listing.json` | 由 `scripts/build_listing.py` 生成，供 API 上传脚本使用的完整字段。 |
| `thumbnail.png` | 缩略图和画廊使用的界面预览图。 |

当前上架建议：

- 游戏：Sons of the Forest
- 加载器：RedLoader
- 名称：`TeamTeleport - 队友传送`
- 分类：`quality-of-life`
- 标签：`teleport`、`co-op`、`keybinds`
- 版本：`2.0.0`（release）
- 平台：Client；多人角色：client_side；专用服务器：no；可安全移除：yes
- 测试游戏构建：`Update 2025-10-03 (build 64)`
- 许可证：MIT
- 源码：<https://github.com/k694631546-sketch/TeamTeleport>

如果网站要求选择「是否所有玩家都需要安装」，请选择否/客户端即可：房主和客机都可以安装同一份模组，但只有安装者自己的角色会被本地传送；邀请他人过来时，对方需要安装并按键确认，或自行使用原版控制台指令。

## 手动上传步骤

1. 登录 SotF Mods 创作者面板，选择 New Mod / Upload。
2. 上传 `dist/TeamTeleport-2.0.0.zip`，等待服务器扫描 ZIP 和清单。
3. 从 `packaging/sotf-mods/description.md` 复制描述，填入短描述和分类、标签、许可证、来源链接。
4. 上传 `packaging/sotf-mods/thumbnail.png` 作为缩略图，并可同时加入展示画廊。
5. 新增版本时上传新的发布 ZIP，粘贴 `packaging/sotf-mods/changelog.md`，选择游戏构建 `build 64`。
6. 保存后先检查预览，确认版本、文件名、下载包、源码链接和描述一致，再提交审核/发布。

## API 上传准备

网站上架也提供 API。个人访问令牌只在 <https://sotf-mods.com/dashboard/api> 创建，不要写进仓库或聊天记录。设置环境变量后使用仓库脚本：

```powershell
$env:SOTF_MODS_TOKEN = 'sotfm_pat_...'
python scripts/upload_sotf.py --dry-run
python scripts/upload_sotf.py
```

`--dry-run` 只检查本地文件并打印将要提交的内容，不联网、不上传。正式运行会依次创建上传、上传 ZIP 与图片、完成上传、创建草稿、提交审核；`--no-submit` 可在草稿预检后停下。若站点已有同 ID 模组，默认停止并提示使用后续版本流程，避免误建重复条目。上传中断时可用同一命令继续，状态保存在被 Git 忽略的 `packaging/sotf-mods/submission-state.json`。

上传脚本不会读取浏览器 Cookie、不会保存令牌，也不会把令牌写入 `listing.json`。令牌失效时重新在网站创建即可。

## 提交前检查

```powershell
python scripts/build_listing.py --check
python scripts/validate_release.py
```

所有检查通过、GitHub Release 发布后，再把网站版本发布出去。
