## 改动说明

<!-- 这个 PR 解决什么问题？请关联相关 Issue。 -->

## 行为变化

<!-- 玩家可见的变化、限制或兼容性影响。没有则写“无”。 -->

## 验证

- [ ] 已运行 `dotnet run --project tests/Offline.csproj -c Release`
- [ ] 如修改了发布内容，已运行 `python scripts/validate_release.py`
- [ ] 涉及真实游戏 API 时已在游戏内验证，并填写验证环境：

## 检查清单

- [ ] 没有提交游戏/SDK 二进制、日志、个人配置、访问令牌或其他密钥
- [ ] 行为变更不绕过房间权限，也不会强制移动未同意的远端玩家
- [ ] 如新增源码文件，已更新 `TeamTeleport.csproj`、测试项目和 `build-teamteleport.ps1`
- [ ] 版本号、清单、上架元数据、更新日志和 README 保持同步
