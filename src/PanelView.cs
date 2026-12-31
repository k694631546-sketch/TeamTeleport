using System;
using System.Collections.Generic;
using UnityEngine;
using ButtonKey = UnityEngine.InputSystem.Key;

namespace TeamTeleport;

public sealed partial class TeamTeleportMod
{
    private const float Width = 754;
    private const int Pitch = 62;
    private const TextAnchor Left = TextAnchor.MiddleLeft, Center = TextAnchor.MiddleCenter, Right = TextAnchor.MiddleRight;
    private static readonly Color Paper = Ink(0xF0F7F5), Muted = Ink(0xA0B5B8), Mint = Ink(0x66E2BB),
        Coal = Ink(0x0B251F), Soft = Ink(0x283B42), Amber = Ink(0xFFC587), Faint = Ink(0x72898D);
    private readonly Dictionary<(int, TextAnchor, bool), GUIStyle> _styles = new();
    private Font _font;
    private GUIContent _measure;
    private float _scale, _left, _top;
    private EventType _eventType;
    private Vector2 _mouse;
    private string _hoverText;

    private static Color Ink(int rgb, float alpha = 1f) =>
        new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

    private void ReleaseFont()
    {
        _styles.Clear();
        if (_font != null) UnityEngine.Object.Destroy(_font);
        _font = null;
        _measure = null;
    }

    private GUIStyle Style(int size, TextAnchor align, bool bold)
    {
        if (_font == null)
        {
            _font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 18);
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont("SimHei", 18);
            if (_font == null) throw new InvalidOperationException("Chinese UI font unavailable");
            _font.hideFlags = HideFlags.HideAndDontSave;
            _styles.Clear();
            _measure = new GUIContent();
        }
        int px = Math.Max(10, (int)MathF.Round(size * _scale));
        var key = (px, align, bold);
        if (_styles.TryGetValue(key, out var style)) return style;
        style = new GUIStyle { font = _font, fontSize = px, alignment = align,
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, wordWrap = false,
            richText = false, clipping = TextClipping.Clip };
        style.normal.textColor = Color.white;
        return _styles[key] = style;
    }

    private Rect Box(float x, float y, float width, float height) =>
        new(MathF.Round(_left + x * _scale), MathF.Round(_top + y * _scale),
            MathF.Round(width * _scale), MathF.Round(height * _scale));

    private void Fill(Rect area, Color color, float radius = 0)
    {
        if (_eventType != EventType.Repaint) return;
        GUI.color = Color.white;
        GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius * _scale);
    }

    private void Label(Rect area, string text, int size, Color color, TextAnchor align = Left, bool bold = false)
    {
        if (_eventType != EventType.Repaint || string.IsNullOrEmpty(text)) return;
        var style = Style(size, align, bold);
        GUI.color = color;
        GUI.Label(area, text, style);
    }

    private void NameLabel(Rect area, string name, bool bold = false)
    {
        if (_eventType != EventType.Repaint) return;
        var style = Style(19, Left, bold);
        _measure.text = name;
        if (style.CalcSize(_measure).x > area.width)
        {
            if (area.Contains(_mouse)) _hoverText = name;
            int n = name.Length;
            do
            {
                n--;
                if (n > 0 && char.IsLowSurrogate(name[n])) n--;
                _measure.text = name[..n] + "…";
            } while (n > 0 && style.CalcSize(_measure).x > area.width);
            name = _measure.text;
        }
        Label(area, name, 19, Paper, Left, bold);
    }

    private void Button(Rect area, string text, Click click, bool enabled = true, bool primary = false,
        bool secondary = false, int size = 16)
    {
        bool over = enabled && area.Contains(_mouse);
        if (over && _eventType == EventType.MouseDown) _pressed = click;
        // Test both the operation and the exact (network id, native entity) at mouse release.
        if (over && _eventType == EventType.MouseUp && _pressed == click && !_queued.HasValue) _queued = click;
        if (_eventType != EventType.Repaint) return;
        var bg = !enabled ? Ink(0x1D2C32) : over && _pressed == click ? Ink(0x409F87) :
            primary ? (over ? Ink(0x93F5D5) : Mint) : secondary ? (over ? Ink(0x2A6157) : Ink(0x1B453F)) :
            over ? Ink(0x3B5259) : Soft;
        Fill(area, bg, 8);
        Label(area, text, size, !enabled ? Faint : primary ? Coal : secondary ? Mint : Paper, Center, primary || secondary);
    }

    private void DrawPanel()
    {
        if (!_open) return;
        try
        {
            var e = Event.current;
            if (e == null) return;
            _eventType = e.type;
            bool clickEvent = _eventType is EventType.MouseDown or EventType.MouseUp;
            if (_eventType != EventType.Repaint && _eventType != EventType.ScrollWheel && !clickEvent) return;
            if (clickEvent && e.button != 0) return;
            _mouse = e.mousePosition;
            _hoverText = null;
            if (_eventType == EventType.MouseDown) _pressed = null;
            var previous = GUI.color;
            var content = GUI.contentColor;
            int depth = GUI.depth;
            try
            {
                GUI.depth = -500;
                GUI.contentColor = Color.white;
                DrawWindow();
                if (_eventType == EventType.ScrollWheel && !_binding && _preview == null && e.delta.y != 0)
                    _queued ??= new Click(e.delta.y > 0 ? Op.Next : Op.Prev);
                if (_eventType == EventType.MouseUp) _pressed = null;
                if (clickEvent || _eventType == EventType.ScrollWheel) e.Use();
            }
            finally { GUI.depth = depth; GUI.color = previous; GUI.contentColor = content; }
        }
        catch (Exception ex) { ClosePanel(); Report(ex); }
    }

    private void DrawWindow()
    {
        int first = _page * PageSize;
        int count = Math.Min(PageSize, _rows.Count - first);
        // Keep pagination controls stationary while switching pages, including a short last page.
        int footer = 165 + (Pages > 1 ? PageSize : Math.Max(1, count)) * Pitch + (Pages > 1 ? 48 : 0);
        int height = footer + 94;
        _scale = Math.Min(Math.Min(Screen.width / (Width + 42f), Screen.height / (height + 40f)),
            Math.Clamp(Screen.height / 1020f, 0.87f, 2.2f));
        _left = (Screen.width - Width * _scale) * 0.5f;
        _top = (Screen.height - height * _scale) * 0.5f;
        Fill(new Rect(0, 0, Screen.width, Screen.height), Ink(0x030A0F, 0.42f));
        Fill(Box(-6, 5, Width + 12, height + 6), Ink(0x02070B, 0.32f), 23);
        Fill(Box(-1, -1, Width + 2, height + 2), Ink(0x3D555A), 18);
        Fill(Box(0, 0, Width, height), Ink(0x101D23, 0.995f), 17);
        // Compass mark and live room summary.
        Fill(Box(24, 22, 48, 48), Ink(0x1A3F39), 13);
        Fill(Box(35, 33, 26, 26), Mint, 13);
        Fill(Box(38, 36, 20, 20), Ink(0x1A3F39), 10);
        Fill(Box(44, 42, 8, 8), Mint, 4);
        Fill(Box(47, 29, 2, 7), Mint); Fill(Box(47, 56, 2, 7), Mint);
        Fill(Box(31, 45, 7, 2), Mint); Fill(Box(58, 45, 7, 2), Mint);
        Label(Box(88, 13, 250, 38), "队友传送", 26, Paper, Left, true);
        Fill(Box(90, 61, 8, 8), _allowed ? Mint : Amber, 4);
        Label(Box(106, 52, 290, 25), $"{_rows.Count + 1} 人在线   /   {(_host ? "房主" : "客机")}   /   {(_allowed ? "实时更新" : "房间限制传送")}", 15, Muted);
        bool free = !_binding && _preview == null;
        if (_panelKey != ButtonKey.F9 || _binding)
            Button(Box(397, 26, 102, 38), "恢复 F9", new(Op.Default), _preview == null);
        Button(Box(509, 26, 166, 38), _binding ? "等待按键…" : $"改键   {_panelKey}", new(Op.Bind), free);
        Button(Box(688, 26, 42, 38), "×", new(Op.Close), size: 24);
        Fill(Box(24, 89, 706, 1), Soft);

        Fill(Box(24, 103, 706, 54), Ink(0x1A3035), 10);
        Fill(Box(36, 115, 38, 30), Ink(0x245048), 7);
        Label(Box(36, 115, 38, 30), "我", 16, Mint, Center, true);
        NameLabel(Box(89, 103, 377, 54), _myName, true);
        Button(Box(520, 111, 198, 38), "返回原位", new(Op.Back), free && _allowed && _origin != null && _pending == null);
        if (count == 0) Label(Box(24, 165, 706, 54), "暂无其他在线队友，加入后会自动显示。", 17, Muted, Center);
        for (int i = 0; i < count; i++)
        {
            int index = first + i;
            var row = _rows[index];
            int y = 165 + i * Pitch;
            var rect = Box(24, y, 706, 54);
            Fill(rect, rect.Contains(_mouse) ? Ink(0x23363C) : Ink(0x192930), 10);
            if (_selected == row.Who) Fill(Box(24, y + 12, 3, 30), Mint, 2);
            Label(Box(36, y, 38, 54), $"{index + 1:00}", 15, Muted, Center);
            NameLabel(Box(89, y, 298, 54), row.Name);
            Label(Box(389, y, 107, 54), row.Distance, 16, Muted, Right);
            bool active = free && _allowed && row.Ready && _pending == null;
            Button(Box(520, y + 8, 94, 38), "过去", new(Op.Visit, row.Who), active, primary: true, size: 17);
            Button(Box(624, y + 8, 94, 38), "过来", new(Op.Invite, row.Who), active, secondary: true, size: 17);
        }
        if (Pages > 1)
        {
            Label(Box(36, footer - 48, 300, 35), $"第 {_page + 1} / {Pages} 页   ·   滚轮翻页", 15, Muted);
            Button(Box(520, footer - 48, 94, 35), "上一页", new(Op.Prev), free && _page > 0);
            Button(Box(624, footer - 48, 94, 35), "下一页", new(Op.Next), free && _page + 1 < Pages);
        }
        Fill(Box(24, footer + 3, 706, 1), Soft);
        DrawFooter(footer + 12);
    }

    private void DrawFooter(int y)
    {
        bool notice = Time.unscaledTime < _noticeUntil;
        if (_binding)
        {
            Label(Box(30, y, 535, 32), "按下新的面板快捷键", 18, Mint, Left, true);
            Label(Box(30, y + 31, 550, 28), notice ? _notice : "F2–F12、字母、数字或导航键。请避开游戏和其他模组按键。", 15, Muted);
            Button(Box(615, y + 12, 103, 38), "取消", new(Op.Cancel));
        }
        else if (_preview != null)
        {
            Label(Box(30, y, 433, 32), $"邀请 {Rules.DisplayName(_preview.Name, 15)} 过来？", 17, Amber, Left, true);
            Label(Box(30, y + 31, 435, 28), $"全房间可见坐标：{_preview.Command}", 15, Paper);
            Button(Box(478, y + 12, 96, 38), "取消", new(Op.Cancel));
            Button(Box(584, y + 12, 134, 38), "公开发送", new(Op.Broadcast, _preview.Who), _allowed, primary: true);
        }
        else if (HasInvitation)
        {
            int remaining = (int)Math.Ceiling(_invite.Expires - Time.unscaledTime);
            Label(Box(30, y, 470, 32), $"{Rules.DisplayName(_invite.Name, 16)} 邀你过去  ·  {remaining} 秒", 17, Mint);
            Label(Box(30, y + 31, 475, 28), notice && !_notice.Contains("邀你到身边") ? _notice : "接受后，你将传送到对方身边。", 15, Muted);
            Button(Box(520, y + 12, 94, 38), "忽略", new(Op.Ignore, _invite.Sender));
            Button(Box(624, y + 12, 94, 38), "接受", new(Op.Accept, _invite.Sender), _allowed, primary: true);
        }
        else
        {
            string hint = !_allowed ? "当前房间未允许传送，请联系房主。" : _pending != null ? "正在确认传送结果…" :
                _host ? "「过去」前往队友身边，「过来」私聊邀请对方。" : "「过去」前往队友身边，「过来」先预览，确认后公开邀请。";
            Label(Box(30, y, 694, 32), _hoverText ?? (notice ? _notice : hint), 16, _hoverText != null || notice ? Mint : Paper);
            string reminder = Time.unscaledTime < _nextInvite ? $"邀请冷却 {Math.Ceiling(_nextInvite - Time.unscaledTime)} 秒" : "集合邀请需对方同意";
            Label(Box(30, y + 32, 455, 27), reminder, 15, Muted);
            Label(Box(470, y + 32, 254, 27), $"{_panelKey}  /  Esc   关闭面板", 15, Muted, Right);
        }
    }
}
