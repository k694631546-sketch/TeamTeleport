using System;
using System.Collections.Generic;
using HarmonyLib;
using RedLoader;
using Sons.Gameplay.GameSetup;
using SonsSdk;
using SonsSdk.Attributes;
using SonsSdk.Networking;
using TheForest;
using TheForest.UI.Multiplayer;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.InputSystem;
using GameInput = Sons.Input.InputSystem;

namespace TeamTeleport;

public sealed partial class TeamTeleportMod : SonsMod, IOnUpdateReceiver
{
    private readonly record struct Key(ulong Id, IntPtr Pointer);
    private sealed record Member(Key Key, BoltEntity Entity, string Name, bool Ready);
    private sealed record Invite(Key Sender, string Name, float Expires);
    private sealed record Origin(Vector3 Position, Quaternion Rotation);
    private sealed record Trip(Vector3 Start, Origin ReturnTo, Vector3 To, float Started, string Success);

    private static TeamTeleportMod _instance;
    private readonly List<Member> _members = new();
    private Key? _self, _selected;
    private Invite _invite;
    private Origin _origin;
    private Trip _pending;
    private float _nextMove, _nextInvite, _nextLog;

    protected override void OnInitializeMod()
    {
        LoadBinding();
        GlobalEvents.OnGUI.Subscribe(DrawPanel);
        SdkEvents.OnWorldExited.Subscribe(Reset);
        SdkEvents.OnCheatsEnabledChanged.Subscribe(enabled =>
            RLog.Msg($"[TeamTeleport] Multiplayer cheats: {enabled}"));
    }

    protected override void OnSdkInitialized()
    {
        _instance = this;
        // Optional read-only chat observers. Neither suppress nor replace the game's chat handlers.
        Observe(typeof(CoopServerCallbacks));
        Observe(typeof(CoopPlayerCallbacks));
        RLog.Msg($"[TeamTeleport] 2.0.0 loaded | panel: {_panelKey}");
    }

    private void Observe(Type receiver)
    {
        try
        {
            var handler = AccessTools.DeclaredMethod(receiver, "OnEvent", new[] { typeof(ChatEvent) });
            if (handler == null) throw new MissingMethodException(receiver.Name, "OnEvent(ChatEvent)");
            HarmonyInstance.Patch(handler, postfix: new HarmonyMethod(typeof(TeamTeleportMod), nameof(OnChat)));
        }
        catch (Exception error)
        {
            RLog.Warning($"[TeamTeleport] {receiver.Name}: optional invite listener unavailable: {error.Message}");
        }
    }

    protected override void OnDeinitializeMod()
    {
        _instance = null;
        Reset();
        GlobalEvents.OnGUI.Unsubscribe(DrawPanel);
        ReleaseFont();
    }

    protected override void OnSonsSceneInitialized(ESonsScene scene)
    {
        if (scene != ESonsScene.Game) Reset();
    }

    protected override void OnGameStart()
    {
        Reset();
        RLog.Msg("[TeamTeleport] World loaded");
    }

    private void Reset()
    {
        ClosePanel();
        _members.Clear();
        _self = _selected = null;
        _invite = null;
        _origin = null;
        _pending = null;
        _nextMove = _nextInvite = _nextLog = 0;
    }

    private void Show(string message, float duration = 4f)
    {
        if (_open) { _notice = message; _noticeUntil = Time.unscaledTime + duration; }
        else SonsTools.ShowMessage("[队友传送] " + message, duration);
    }

    private static Key Identity(BoltEntity entity) => new(entity.networkId.PackedValue, entity.Pointer);

    private bool Ready(bool report)
    {
        if (!BoltNetwork.isRunning)
        {
            Reset();
            if (report) Show("请先进入多人游戏。");
            return false;
        }
        var local = LocalPlayer.Entity;
        if (local == null || !local.isAttached || LocalPlayer.Transform == null)
        {
            if (report) Show("本地角色尚未就绪，请稍候。");
            return false;
        }
        var key = Identity(local);
        if (_self != key)
        {
            Reset();
            _self = key;
        }
        return true;
    }

    private static bool OtherMenu() => ChatBox.IsChatOpen || LocalPlayer.IsInInventory ||
        GameState.IsInConsole || GameInput.GetState(InputState.TextInput) || GameInput.GetState(InputState.Menu) ||
        GameInput.GetState(InputState.Cutscene) || GameInput.GetState(InputState.ModalDialog) ||
        GameInput.GetState(InputState.SteamOverlay);

    // MenuMode can suspend in-world updates. The normal SDK update remains active for closing and rebinding.
    public void OnUpdate()
    {
        try
        {
            if (_instance != this) return;
            var keys = Keyboard.current;
            if (_open) { UpdatePanel(keys); return; }
            if (!LocalPlayer.IsInWorld) return;
            if (_pending != null && Ready(false)) CheckArrival();
            if (keys == null) return;
            bool toggle = TogglePressed(keys), select = keys.f8Key.wasPressedThisFrame;
            bool invite = keys.f10Key.wasPressedThisFrame, back = keys.f11Key.wasPressedThisFrame;
            bool shift = keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed;
            bool accept = shift && keys.f9Key.wasPressedThisFrame;
            if (!toggle && !select && !invite && !back && !accept) return;
            if (!GameState.IsPlayerControllable || OtherMenu() || GameInput.GetState(InputState.Console) ||
                !GameInput.InputMapping.@default.Take.enabled || !Ready(true)) return;

            if (accept) { Execute(Op.Accept, _invite?.Sender); return; }
            if (toggle) { OpenPanel(); return; }
            if (select) { Select(shift); return; }
            if (back) Execute(shift ? Op.Ignore : Op.Back, _invite?.Sender);
            else if (invite) Execute(shift ? Op.Broadcast : Op.Invite, _selected);
        }
        catch (Exception error) { ClosePanel(); Report(error); }
    }

    private void Execute(Op op, Key? chosen)
    {
        if (op is Op.Accept or Op.Ignore)
        {
            if (!HasInvitation || _invite.Sender != chosen) { Show("没有有效邀请，或邀请已过期。"); return; }
            if (op == Op.Ignore) { _invite = null; Show("已忽略集合邀请。"); return; }
        }
        if (_pending != null) { Show("正在确认上次传送，请稍候。"); return; }
        if (!GameSetupManager.GetMultiplayerCheatsSetting())
        {
            Show("房间未允许作弊指令，无法传送。请联系房主。", 5f);
            return;
        }
        if (op == Op.Back) { Return(); return; }
        if (chosen == null) { Show($"请先按 {_panelKey} 打开面板选择队友。"); return; }
        Refresh();
        var target = _members.Find(m => m.Key == chosen);
        if (target == null || !target.Ready)
        {
            if (_invite?.Sender == chosen) _invite = null;
            if (_selected == chosen) _selected = null;
            Show("队友已离开或角色已变更，请重新选择。");
            return;
        }
        _selected = chosen;
        if (op is Op.Visit or Op.Accept) Visit(target);
        else if (op is Op.Invite or Op.Broadcast) SendInvite(target, op == Op.Broadcast);
    }

    private void Report(Exception error)
    {
        if (Time.unscaledTime < _nextLog) return;
        _nextLog = Time.unscaledTime + 5;
        RLog.Error("[TeamTeleport] " + error);
        try { Show("操作异常，请查看 _Redloader/Latest.log。"); } catch { /* HUD not ready */ }
    }

    private void Refresh()
    {
        _members.Clear();
        var tracker = PlayerTracker.Instance;
        if (tracker == null || _self == null) return;
        var list = tracker.AllPlayerEntities;
        if (list == null) return;
        var seen = new HashSet<ulong>();
        for (int i = 0; i < list.Count; i++)
        {
            try
            {
                var entity = list[i];
                if (entity == null || !entity.isAttached) continue;
                var key = Identity(entity);
                if (key.Id == _self.Value.Id || key.Pointer == _self.Value.Pointer || seen.Contains(key.Id)) continue;
                bool stateReady = entity.TryFindState<IPlayerState>(out var state) && state != null;
                var name = stateReady && !string.IsNullOrWhiteSpace(state.name) ? Rules.DisplayName(state.name, 64) : $"玩家 #{key.Id:X}";
                _members.Add(new Member(key, entity, name, stateReady && entity.transform != null));
                seen.Add(key.Id);
            }
            catch (Exception ex)
            {
                if (Time.unscaledTime < _nextLog) continue;
                _nextLog = Time.unscaledTime + 5;
                RLog.Warning("[TeamTeleport] Skipped player: " + ex.Message);
            }
        }
        _members.Sort((a, b) => a.Key.Id.CompareTo(b.Key.Id));
    }

    private void Select(bool reverse)
    {
        Refresh();
        _members.RemoveAll(m => !m.Ready);
        var current = _members.FindIndex(m => m.Key == _selected);
        int index = Rules.Cycle(current, _members.Count, reverse);
        if (index < 0) { _selected = null; Show("暂无其他已就绪的在线队友。"); return; }
        var member = _members[index];
        _selected = member.Key;
        Vector3 position = member.Entity.transform.position;
        string distance = Landing.Valid(position) ? $"{Vector3.Distance(LocalPlayer.Transform.position, position):F0} 米" : "位置未知";
        string action = BoltNetwork.isServer ? "F10 私聊邀请" : "F10 预览 · Shift+F10 公聊";
        Show($"{index + 1}/{_members.Count}  {member.Name}  ·  {distance}\n{_panelKey} 打开面板  ·  {action}", 6);
    }

    private bool CanMove()
    {
        if (Time.unscaledTime < _nextMove) { Show("传送冷却中，请稍候。"); return false; }
        if (LocalPlayer.IsInMidAction || LocalPlayer.IsInGolfCart || LocalPlayer.IsGliding ||
            LocalPlayer.IsUnderwater || LocalPlayer.IsConstructing || !DebugConsole.CanPlayerTeleport() ||
            !LocalPlayer.Entity.TryFindState<IPlayerState>(out var state) || state == null ||
            state.Dying > 0 || state.zipLineAttach)
        {
            Show("当前状态无法传送，请先结束动作并站到安全位置。");
            return false;
        }
        return true;
    }

    private void Visit(Member target)
    {
        if (!CanMove()) return;
        if (!target.Entity.TryFindState<IPlayerState>(out var state) || state == null ||
            state.Dying > 0 || state.inWater || state.zipLineAttach)
        {
            Show("队友尚未就绪、倒地、在水中或正在使用滑索。");
            return;
        }
        if (!Landing.Near(target.Entity.transform.position, false, out var to))
        {
            Show("队友附近没有可确认的安全落点。请让对方移到平地，或靠近加载该区域。", 6);
            return;
        }
        var transform = LocalPlayer.Transform;
        if (!Landing.Valid(transform.position)) { Show("当前位置异常，已取消。"); return; }
        var from = new Origin(transform.position, transform.rotation);
        if (Move(to, from.Rotation, from, $"已到达 {target.Name} 身边。可在 {_panelKey} 面板返回原位。") &&
            _invite?.Sender == target.Key) _invite = null;
    }

    private void Return()
    {
        if (_origin == null) { Show("本次联机没有可返回的记录。"); return; }
        if (!CanMove()) return;
        if (!Landing.ReturnPoint(_origin.Position, out var to))
        {
            Show("原位置已被占用或尚未加载，已保留返回记录。");
            return;
        }
        Move(to, _origin.Rotation, null, "已返回传送前的位置附近。");
    }

    private bool Move(Vector3 to, Quaternion rotation, Origin returnTo, string success)
    {
        if (!Landing.Valid(to)) throw new InvalidOperationException("Invalid destination");
        var start = LocalPlayer.Transform.position;
        if (!Landing.Valid(start)) { Show("当前位置异常，已取消。"); return false; }
        if (Vector3.Distance(start, to) < 0.5f) { Show("你已经在目标位置附近。"); return false; }
        var trip = new Trip(start, returnTo, to, Time.unscaledTime, success);
        ClosePanel();
        LocalPlayer.CheckCaveForcedEnter(to, true);
        LocalPlayer.TeleportTo(to, rotation);
        _pending = trip;
        _nextMove = Time.unscaledTime + Rules.MoveDelay;
        return true;
    }

    private void CheckArrival()
    {
        var trip = _pending;
        if (trip == null) return;
        float elapsed = Time.unscaledTime - trip.Started;
        if (elapsed < 0.3f) return;
        float tolerance = Math.Min(2f, Vector3.Distance(trip.Start, trip.To) * 0.75f);
        if (Vector3.Distance(LocalPlayer.Transform.position, trip.To) <= tolerance)
        {
            _pending = null;
            _origin = trip.ReturnTo;
            Show(trip.Success);
        }
        else if (elapsed >= 3f)
        {
            _pending = null;
            Show("未能确认到达，房间可能限制了传送。原返回记录未更改。", 5);
        }
    }

    private void SendInvite(Member target, bool broadcast)
    {
        if (Time.unscaledTime < _nextInvite) { Show("邀请冷却中，8 秒内只能发送一次。"); return; }
        if (LocalPlayer.InWater || !Landing.Near(LocalPlayer.Transform.position, true, out var spot))
        {
            Show("请先站到开阔、干燥的平地，身边要留出空间。");
            return;
        }
        var command = Rules.Command((int)spot.x, (int)spot.y, (int)spot.z);
        var text = Rules.Message(target.Key.Id, target.Name, command);
        if (!broadcast)
        {
            if (!BoltNetwork.isServer)
            {
                if (_open) _preview = new Preview(target.Key, target.Name, command);
                else Show($"未发送。集合指令：{command}\nShift+F10 将在公共聊天发送坐标。", 8);
                return;
            }
            // Only use a connection associated with the selected player. Never fall back to a broadcast.
            var connection = target.Entity.controller ?? target.Entity.source;
            if (connection == null)
            {
                Show($"无法私聊，未发送。集合指令：{command}", 8);
                return;
            }
            NetUtils.SendChatMessage(LocalPlayer.Entity.networkId, text, "orange", connection);
        }
        else
        {
            var hud = HudGui._instance;
            if (hud == null || hud.Chatbox == null) { Show("聊天框尚未就绪，未发送。"); return; }
            hud.Chatbox.SendLine(text);
        }
        _nextInvite = Time.unscaledTime + Rules.SendDelay;
        Show($"已提交{(broadcast ? "公共" : "私人")}邀请：{target.Name}。由对方决定是否前往。", 5);
    }

    private bool HasInvitation => _invite != null && Time.unscaledTime < _invite.Expires;

    private static void OnChat(ChatEvent __0)
    {
        var mod = _instance;
        if (mod == null || __0 == null) return;
        try
        {
            string text = __0.Message;
            if (text == null || text.Length > 180 || !text.Contains("[集合#", StringComparison.Ordinal)) return;
            if ((!LocalPlayer.IsInWorld && !mod._open) || !mod.Ready(false) || mod.HasInvitation ||
                !Rules.AddressedTo(text, mod._self.Value.Id)) return;
            ulong sender = __0.Sender.PackedValue;
            if (sender == mod._self.Value.Id) return;
            mod.Refresh();
            var player = mod._members.Find(m => m.Key.Id == sender);
            if (player == null) return;
            // Store only the live player identity. Never run a console command from a chat message.
            mod._invite = new Invite(player.Key, player.Name, Time.unscaledTime + Rules.InvitationLifetime);
            mod.Show($"{player.Name} 邀你到身边。30 秒内打开 {mod._panelKey} 面板接受或忽略。", 9);
        }
        catch (Exception error) { mod.Report(error); }
    }
}
