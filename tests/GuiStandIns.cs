// Record calls from the real panel into a frame. Feed mouse events back at the recorded button centers.
namespace RedLoader.Utils
{
    public static class LoaderEnvironment
    {
        public static string UserDataDirectory = Path.Combine(AppContext.BaseDirectory, "test-data", Guid.NewGuid().ToString("N"));
    }
}

namespace UnityEngine
{
    public enum EventType { Repaint, MouseDown, MouseUp, ScrollWheel, Used }
    public enum CursorLockMode { None, Locked }
    public enum TextAnchor { MiddleLeft, MiddleCenter, MiddleRight }
    public enum TextClipping { Clip }
    public enum FontStyle { Normal, Bold }
    public enum HideFlags { HideAndDontSave }
    public enum ScaleMode { StretchToFill }
    public static class Cursor { public static CursorLockMode lockState = CursorLockMode.Locked; public static bool visible; }
    public static class Screen { public static int width = 1920, height = 1080; }
    public readonly record struct Vector2(float x, float y);
    public readonly record struct Rect(float x, float y, float width, float height)
    {
        public bool Contains(Vector2 v) => v.x >= x && v.y >= y && v.x < x + width && v.y < y + height;
        public Vector2 Center => new(x + width / 2, y + height / 2);
    }
    public readonly record struct Color(float r, float g, float b, float a)
    {
        public static Color white => new(1, 1, 1, 1);
    }
    public class Event
    {
        public static Event current;
        public EventType type;
        public int button;
        public Vector2 mousePosition, delta;
        public void Use() => type = EventType.Used;
    }
    public static class Object { public static void Destroy(Font f) { } }
    public class Font
    {
        public static Font CreateDynamicFontFromOSFont(string family, int size) => new();
        public HideFlags hideFlags;
    }
    public class GUIContent { public string text; }
    public class GUIStyleState { public Color textColor; }
    public class GUIStyle
    {
        public Font font;
        public int fontSize;
        public bool richText, wordWrap;
        public FontStyle fontStyle;
        public TextAnchor alignment;
        public TextClipping clipping;
        public GUIStyleState normal = new();
        public Vector2 CalcSize(GUIContent c) => new(c.text.Sum(ch => ch > 127 ? 1f : 0.57f) * fontSize, fontSize);
    }
    public class Texture2D { public static Texture2D whiteTexture = new(); }
    public record Paint(Rect Box, Color Tint, float Radius, string Text = null, int Size = 0, string Align = "", bool Bold = false);
    public static class GUI
    {
        public static Color color, contentColor;
        public static int depth;
        public static List<Paint> Frame = new();
        public static void Label(Rect area, string text, GUIStyle style) =>
            Frame.Add(new(area, color, 0, text, style.fontSize, style.alignment.ToString(), style.fontStyle == FontStyle.Bold));
        public static void DrawTexture(Rect area, Texture2D texture, ScaleMode mode, bool alpha, float aspect, Color tint, float border, float radius) =>
            Frame.Add(new(area, tint, radius));
    }
}
