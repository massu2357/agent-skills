// FieldHeightTerrain.cs: ground height and walkable ground from two tables with one point per metre.
// - height.bytes: float32. flags.bytes: byte. Rows are z, columns are x, size x size. Flags: 1 walkable, 2 water, 4 cliff, 8 out of reach.
// - areaData: optional byte table with the number of the area, for a map. Read it with AreaAt.
// - obstacles: round things as x, z, radius, looked up in squares of 8 m.
// Give it to HD2DHero.terrain.
using System.Collections.Generic;
using UnityEngine;

namespace HD2DKit
{

[DisallowMultipleComponent]
public sealed class FieldHeightTerrain : MonoBehaviour
{
    public TextAsset heightData, flagData, areaData;
    public int size = 601;
    public float x0 = -300f, z0 = -300f;
    public List<Vector3> obstacles = new List<Vector3>();   // x, z, radius

    float[] h; byte[] f, ar; Dictionary<long, List<int>> cells;

    void EnsureLoaded()
    {
        if (h != null) return;
        var hb = heightData != null ? heightData.bytes : null; var fb = flagData != null ? flagData.bytes : null;
        if (hb == null || hb.Length < size * size * 4) { h = new float[0]; f = new byte[0]; return; }
        h = new float[size * size]; System.Buffer.BlockCopy(hb, 0, h, 0, size * size * 4);
        f = fb != null && fb.Length >= size * size ? fb : new byte[size * size];
        cells = new Dictionary<long, List<int>>();
        for (int k = 0; k < obstacles.Count; k++)
        {
            var o = obstacles[k]; int a0 = Mathf.FloorToInt((o.x - o.z - x0) / 8f), a1 = Mathf.FloorToInt((o.x + o.z - x0) / 8f), b0 = Mathf.FloorToInt((o.y - o.z - z0) / 8f), b1 = Mathf.FloorToInt((o.y + o.z - z0) / 8f);
            for (int a = a0; a <= a1; a++) for (int b = b0; b <= b1; b++) { long key = ((long)a << 32) ^ (uint)b; if (!cells.TryGetValue(key, out var l)) cells[key] = l = new List<int>(); l.Add(k); }
        }
    }
    void OnValidate() { h = null; ar = null; }
    /// <summary>Number of the area. 0 outside, and without areaData.</summary>
    public int AreaAt(float x, float z)
    {
        if (ar == null) ar = areaData != null && areaData.bytes.Length >= size * size ? areaData.bytes : new byte[0];
        if (ar.Length == 0 || !Inside(x, z)) return 0;
        int i = Mathf.RoundToInt(x - x0), j = Mathf.RoundToInt(z - z0); return ar[j * size + i];
    }

    public bool Inside(float x, float z, float pad = 0f) => x >= x0 + pad && z >= z0 + pad && x <= x0 + size - 1 - pad && z <= z0 + size - 1 - pad;

    /// <summary>Height of the ground, interpolated. NaN outside.</summary>
    public float Ground(float x, float z)
    {
        EnsureLoaded(); if (h.Length == 0 || !Inside(x, z)) return float.NaN;
        float fx = x - x0, fz = z - z0; int i = Mathf.Min((int)fx, size - 2), j = Mathf.Min((int)fz, size - 2); float u = fx - i, v = fz - j;
        float a = h[j * size + i], b = h[j * size + i + 1], c = h[(j + 1) * size + i], d = h[(j + 1) * size + i + 1];
        return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
    }
    public int Flags(float x, float z)
    {
        EnsureLoaded(); if (h.Length == 0 || !Inside(x, z)) return 0;
        int i = Mathf.RoundToInt(x - x0), j = Mathf.RoundToInt(z - z0); return f[j * size + i];
    }
    /// <summary>Is the ground itself walkable? Ignores obstacles; test the round foot with HitsObstacle.</summary>
    public bool GroundWalkable(float x, float z) => Inside(x, z, 0.5f) && (Flags(x, z) & 1) != 0;
    /// <summary>Does a round foot of radius r touch an obstacle? Exact, by distance. Testing a few points of the foot instead turns an obstacle into a flower with notches that catch the hero.</summary>
    public bool HitsObstacle(float x, float z, float r)
    {
        EnsureLoaded(); if (cells == null) return false;
        int a0 = Mathf.FloorToInt((x - r - x0) / 8f), a1 = Mathf.FloorToInt((x + r - x0) / 8f), b0 = Mathf.FloorToInt((z - r - z0) / 8f), b1 = Mathf.FloorToInt((z + r - z0) / 8f);
        for (int a = a0; a <= a1; a++) for (int b = b0; b <= b1; b++)
        {
            long key = ((long)a << 32) ^ (uint)b;
            if (cells.TryGetValue(key, out var l)) foreach (var k in l) { var o = obstacles[k]; float dx = x - o.x, dz = z - o.y, rr = o.z + r; if (dx * dx + dz * dz < rr * rr) return true; }
        }
        return false;
    }
    /// <summary>Adds the outward directions of obstacles within skin of the foot to n. True when there is one.</summary>
    public bool AddObstacleNormals(Vector3 p, float r, float skin, ref Vector3 n)
    {
        EnsureLoaded(); if (cells == null) return false; bool any = false; float q = r + skin;
        int a0 = Mathf.FloorToInt((p.x - q - x0) / 8f), a1 = Mathf.FloorToInt((p.x + q - x0) / 8f), b0 = Mathf.FloorToInt((p.z - q - z0) / 8f), b1 = Mathf.FloorToInt((p.z + q - z0) / 8f);
        var seen = new HashSet<int>();
        for (int a = a0; a <= a1; a++) for (int b = b0; b <= b1; b++)
        {
            long key = ((long)a << 32) ^ (uint)b;
            if (!cells.TryGetValue(key, out var l)) continue;
            foreach (var k in l) { if (!seen.Add(k)) continue; var o = obstacles[k]; any |= SlideMove.AddCircleNormal(p, o.x, o.y, o.z, r, skin, ref n); }
        }
        return any;
    }
    public bool Walkable(float x, float z)
    {
        if (!Inside(x, z, 0.5f) || (Flags(x, z) & 1) == 0) return false;
        long key = ((long)Mathf.FloorToInt((x - x0) / 8f) << 32) ^ (uint)Mathf.FloorToInt((z - z0) / 8f);
        if (cells != null && cells.TryGetValue(key, out var l)) foreach (var k in l) { var o = obstacles[k]; float dx = x - o.x, dz = z - o.y; if (dx * dx + dz * dz < o.z * o.z) return false; }
        return true;
    }
}
}
