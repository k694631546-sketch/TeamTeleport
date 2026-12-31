using System;
using UnityEngine;

namespace TeamTeleport;

internal static class Landing
{
    private static readonly (float X, float Z)[] Directions =
    {
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (0.7071f, 0.7071f), (-0.7071f, 0.7071f), (0.7071f, -0.7071f), (-0.7071f, -0.7071f)
    };
    private static readonly float[] Radii = { 1.65f, 2.35f };
    private const QueryTriggerInteraction Ignore = QueryTriggerInteraction.Ignore;

    internal static bool Valid(Vector3 position) => Rules.InWorld(position.x, position.y, position.z);

    internal static bool Near(Vector3 anchor, bool forCommand, out Vector3 spot)
    {
        spot = default;
        if (!Valid(anchor)) return false;
        foreach (float radius in Radii)
        foreach (var dir in Directions)
        {
            float x = anchor.x + radius * dir.X, z = anchor.z + radius * dir.Z;
            if (forCommand)
            {
                // Check the integer X/Z the recipient will actually type.
                x = MathF.Round(x);
                z = MathF.Round(z);
                float dx = x - anchor.x, dz = z - anchor.z;
                if (dx * dx + dz * dz < 1.44f) continue;
            }
            if (!Probe(new Vector3(x, anchor.y, z), forCommand, out var candidate)) continue;
            var chest = anchor + Vector3.up * 0.9f;
            if (Physics.Linecast(chest, candidate + Vector3.up * 0.9f, -1, Ignore)) continue;
            spot = candidate;
            return true;
        }
        return false;
    }

    internal static bool ReturnPoint(Vector3 original, out Vector3 spot)
    {
        spot = default;
        return Valid(original) && (Probe(original, false, out spot) || Near(original, false, out spot));
    }

    private static bool Probe(Vector3 reference, bool forCommand, out Vector3 spot)
    {
        spot = default;
        if (!Physics.Raycast(reference + Vector3.up * 1.25f, Vector3.down, out RaycastHit hit,
                3.5f, -1, Ignore) || !Rules.IsFloor(hit.normal.y, hit.point.y - reference.y)) return false;
        var floor = hit.point;
        if (!Valid(floor)) return false;
        // Round up, not down into terrain. Check the full standing capsule up to that height.
        float y = forCommand ? MathF.Ceiling(floor.y + 0.1f) : floor.y + 0.12f;
        var destination = new Vector3(reference.x, y, reference.z);
        if (!Valid(destination) || Physics.CheckCapsule(floor + Vector3.up * 0.48f,
            destination + Vector3.up * 1.52f, 0.34f, -1, Ignore)) return false;
        spot = destination;
        return true;
    }
}
