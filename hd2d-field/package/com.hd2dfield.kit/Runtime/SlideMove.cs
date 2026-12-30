// SlideMove.cs: collide and slide without physics, for anything that walks.
//
//   var next = SlideMove.Move(pos, delta, Blocked, ShapeNormal);   // delta: the wanted step of this frame in xz, metres
//     Blocked(p): true when the round foot at p does not fit (step, water, edge of the map, obstacle, building)
//     ShapeNormal(p, out n): the outward direction of known shapes near p. False when there is none. May be null.
//   AddCircleNormal and AddBoxNormal give it for circles and rounded boxes. Unknown edges are measured in 16 directions.
//
// How it works:
//   1. Go forward to just before the obstacle (7 halvings, 1/128 of the step).
//   2. Find the outward direction there.
//   3. Drop the part of the rest that goes into the wall, add keepSpeed of the input speed along it, lean out by 8% for curved edges, and repeat up to 3 times.
//   4. If it has hardly moved, try 10 to 60 degrees to the side.
//
// What goes wrong otherwise:
//   - Trying only x and only z stops at round things and slanted edges, and turns suddenly.
//   - Testing 8 points of the foot makes notches in round obstacles. Use the distance between centres.
//   - Guessing the direction from the number of blocked directions is a few degrees off, enough to stop at round things.
//   - Pushing straight into a flat wall, or into a gap between two things, should stop. That is correct.
using UnityEngine;

namespace HD2DKit
{
    public static class SlideMove
    {
        public delegate bool BlockedFn(Vector3 p);
        public delegate bool NormalFn(Vector3 p, out Vector3 n);

        /// <summary>Where a step d from p ends. y stays. keepSpeed: share of the input speed kept along a wall, 0 to 1.</summary>
        public static Vector3 Move(Vector3 p, Vector3 d, BlockedFn blocked, NormalFn shapeNormal = null, float keepSpeed = 0.35f)
        {
            d.y = 0f;
            if (d.sqrMagnitude < 1e-12f) return p;
            if (!blocked(p + d)) return p + d;
            var start = p; var d0 = d;
            for (int pass = 0; pass < 3 && d.sqrMagnitude > 1e-12f; pass++)
            {
                if (!blocked(p + d)) { p += d; break; }
                float lo = 0f, hi = 1f;
                for (int k = 0; k < 7; k++) { float m = (lo + hi) * 0.5f; if (blocked(p + d * m)) hi = m; else lo = m; }
                p += d * lo;
                var n = WallNormal(p, blocked, shapeNormal);
                if (n == Vector3.zero) break;
                var rest = d * (1f - lo); float dn = Vector3.Dot(rest, n);
                if (dn >= 0f) break;
                var tang = rest - dn * n;
                if (tang.sqrMagnitude < 1e-12f) break;   // straight on: nothing left along the wall
                d = tang.normalized * Mathf.Lerp(tang.magnitude, rest.magnitude, keepSpeed);
                d += n * (d.magnitude * 0.08f);
            }
            if ((p - start).sqrMagnitude < d0.sqrMagnitude * 0.04f)   // hardly moved: try to the side
                for (int a = 10; a <= 60; a += 10)
                    foreach (int sg in new[] { 1, -1 })
                    {
                        var dd = Quaternion.Euler(0f, a * sg, 0f) * d0 * Mathf.Cos(a * Mathf.Deg2Rad);
                        if (!blocked(start + dd)) return start + dd;
                    }
            return p;
        }

        /// <summary>Outward direction of the wall. From the known shapes, or measured in 16 directions up to 12 cm, the nearest counting most.</summary>
        public static Vector3 WallNormal(Vector3 p, BlockedFn blocked, NormalFn shapeNormal = null)
        {
            if (shapeNormal != null && shapeNormal(p, out var sn) && sn.sqrMagnitude > 1e-10f) { sn.y = 0f; return sn.normalized; }
            Vector3 sum = Vector3.zero; const float reach = 0.12f;
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI / 8f; var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                if (!blocked(p + dir * reach)) continue;
                float lo = 0f, hi = reach;
                for (int it = 0; it < 5; it++) { float m = (lo + hi) * 0.5f; if (blocked(p + dir * m)) hi = m; else lo = m; }
                sum += dir * (reach - lo);
            }
            return sum.sqrMagnitude < 1e-10f ? Vector3.zero : -sum.normalized;
        }

        /// <summary>Adds the outward direction of a circle within skin of the foot to n. True when it is that near.</summary>
        public static bool AddCircleNormal(Vector3 p, float cx, float cz, float r, float radius, float skin, ref Vector3 n)
        {
            var d = new Vector3(p.x - cx, 0f, p.z - cz); float dist = d.magnitude, gap = dist - r - radius;
            if (gap > skin || dist < 1e-5f) return false;
            n += d / dist * (1f + (skin - Mathf.Max(gap, 0f)) / skin); return true;
        }
        /// <summary>Adds the outward direction of a rounded box near the foot to n. True when it is that near.</summary>
        public static bool AddBoxNormal(Vector3 p, Vector4 b, float radius, float skin, ref Vector3 n)
        {
            float cx = Mathf.Clamp(p.x, b.x, b.z), cz = Mathf.Clamp(p.z, b.y, b.w);
            var d = new Vector3(p.x - cx, 0f, p.z - cz); float dist = d.magnitude, gap = dist - radius;
            if (gap > skin || dist < 1e-5f) return false;
            n += d / dist * (1f + (skin - Mathf.Max(gap, 0f)) / skin); return true;
        }
        /// <summary>Does the round foot touch the rounded box?</summary>
        public static bool HitsBox(Vector3 p, Vector4 b, float radius)
        {
            float cx = Mathf.Clamp(p.x, b.x, b.z), cz = Mathf.Clamp(p.z, b.y, b.w);
            return (p.x - cx) * (p.x - cx) + (p.z - cz) * (p.z - cz) < radius * radius;
        }
    }
}
