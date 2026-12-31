using System;
using System.Collections.Generic;
using System.IO;
using RedLoader;
using RedLoader.Utils;
using Sons.Gameplay.GameSetup;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.InputSystem;
using ButtonKey = UnityEngine.InputSystem.Key;

namespace TeamTeleport;

public sealed partial class TeamTeleportMod
{
    private const int PageSize = 7;
    private const float RefreshPeriod = 0.35f;
    private enum Op { Close, Bind, Default, Cancel, Prev, Next, Visit, Invite, Broadcast, Back, Accept, Ignore }
    private readonly record struct Click(Op Action, Key? Target = null);
    private sealed record Row(Key Who, string Name, string Distance, bool Ready);
    private sealed record Preview(Key Who, string Name, string Command);

    // The renderer only sees snapshots, never live Unity objects or a mutable player index.
    private readonly List<Row> _rows = new();
    private bool _open, _binding, _wasVisible, _allowed, _host;
    private CursorLockMode _oldLock;
    private Click? _pressed, _queued;
    private Preview _preview;
    private int _page;
    private float _nextList, _noticeUntil;
    private string _myName, _notice;
    private int Pages => Math.Max(1, (_rows.Count + PageSize - 1) / PageSize);
    private ButtonKey _panelKey = ButtonKey.F9;
    private static string BindingFile => Path.Combine(LoaderEnvironment.UserDataDirectory, "TeamTeleport", "panel-key.txt");

    private static bool Supported(ButtonKey key) => key is
        >= ButtonKey.F2 and <= ButtonKey.F12 or >= ButtonKey.A and <= ButtonKey.Z or
        >= ButtonKey.Digit1 and <= ButtonKey.Digit0 or >= ButtonKey.Numpad0 and <= ButtonKey.Numpad9 or
        ButtonKey.Home or ButtonKey.End or ButtonKey.Insert or ButtonKey.Delete or ButtonKey.PageDown or ButtonKey.PageUp;

    private void LoadBinding()
    {
        _panelKey = ButtonKey.F9;
        try
        {
            if (!File.Exists(BindingFile)) return;
            var value = File.ReadAllText(BindingFile).Trim();
            if (Enum.TryParse<ButtonKey>(value, true, out var key) && Supported(key) &&
                string.Equals(key.ToString(), value, StringComparison.OrdinalIgnoreCase)) _panelKey = key;
            else RLog.Warning("[TeamTeleport] Invalid panel shortcut; using F9.");
        }
        catch (Exception ex) { RLog.Warning("[TeamTeleport] Cannot read shortcut: " + ex.Message); }
    }

    private void Rebind(ButtonKey key)
    {
        if (!Supported(key)) { Show("请选择 F2–F12、字母、数字或导航键。"); return; }
        _binding = false;
        try
        {
            var path = BindingFile;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path + ".tmp", key.ToString());
            File.Move(path + ".tmp", path, true);
            _panelKey = key;
            var note = key is ButtonKey.F8 or ButtonKey.F10 or ButtonKey.F11 ? "，已替代该键原来的快捷操作" : "";
            Show($"面板快捷键已保存为 {key}{note}。");
        }
        catch (Exception ex)
        {
            RLog.Warning("[TeamTeleport] Cannot save shortcut: " + ex.Message);
            Show($"无法保存按键，仍使用 {_panelKey}。请检查 UserData 写入权限。");
        }
    }

    private bool TogglePressed(Keyboard keys) => _panelKey == ButtonKey.F9
        ? keys.f9Key.wasPressedThisFrame : keys[_panelKey].wasPressedThisFrame;

    private void OpenPanel()
    {
        Snapshot();
        _page = Math.Max(0, _rows.FindIndex(row => row.Who == _selected)) / PageSize;
        _oldLock = Cursor.lockState;
        _wasVisible = Cursor.visible;
        _open = true;
        SonsTools.MenuMode(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ClosePanel()
    {
        if (!_open) return;
        _open = _binding = false;
        _queued = _pressed = null;
        _preview = null;
        _noticeUntil = 0;
        _rows.Clear();
        try
        {
            // Do not release a real console or re-lock the pointer over another game's menu.
            if (GameState.IsInConsole) return;
            SonsTools.MenuMode(false);
            if (OtherMenu()) return;
            Cursor.lockState = _oldLock;
            Cursor.visible = _wasVisible;
        }
        catch (Exception ex) { RLog.Warning("[TeamTeleport] Closing panel: " + ex.Message); }
    }

    private void Snapshot()
    {
        _nextList = Time.unscaledTime + RefreshPeriod;
        _host = BoltNetwork.isServer;
        _allowed = GameSetupManager.GetMultiplayerCheatsSetting();
        _myName = LocalPlayer.Entity.TryFindState<IPlayerState>(out var state) && state != null &&
            !string.IsNullOrWhiteSpace(state.name) ? Rules.DisplayName(state.name, 64) : "本地玩家";
        Refresh();
        _rows.Clear();
        var here = LocalPlayer.Transform.position;
        foreach (var member in _members)
        {
            var pos = member.Ready ? member.Entity.transform.position : default;
            string distance = !member.Ready ? "同步中" : Landing.Valid(pos) && Landing.Valid(here)
                ? $"{Vector3.Distance(here, pos):F0} 米" : "位置未知";
            _rows.Add(new Row(member.Key, member.Name, distance, member.Ready));
        }
        _page = Math.Min(_page, Pages - 1);
        if (_preview != null && !_rows.Exists(row => row.Who == _preview.Who && row.Ready))
        {
            _preview = null;
            Show("队友已离开或正在重连，未发送邀请。");
        }
        if (_invite != null && (!HasInvitation || !_rows.Exists(row => row.Who == _invite.Sender))) _invite = null;
    }

    private void UpdatePanel(Keyboard keys)
    {
        if (OtherMenu() || !Ready(false) || !_open) { ClosePanel(); return; }
        if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
        if (!Cursor.visible) Cursor.visible = true;
        if (_pending != null) CheckArrival();
        if (keys != null && keys.escapeKey.wasPressedThisFrame)
        {
            _queued = _pressed = null;
            if (_binding || _preview != null) { _binding = false; _preview = null; }
            else ClosePanel();
            return;
        }
        if (keys != null && !_binding && TogglePressed(keys)) { ClosePanel(); return; }
        if (_binding && keys != null)
        {
            var all = keys.allKeys;
            for (int i = 0; i < all.Count; i++)
            {
                var button = all[i];
                if (!button.wasPressedThisFrame) continue;
                _queued = _pressed = null;
                Rebind(button.keyCode);
                return;
            }
        }
        // Process on Update, not during IMGUI layout/repaint. Each click is consumed exactly once.
        if (_queued is Click click)
        {
            _queued = null;
            switch (click.Action)
            {
                case Op.Close: ClosePanel(); return;
                case Op.Cancel: _binding = false; _preview = null; _noticeUntil = 0; break;
                case Op.Bind: _binding = true; _noticeUntil = 0; break;
                case Op.Default: Rebind(ButtonKey.F9); break;
                case Op.Prev: _page = Math.Max(0, _page - 1); break;
                case Op.Next: _page = Math.Min(Pages - 1, _page + 1); break;
                case Op.Broadcast:
                    if (_preview == null || click.Target != _preview.Who) break;
                    _preview = null;
                    Execute(click.Action, click.Target);
                    break;
                default:
                    if (!_binding && _preview == null)
                    {
                        // As in v1, run the game's eligibility check in gameplay mode, not in our console input state.
                        bool travel = click.Action is Op.Visit or Op.Back or Op.Accept;
                        if (travel) SonsTools.MenuMode(false);
                        try { Execute(click.Action, click.Target); }
                        finally { if (travel && _open) SonsTools.MenuMode(true); }
                    }
                    break;
            }
        }
        if (_open && Time.unscaledTime >= _nextList) Snapshot();
    }
}
