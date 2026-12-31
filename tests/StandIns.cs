// Offline test doubles only. These are NOT compiled into the distributed game assembly.
using System.Reflection;
using UnityEngine;

namespace UnityEngine
{
    public readonly record struct Vector3(float x, float y, float z)
    {
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 down => new(0, -1, 0);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x, a.y+b.y, a.z+b.z);
        public static Vector3 operator *(Vector3 a, float s) => new(a.x*s, a.y*s, a.z*s);
        public static float Distance(Vector3 a, Vector3 b) =>
            MathF.Sqrt((a.x-b.x)*(a.x-b.x) + (a.y-b.y)*(a.y-b.y) + (a.z-b.z)*(a.z-b.z));
    }
    public readonly record struct Quaternion(int Id);
    public class Transform { public Vector3 position; public Quaternion rotation; }
    public static class Time { public static float unscaledTime; }
    public enum QueryTriggerInteraction { Ignore }
    public readonly record struct RaycastHit(Vector3 point, Vector3 normal);
    public static class Physics
    {
        public static float FloorY = 10, NormalY = 1;
        public static bool NoGround, Occupied, Wall;
        public static int Probes;
        public static bool Raycast(Vector3 start, Vector3 direction, out RaycastHit hit,
            float length, int mask, QueryTriggerInteraction triggers)
        {
            Probes++;
            hit = new(new(start.x, FloorY, start.z), new(0, NormalY, 0));
            return !NoGround && start.y >= FloorY && start.y - length <= FloorY;
        }
        public static bool CheckCapsule(Vector3 a, Vector3 b, float r, int mask, QueryTriggerInteraction triggers) => Occupied;
        public static bool Linecast(Vector3 a, Vector3 b, int mask, QueryTriggerInteraction triggers) => Wall;
    }
}
namespace UnityEngine.InputSystem
{
    public enum Key { Escape = 1, A = 15, K = 25, Z = 40, Digit1, Digit0 = 50, PageDown = 66, PageUp, Home, End, Insert, Delete,
        Numpad0 = 84, Numpad9 = 93, F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12 }
    public class Button { public Key keyCode; public bool wasPressedThisFrame, isPressed; }
    public class Keyboard
    {
        public static Keyboard current = new();
        public List<Button> allKeys = Enum.GetValues<Key>().Select(k => new Button { keyCode = k }).ToList();
        public Button this[Key key] => allKeys.Single(b => b.keyCode == key);
        public Button f8Key => this[Key.F8];
        public Button f9Key => this[Key.F9];
        public Button f10Key => this[Key.F10];
        public Button f11Key => this[Key.F11];
        public Button escapeKey => this[Key.Escape];
        public Button leftShiftKey = new(), rightShiftKey = new();
    }
}
namespace Sons.Input
{
    public static class InputSystem
    {
        public static InputState? Blocked;
        public static bool GetState(InputState state) => Blocked == state || (state == InputState.Console && SonsSdk.SonsTools.Menu);
        public static class InputMapping { public static class @default { public static class Take { public static bool enabled = true; } } }
    }
}
public enum InputState { TextInput, Menu, Cutscene, ModalDialog, SteamOverlay, Console }
public record NetworkId(ulong PackedValue);
public class IPlayerState { public string name; public int Dying; public bool inWater, zipLineAttach; }
public class BoltEntity
{
    public NetworkId networkId;
    public IntPtr Pointer;
    public Transform transform = new();
    public bool isAttached = true;
    public IPlayerState State = new();
    public object controller, source;
    public bool TryFindState<T>(out T state) where T : class { state = State as T; return state != null; }
}
public static class BoltNetwork { public static bool isRunning = true, isServer; }
public class PlayerTracker
{
    public static PlayerTracker Instance = new();
    public readonly List<BoltEntity> AllPlayerEntities = new();
}
public class ChatEvent { public NetworkId Sender; public string Message; }
public class CoopServerCallbacks { public void OnEvent(ChatEvent e) {} }
public class CoopPlayerCallbacks { public void OnEvent(ChatEvent e) {} }
public class HudGui
{
    public static HudGui _instance = new();
    public TheForest.UI.Multiplayer.ChatBox Chatbox = new();
}
namespace TheForest.UI.Multiplayer
{
    public class ChatBox
    {
        public static bool IsChatOpen;
        public List<string> Broadcasts = new();
        public void SendLine(string text) => Broadcasts.Add(text);
    }
}
namespace TheForest.Utils
{
    public static class LocalPlayer
    {
        public static BoltEntity Entity;
        public static Transform Transform => Entity.transform;
        public static bool IsInWorld = true, IsInInventory, IsInMidAction, IsInGolfCart, IsGliding,
            IsUnderwater, IsConstructing, InWater, Reject;
        public static int Requests;
        public static void CheckCaveForcedEnter(Vector3 p, bool exit) { }
        public static void TeleportTo(Vector3 position, Quaternion rotation)
        {
            Requests++;
            if (!Reject) { Transform.position = position; Transform.rotation = rotation; }
        }
    }
}
namespace TheForest
{
    public static class DebugConsole { public static bool Allowed = true; public static bool CanPlayerTeleport() => Allowed && !SonsSdk.SonsTools.Menu; }
}
namespace Sons.Gameplay.GameSetup
{
    public static class GameSetupManager { public static bool Allowed = true; public static bool GetMultiplayerCheatsSetting() => Allowed; }
}
namespace SonsSdk.Networking
{
    public static class NetUtils
    {
        public static List<(string Text, object Receiver)> Sent = new();
        public static void SendChatMessage(NetworkId sender, string text, string color, object receiver) =>
            Sent.Add(($"<color={color}>{text}</color>", receiver));
    }
}
namespace SonsSdk.Attributes { public interface IOnUpdateReceiver { void OnUpdate(); } }
namespace SonsSdk
{
    public enum ESonsScene { Game, Title }
    public class SonsMod
    {
        protected HarmonyLib.Harmony HarmonyInstance = new();
        protected virtual void OnInitializeMod() { }
        protected virtual void OnSdkInitialized() { }
        protected virtual void OnDeinitializeMod() { }
        protected virtual void OnGameStart() { }
        protected virtual void OnSonsSceneInitialized(ESonsScene scene) { }
        public void StartTestWorld() { OnInitializeMod(); OnSdkInitialized(); OnGameStart(); }
        public void StopTestWorld() => OnDeinitializeMod();
    }
    public class Event<T> where T : Delegate
    {
        public T Callback;
        public void Subscribe(T callback) => Callback = callback;
        public void Unsubscribe(T callback) { if (Callback.Equals(callback)) Callback = null; }
    }
    public static class SdkEvents
    {
        public static Event<Action> OnWorldExited = new();
        public static Event<Action<bool>> OnCheatsEnabledChanged = new();
    }
    public static class GameState { public static bool IsPlayerControllable = true, IsInConsole; }
    public static class SonsTools
    {
        public static string Last;
        public static bool Menu;
        public static void MenuMode(bool enable) => Menu = enable;
        public static void ShowMessage(string text, float seconds) => Last = text;
    }
}
namespace RedLoader
{
    public static class GlobalEvents { public static SonsSdk.Event<Action> OnGUI = new(); }
    public static class RLog
    {
        public static void Msg(string text) { }
        public static void Warning(string text) => throw new Exception(text);
        public static void Error(string text) => throw new Exception(text);
    }
}
namespace HarmonyLib
{
    public static class AccessTools { public static MethodInfo DeclaredMethod(Type type, string name, Type[] args) => type.GetMethod(name, args); }
    public record HarmonyMethod(Type Target, string Method);
    public class Harmony
    {
        public static Action<ChatEvent> Receive;
        public void Patch(MethodInfo handler, HarmonyMethod postfix) => Receive = postfix.Target
            .GetMethod(postfix.Method, BindingFlags.NonPublic | BindingFlags.Static).CreateDelegate<Action<ChatEvent>>();
    }
}
