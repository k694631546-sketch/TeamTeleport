using System;
using System.Globalization;
using System.Text;

namespace TeamTeleport;

// Deliberately independent of Unity: the same rules run in the offline tests.
internal static class Rules
{
    internal const float MoveDelay = 1.5f;
    internal const float SendDelay = 8f;
    internal const float InvitationLifetime = 30f;

    internal static int Cycle(int current, int count, bool reverse)
    {
        if (count <= 0) return -1;
        if (current < 0 || current >= count) return reverse ? count - 1 : 0;
        return (current + count + (reverse ? -1 : 1)) % count;
    }

    internal static bool InWorld(float x, float y, float z) =>
        float.IsFinite(x) && float.IsFinite(y) && float.IsFinite(z) &&
        Math.Abs(x) < 10000 && Math.Abs(z) < 10000 && y > -2000 && y < 3000 &&
        x * x + y * y + z * z > 0.01f;

    internal static bool IsFloor(float normalY, float dy) =>
        normalY >= 0.75f && dy >= -2.25f && dy <= 0.85f;

    internal static string DisplayName(string name, int maxLength = 26)
    {
        var result = new StringBuilder(maxLength);
        foreach (var rune in (name ?? "").EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format
                or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator ||
                rune.Value is '<' or '>' or '[' or ']') continue;
            if (result.Length + rune.Utf16SequenceLength > maxLength) break;
            result.Append(rune.ToString());
        }
        var text = result.ToString().Trim();
        return text.Length == 0 ? "队友" : text;
    }

    internal static string Command(int x, int y, int z) => FormattableString.Invariant($"goto {x} {y} {z}");

    private static string Address(ulong id) => $"[集合#{id:X}] ";

    internal static string Message(ulong id, string name, string command) =>
        $"{Address(id)}{DisplayName(name, 14)}，同意请在 F1 控制台输入：{command}";

    // Match the recipient only. Chat content is never executed or used as a destination.
    internal static bool AddressedTo(string text, ulong id)
    {
        if (string.IsNullOrEmpty(text) || text.Length > 180) return false;
        const string color = "<color=orange>";
        if (text.StartsWith(color, StringComparison.Ordinal) && text.EndsWith("</color>", StringComparison.Ordinal))
            text = text[color.Length..^8];
        return text.StartsWith(Address(id), StringComparison.Ordinal) &&
               text.Contains("，同意请在 F1 控制台输入：goto ", StringComparison.Ordinal);
    }
}
