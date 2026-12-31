using HarmonyLib;
using RedLoader;
using Sons.Gameplay.GameSetup;
using SonsSdk;
using SonsSdk.Networking;
using TeamTeleport;
using TheForest;
using TheForest.UI.Multiplayer;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.InputSystem;

var tested = 0;
void Check(bool condition, string description)
{
    if (!condition) throw new Exception($"FAIL: {description} | last notification: {SonsTools.Last}");
    Console.WriteLine($"{++tested,2} PASS {description}");
}

var mod = new TeamTeleportMod();
var roster = PlayerTracker.Instance.AllPlayerEntities;
var publicChat = HudGui._instance.Chatbox.Broadcasts;
BoltEntity Player(int id, string name, int x) => new()
{
    networkId = new((ulong)id), Pointer = new IntPtr(id + 100), State = new() { name = name },
    transform = new() { position = new(x, 10.12f, 40), rotation = new(id) }
};
void Tick(float elapsed = 0)
{
    Time.unscaledTime += elapsed;
    mod.OnUpdate();
}
void Tap(Key key, bool shift = false)
{
    var kb = Keyboard.current = new();
    kb[key].wasPressedThisFrame = true;
    kb.rightShiftKey.isPressed = shift;
    SonsTools.Last = "";
    Tick();
    Keyboard.current = new();
}
void Press(int number, bool shift = false) => Tap(Enum.Parse<Key>($"F{number}"), shift);
void Mouse(EventType type, Vector2 at = default, float scroll = 0)
{
    if (type == EventType.Repaint) GUI.Frame.Clear();
    Event.current = new() { type = type, mousePosition = at, delta = new(0, scroll) };
    GlobalEvents.OnGUI.Callback();
}
Paint[] Labels()
{
    Mouse(EventType.Repaint);
    return GUI.Frame.Where(p => p.Text != null).ToArray();
}
bool Has(string text) => Labels().Any(p => p.Text.Contains(text, StringComparison.Ordinal));
Vector2 Button(string text, int index = 0) => Labels().Where(p => p.Text == text).ElementAt(index).Box.Center;
void Click(string text, int index = 0)
{
    var center = Button(text, index);
    Mouse(EventType.MouseDown, center); Mouse(EventType.MouseUp, center); Tick();
}
bool Says(string part) => SonsTools.Last.Contains(part, StringComparison.Ordinal);
void Deliver(BoltEntity sender, string text) => Harmony.Receive(new ChatEvent { Sender = sender.networkId, Message = text });

var me = LocalPlayer.Entity = Player(1, "Me", 10);
var alice = Player(2, "Alice", 100);
var bob = Player(3, "Bob", -30);
var start = me.transform.position;
var aliceStart = alice.transform.position;
var bobStart = bob.transform.position;
mod.StartTestWorld();
Check(!Rules.InWorld(float.NaN, 0, 0) && !Rules.InWorld(1, float.NegativeInfinity, 1) &&
    !Rules.InWorld(0, 0, 0) && !Rules.InWorld(10000, 0, -2), "nonfinite, sentinel and out-of-range coordinates");
Check(Rules.DisplayName(" <A>\n\u202e[B]") == "AB" && Rules.DisplayName("a😄", 2) == "a", "sanitize names and preserve whole characters");
Check(Rules.Command(-4, 10, 30) == "goto -4 10 30", "integer command format");
Check(!Rules.IsFloor(0.6f, 0) && !Rules.IsFloor(1, 1) && !Rules.IsFloor(1, -3), "reject steep or vertically separated floor");
Check(Landing.Near(new(10.3f, 10.3f, -40.43f), true, out var rounded) && rounded == new Vector3(12, 11, -40), "probe integer command destination");
BoltNetwork.isRunning = false;
Press(8); Check(Says("多人"), "offline world");
BoltNetwork.isRunning = true;
roster.Add(me);
Press(8); Check(Says("暂无"), "exclude local player");
var left = Player(4, "left", 200); left.isAttached = false;
roster.AddRange(new[] { bob, null, alice, left, alice });
Press(8); Check(Says("1/2") && Says("Alice"), "deduplicate and sort active peers");
Press(8, true); Check(Says("2/2") && Says("Bob"), "cycle backward");
Press(8); Check(Says("Alice"), "cycle forward");
ChatBox.IsChatOpen = true; Press(9); ChatBox.IsChatOpen = false;
Sons.Input.InputSystem.Blocked = InputState.Menu; Press(9); Sons.Input.InputSystem.Blocked = null;
LocalPlayer.IsInInventory = true; Press(9); LocalPlayer.IsInInventory = false;
GameState.IsPlayerControllable = false; Press(9); GameState.IsPlayerControllable = true;
Check(!SonsTools.Menu && !Has("队友传送") && LocalPlayer.Requests == 0 && SonsTools.Last == "", "ignore chat, menu, inventory and console input");
Press(9);
Check(Has("队友传送") && Has("3 人在线") && Has("Me") && Has("Alice") && Has("Bob") && Has("90 米") &&
    Labels().Count(x => x.Text == "过去") == 2 && Labels().Count(x => x.Text == "过来") == 2 && LocalPlayer.Requests == 0,
    "F9 shows self, distinct peers, distances and actions instead of moving");
Check(SonsTools.Menu && Cursor.visible && Cursor.lockState == CursorLockMode.None, "open menu and free cursor");
Click("改键   F9"); Tap(Key.F1);
Check(Has("请选择") && Has("等待按键"), "reject F1 without losing binding");
Tap(Key.Escape); Check(Has("改键   F9"), "Esc cancels key capture only");
Click("改键   F9"); Tap(Key.K);
Check(Has("改键   K") && Has("已保存") && Has("恢复 F9"), "capture and save a new key");
Press(9); Check(Has("队友传送"), "old shortcut does not toggle");
Tap(Key.K); Check(!Has("队友传送") && !Cursor.visible && Cursor.lockState == CursorLockMode.Locked && !SonsTools.Menu, "new key closes and restores cursor");
mod.StopTestWorld(); mod = new TeamTeleportMod(); mod.StartTestWorld(); Press(9);
Check(!Has("队友传送"), "old binding remains inactive after restart");
Tap(Key.K); Check(Has("改键   K"), "saved key opens after restart");
Click("恢复 F9"); Check(Has("改键   F9"), "restore F9 from panel");
var extra = Player(5, "云杉", 85); roster.Add(extra); Tick(0.4f);
Check(Has("云杉") && Has("4 人在线"), "new player appears on automatic refresh");
extra.State.name = "小林"; extra.transform.position = new(51, 10.12f, 40); Tick(0.4f);
Check(Has("小林") && Has("41 米") && !Has("云杉"), "rename and distance refresh");
var held = Button("过去"); Mouse(EventType.MouseDown, held);
alice.isAttached = false; Tick(0.4f); Mouse(EventType.MouseUp, Button("过去")); Tick();
Check(!Has("Alice") && Has("Bob") && LocalPlayer.Requests == 0, "leaving between mouse down and up cannot retarget a click");
alice.isAttached = true; roster.Remove(extra); Tick(0.4f);
var extras = Enumerable.Range(6, 9).Select(i => Player(i, $"成员{i}", i * 11)).ToList();
roster.AddRange(extras); Tick(0.4f);
Check(Has("12 人在线") && Has("1 / 2 页") && Labels().Count(x => x.Text == "过去") == 7, "large roster paginates");
var nextButton = Button("下一页"); Click("下一页");
Check(Has("成员14") && Has("2 / 2 页") && Button("下一页") == nextButton, "last page reachable and controls stay put");
Mouse(EventType.ScrollWheel, default, -1); Tick();
Check(Has("Alice") && Has("1 / 2 页"), "scroll wheel navigates roster");
foreach (var (w,h) in new[] { (960,540), (1280,720), (2560,1440), (3840,2160) })
{
    Screen.width = w; Screen.height = h;
    Check(Labels().All(p => p.Box.x >= 0 && p.Box.y >= 0 && p.Box.x + p.Box.width <= w && p.Box.y + p.Box.height <= h), $"all labels inside {w}x{h}");
}
Screen.width = 1920; Screen.height = 1080;
Click("下一页"); roster.RemoveAll(extras.Contains); Tick(0.4f);
Check(Has("Alice") && !Has("下一页"), "shrinking list clamps page");
alice.State.name = "森林中的队友名字非常非常长而且不应该把按钮挤出面板"; Tick(0.4f);
Check(Has("…") && Labels().Count(p => p.Text == "过来") == 2, "long names ellipsize without displacing buttons");
alice.State.name = "Alice"; Tick(0.4f);
LocalPlayer.IsInWorld = false; Press(9); LocalPlayer.IsInWorld = true;
Check(!SonsTools.Menu && !Has("队友传送"), "close even when menu suspends in-world updates");
GameSetupManager.Allowed = false;
Press(9); Click("过去"); Click("过来");
Check(Has("房间限制传送") && !Has("公开发送") && LocalPlayer.Requests == 0, "restricted room shows disabled buttons");
Press(9); Press(10, true); Press(11);
Check(LocalPlayer.Requests == 0 && publicChat.Count == 0 && Says("房间"), "deny moves and invites when cheats disabled");
GameSetupManager.Allowed = true;
Press(9); DebugConsole.Allowed = false; Click("过去"); DebugConsole.Allowed = true;
me.State.Dying = 1; Click("过去"); me.State.Dying = 0;
alice.State.inWater = true; Click("过去"); alice.State.inWater = false;
alice.State.zipLineAttach = true; Click("过去"); alice.State.zipLineAttach = false;
Check(LocalPlayer.Requests == 0 && SonsTools.Menu && Has("滑索"), "unavailable player or target; panel remains usable");
Physics.Probes = 0; Physics.NoGround = true; Click("过去"); Physics.NoGround = false;
Check(LocalPlayer.Requests == 0 && Physics.Probes == 16, "no fallback to unsafe unloaded terrain");
Physics.Occupied = true; Click("过去"); Physics.Occupied = false;
Physics.Wall = true; Click("过去"); Physics.Wall = false;
Physics.NormalY = 0.4f; Click("过去"); Physics.NormalY = 1;
Check(LocalPlayer.Requests == 0, "capsule, wall and slope rejection");
alice.Pointer = new IntPtr(400); Click("过去");
Check(LocalPlayer.Requests == 0 && Has("重新选择"), "reused network ID requires fresh selection");
Tick(0.4f); Click("过去");
Check(!Has("队友传送") && !SonsTools.Menu && !Cursor.visible, "travel releases menu input");
Check(LocalPlayer.Requests == 1 && !Says("已到达") && Vector3.Distance(me.transform.position, aliceStart) < 2, "guest local move, wait for confirmation");
Press(11); Check(Says("确认"), "block re-entrant move");
Tick(0.4f); Check(Says("已到达"), "confirm successful move");
Press(11); Check(LocalPlayer.Requests == 1 && Says("冷却"), "move cooldown");
Tick(2); LocalPlayer.Reject = true; Press(9); Click("过去", 1); Tick(3.2f); LocalPlayer.Reject = false;
Check(Says("未能确认"), "server correction does not report success");
Physics.NoGround = true; Press(11); Physics.NoGround = false;
Check(Says("保留"), "blocked return keeps previous origin");
me.transform.rotation = new(900); Press(9); Click("返回原位"); Tick(2);
Check(Says("已返回") && Vector3.Distance(me.transform.position, start) < 0.01f && me.transform.rotation.Id == 1, "restore position and rotation after failed second trip");
Press(11); Check(Says("没有可返回"), "one-shot return");
Press(10); Check(publicChat.Count == 0 && Says("goto") && Says("未发送"), "guest preview is private");
Press(9); Click("过来", 1);
Check(Has("全房间可见坐标") && Has("公开发送") && Has("Bob") && publicChat.Count == 0, "guest must confirm broadcasting");
Click("取消"); Check(!Has("公开发送") && publicChat.Count == 0, "cancel a public invite");
Click("过来", 1); bob.isAttached = false; Tick(0.4f);
Check(!Has("公开发送") && Has("未发送") && publicChat.Count == 0, "preview cancels on leave");
bob.isAttached = true; Tick(0.4f); Click("过来", 1); Click("公开发送"); Click("×"); Press(10, true);
Check(publicChat.Count == 1 && Rules.AddressedTo(publicChat[0], 3) && Says("冷却"), "explicit public send and send cooldown");
Tick(8); BoltNetwork.isServer = true; Press(10);
Check(NetUtils.Sent.Count == 0 && publicChat.Count == 1 && Says("未发送"), "missing private connection never broadcasts");
bob.controller = new object(); Press(9); Click("过来", 1); Tap(Key.Escape);
Check(NetUtils.Sent.Count == 1 && NetUtils.Sent[0].Receiver == bob.controller && Rules.AddressedTo(NetUtils.Sent[0].Text, 3), "host directs colored invite to selected peer");
var invite = Rules.Message(1, "Me", "goto 9100 99 23");
int before = LocalPlayer.Requests;
Deliver(alice, publicChat[0]); Deliver(me, invite); Deliver(left, invite); Press(9, true);
Check(Says("没有有效") && LocalPlayer.Requests == before, "ignore invitation for another player, self or detached sender");
Deliver(alice, invite); Check(LocalPlayer.Requests == before && Says("Alice"), "no automatic moves from chat");
Press(9); Click("忽略"); Press(9); Press(9, true); Check(Says("没有有效"), "decline an invite");
Deliver(alice, invite); Tick(30); Press(9, true); Check(Says("没有有效"), "invitation expiry");
Deliver(alice, $"<color=orange>{invite}</color>"); Deliver(bob, invite);
GameSetupManager.Allowed = false; Press(9, true); GameSetupManager.Allowed = true;
Check(LocalPlayer.Requests == before && Says("房间"), "acceptance also respects room permission");
Press(9); Click("接受"); Tick(2);
Check(Says("Alice") && Vector3.Distance(me.transform.position, aliceStart) < 2, "host accepts original sender, not arbitrary chat coordinates or later sender");
Press(9, true); Check(Says("没有有效"), "no replay after acceptance");
Press(9); LocalPlayer.IsInWorld = false; Deliver(bob, invite); LocalPlayer.IsInWorld = true;
Check(Has("Bob 邀你过去") && Has("接受"), "receive invite with panel open even during menu input");
SdkEvents.OnWorldExited.Callback(); Press(11); bool cleared = Says("没有可返回");
Press(9, true); cleared &= Says("没有有效"); Press(10);
Check(cleared && Says("选择") && !SonsTools.Menu && !Cursor.visible, "clear cursor, return, invitation and selection on world exit");
Check(alice.transform.position == aliceStart && bob.transform.position == bobStart, "only the local player moves");
roster.Clear(); roster.Add(me); Press(9);
Check(Has("1 人在线") && Has("暂无其他在线") && Has("Me"), "self remains in otherwise empty room");
roster.AddRange(new[] { Player(2,"松林守夜人", 124), Player(3,"Northwind", 418), Player(4,"向海而行", 107), Player(5,"山间小鹿", 260) });
me.State.name = "小新lee"; Tick(0.5f); Mouse(EventType.Repaint);
File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "panel-frame.json"), System.Text.Json.JsonSerializer.Serialize(GUI.Frame));
mod.StopTestWorld(); Check(GlobalEvents.OnGUI.Callback == null && !SonsTools.Menu && !Cursor.visible, "unload cleans up GUI and cursor");
Console.WriteLine($"Offline: {tested} passed. Test doubles only; no game or multiplayer session was started.");
