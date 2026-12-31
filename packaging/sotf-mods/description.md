# TeamTeleport · 队友传送

适用于 Windows 版《森林之子》的 **SotF Mods Launcher** 客户端模组（RedLoader 0.8.6 / SonsSdk 0.8.6，.NET 6）。按 **F9** 打开队友面板，查看在线队友和实时距离，点「过去」传送到队友身边，点「过来」发送集合邀请，还可返回传送前的位置。

**自己创建的房间和加入别人的房间都能用，只要你自己安装了这份模组。** 不需要专用服务器插件，也不依赖其他传送模组；其他队友是否安装不影响你传送到他们附近。

![TeamTeleport 控制面板](https://raw.githubusercontent.com/k694631546-sketch/TeamTeleport/main/dist/TeamTeleport-2.0.0-preview.png)

## 主要功能

- **F9 队友面板**：第一行固定显示你自己；其他在线玩家显示名字、距离、「过去」和「过来」按钮。每 0.35 秒刷新，支持滚动、分页、长名字悬停提示。
- **过去**：把你自己的角色移动到所选队友附近，自动检查落点坡度、障碍和站立空间。成功后点「返回原位」或按 F11 回到上次传送位置附近。
- **过来**：向所选队友发送集合邀请。房主发送定向聊天；客机先预览坐标，再决定是否公开发送。
- **对方也安装本模组时**：收到邀请后在面板底部选择「接受 / 忽略」，30 秒内有效；接受后只移动接收者自己的角色。
- **对方没安装时**：按照邀请中的 `goto x y z` 坐标，在允许使用指令的房间用原版控制台自行执行。发件人无法强行移动对方。
- **面板内改键**：点击「改键 F9」，按 F2–F12、字母、数字、小键盘数字或导航键即可；支持一键恢复 F9。按键保存在游戏 `UserData/TeamTeleport/panel-key.txt`。

## 安装

1. 退出游戏，打开《森林之子》游戏根目录（含有 `SonsOfTheForest.exe` 的目录）。
2. 把 `TeamTeleport-2.0.0.zip` 解压到游戏根目录。正确结构为：

   ```text
   Mods/TeamTeleport.dll
   Mods/TeamTeleport/manifest.json
   ```

3. 从 Steam 启动游戏，在 SotF Mods Launcher 选择非 Vanilla 配置，确认「TeamTeleport - 队友传送」已启用。
4. 进入允许作弊/传送的多人房间，按 F9 打开面板。建议先存档，与朋友隔约 20 米测试「过去」，等待至少 1.5 秒后测试返回。

## 使用提示

- 面板关闭时仍可用 F8 / Shift+F8 选择队友、F11 返回、F10（房主）定向邀请或客机预览、Shift+F10 公开发送邀请。
- 聊天框、菜单、背包、控制台或过场输入期间不会触发操作；面板打开时不会暂停游戏。
- 落点受地形和游戏加载范围影响。提示找不到安全落点或被游戏限制时，请到开阔平地重试。
- 聊天邀请只走原版聊天或 SDK 聊天接口；模组不会解析或自动执行聊天内容。
- 更完整的说明、问题排查和源码见 GitHub 仓库。

## 兼容性与边界

- 平台：Windows / 客户端；适用版本：RedLoader 0.8.6；测试构建：Update 2025-10-03（build 64）。
- 只移动安装者自己的本地角色；远端玩家需要本人确认（安装模组后接受，或自行输入原版 `goto`）。
- 房间必须允许作弊/传送，角色倒地、滑索、驾驶等状态由游戏限制。模组不会修改房间设置或绕过权限。
- 发布包只包含两个模组文件，不包含也不重新分发游戏或 SDK 二进制。
- 许可证：MIT。源码、问题反馈和更新日志：<https://github.com/k694631546-sketch/TeamTeleport>

## English summary

TeamTeleport is a client-side co-op teleport mod for **Sons of the Forest** on **SotF Mods Launcher / RedLoader 0.8.6**. Press **F9** to open a live teammate panel. **Go / 过去** teleports your own character near the selected teammate; **Come / 过来** sends a consent-based meetup invitation. The same package works when you host or join, and only the installing player needs the mod. A remote player moves only after accepting an invitation in the mod, or by running the suggested vanilla `goto` command themselves where cheats are allowed. The mod does not force other players to move or bypass room permissions. Source and support: <https://github.com/k694631546-sketch/TeamTeleport>.
