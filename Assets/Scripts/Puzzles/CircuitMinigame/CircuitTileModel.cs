using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

public enum TileShape { Cap, Straight, Corner, T, Cross }

/// <summary>
/// Everything about tile shape and rotation, and directions on the grid.
/// No scene dependencies; shared by the generator and the manager.
/// </summary>
[NoAutoStaticsCleanup]
public static class CircuitTileModel
{
    public static readonly PortDirection[] AllDirections =
    {
        PortDirection.North, PortDirection.East, PortDirection.South, PortDirection.West
    };

    // Counter-clockwise order (matching a positive Z rotation in Unity)
    private static readonly PortDirection[] CcwOrder =
    {
        PortDirection.North, PortDirection.West, PortDirection.South, PortDirection.East
    };

    public static List<PortDirection> BasePorts(TileShape s)
    {
        switch (s)
        {
            case TileShape.Cap: return new List<PortDirection> { PortDirection.North };
            case TileShape.Straight: return new List<PortDirection> { PortDirection.North, PortDirection.South };
            case TileShape.Corner: return new List<PortDirection> { PortDirection.North, PortDirection.East };
            case TileShape.T: return new List<PortDirection> { PortDirection.North, PortDirection.East, PortDirection.West };
            default: return new List<PortDirection> { PortDirection.North, PortDirection.East, PortDirection.South, PortDirection.West };
        }
    }

    public static PortDirection RotatePort(PortDirection d, int steps)
    {
        int idx = System.Array.IndexOf(CcwOrder, d);
        if (idx < 0) return d;
        return CcwOrder[(idx + ((steps % 4) + 4) % 4) % 4];
    }

    public static List<PortDirection> RotatedPorts(TileShape s, int step)
    {
        List<PortDirection> ports = BasePorts(s);
        for (int i = 0; i < ports.Count; i++) ports[i] = RotatePort(ports[i], step);
        return ports;
    }

    // Reads the rotation step (0..3) from the transform's Z rotation
    public static int GetStep(Transform t, bool invert)
    {
        float z = t.localEulerAngles.z;
        int step = Mathf.RoundToInt(z / 90f) % 4;
        if (step < 0) step += 4;
        if (invert) step = (4 - step) % 4;
        return step;
    }

    public static void SetStep(Transform t, int step, bool invert)
    {
        step = ((step % 4) + 4) % 4;
        if (invert) step = (4 - step) % 4;
        t.localRotation = Quaternion.Euler(0f, 0f, step * 90f);
    }

    public static Vector2Int Step(Vector2Int p, PortDirection dir)
    {
        switch (dir)
        {
            case PortDirection.North: return new Vector2Int(p.x, p.y - 1);
            case PortDirection.East: return new Vector2Int(p.x + 1, p.y);
            case PortDirection.South: return new Vector2Int(p.x, p.y + 1);
            case PortDirection.West: return new Vector2Int(p.x - 1, p.y);
            default: return p;
        }
    }

    public static PortDirection Opposite(PortDirection dir)
    {
        switch (dir)
        {
            case PortDirection.North: return PortDirection.South;
            case PortDirection.East: return PortDirection.West;
            case PortDirection.South: return PortDirection.North;
            case PortDirection.West: return PortDirection.East;
            default: return dir;
        }
    }

    public static PortDirection DirectionBetween(Vector2Int a, Vector2Int b)
    {
        if (b.x > a.x) return PortDirection.East;
        if (b.x < a.x) return PortDirection.West;
        if (b.y > a.y) return PortDirection.South;
        return PortDirection.North;
    }
}


/// <summary>
/// Draws a short line from the centre of every circuit tile toward each of its open ports.
/// It lives in this file so nothing else has to change: it creates itself when the game starts,
/// finds the CircuitManager(s), and reads each grid's tile shapes. The lines use the same
/// GetStep / RotatedPorts logic as the puzzle, so they show the ports the game counts.
/// </summary>
[NoAutoStaticsCleanup]
public class CircuitTilePortLines : MonoBehaviour
{
    // ---- Settings: edit here ----
    private const float Length = 0.9f;     // in the tile's local units (about 0.9 reaches the edge of the cell)
    private const float Width = 0.02f;
    private const float ZOffset = -0.25f;  // toward the viewer; closer to 0 = lines sit nearer the ring, more negative = further out front
    private static readonly Color LineColor = new Color(0.05f, 0.05f, 0.1f);

    private class TileLines
    {
        public Transform root;
        public Dictionary<PortDirection, LineRenderer> lines = new Dictionary<PortDirection, LineRenderer>();
        public int step = -1;
    }

    private static readonly FieldInfo GridField =
        typeof(CircuitManager).GetField("grid", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    private readonly Dictionary<TwistRing, TileLines> tiles = new Dictionary<TwistRing, TileLines>();
    private readonly List<TwistRing> dead = new List<TwistRing>();
    private CircuitManager[] managers = new CircuitManager[0];
    private float nextSearch;
    private Material material;
    private bool warned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (FindAnyObjectByType<CircuitTilePortLines>() != null) return;
        new GameObject("CircuitTilePortLines").AddComponent<CircuitTilePortLines>();
    }

    private void LateUpdate()
    {
        if (Time.unscaledTime >= nextSearch)
        {
            nextSearch = Time.unscaledTime + 0.5f;
            managers = FindObjectsByType<CircuitManager>();
        }

        foreach (CircuitManager manager in managers)
        {
            if (manager == null || GridField == null) continue;

            object grid = GridField.GetValue(manager);
            if (grid == null) continue;

            IDictionary shapes = GetMember(grid, "shapes") as IDictionary;
            if (shapes == null)
            {
                if (!warned)
                {
                    warned = true;
                    Debug.LogWarning("[CircuitTilePortLines] Could not read 'shapes' from the circuit grid data, so no port lines are drawn.");
                }
                continue;
            }

            bool invert = GetMember(grid, "invertRotation") is bool b && b;

            foreach (DictionaryEntry entry in shapes)
            {
                TwistRing ring = entry.Key as TwistRing;
                if (ring == null || !(entry.Value is TileShape)) continue;
                UpdateTile(ring, (TileShape)entry.Value, invert);
            }
        }

        // Forget rings that were destroyed (the grid was regenerated).
        dead.Clear();
        foreach (KeyValuePair<TwistRing, TileLines> kv in tiles)
        {
            if (kv.Key == null) dead.Add(kv.Key);
        }
        foreach (TwistRing ring in dead) tiles.Remove(ring);
    }

    private void UpdateTile(TwistRing ring, TileShape shape, bool invert)
    {
        TileLines tile;
        if (!tiles.TryGetValue(ring, out tile))
        {
            tile = BuildLines(ring);
            tiles[ring] = tile;
        }

        // Cancel the ring's own rotation so the lines stay aligned with the grid.
        tile.root.localRotation = Quaternion.Inverse(ring.transform.localRotation);

        int step = CircuitTileModel.GetStep(ring.transform, invert);
        if (step == tile.step) return;
        tile.step = step;

        List<PortDirection> open = CircuitTileModel.RotatedPorts(shape, step);
        foreach (KeyValuePair<PortDirection, LineRenderer> kv in tile.lines)
        {
            kv.Value.enabled = open.Contains(kv.Key);
        }
    }

    private TileLines BuildLines(TwistRing ring)
    {
        TileLines tile = new TileLines();

        GameObject root = new GameObject("PortLines");
        root.transform.SetParent(ring.transform, false);
        tile.root = root.transform;

        Material mat = GetMaterial();
        Vector3 z = new Vector3(0f, 0f, ZOffset);

        foreach (PortDirection dir in CircuitTileModel.AllDirections)
        {
            // Grid y points down, world y points up.
            Vector2Int d = CircuitTileModel.Step(Vector2Int.zero, dir);
            Vector3 end = new Vector3(d.x, -d.y, 0f) * Length;

            GameObject lineObj = new GameObject("Port_" + dir);
            lineObj.transform.SetParent(tile.root, false);

            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 2;
            lr.SetPosition(0, z);
            lr.SetPosition(1, end + z);
            lr.startWidth = lr.endWidth = Width;
            lr.numCapVertices = 4;   // rounded ends
            lr.alignment = LineAlignment.View;
            lr.startColor = lr.endColor = LineColor;
            lr.sharedMaterial = mat;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            tile.lines[dir] = lr;
        }
        return tile;
    }

    private Material GetMaterial()
    {
        if (material != null) return material;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        material = new Material(shader);
        material.color = LineColor;
        return material;
    }

    private static object GetMember(object obj, string name)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        System.Type type = obj.GetType();

        FieldInfo field = type.GetField(name, flags);
        if (field != null) return field.GetValue(obj);

        PropertyInfo prop = type.GetProperty(name, flags);
        return prop != null ? prop.GetValue(obj) : null;
    }
}