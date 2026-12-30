// HD2DHero.cs: a small mover for trying a field on foot. No physics.
// - Input System: WASD, arrows, left stick. Shift or pressing the stick runs.
// - Height from FieldHeightTerrain, or y = 0 without one. It does not enter ground without the walkable flag, or a step higher than maxStep.
// - Obstacles: terrain.obstacles, circles (x, z, radius) and boxes (x0, z0, x1, z1, rounded corners), tested exactly against the round foot.
//   Steps, water and the edge of the map are tested at the centre and 8 points around it.
// - Slides along walls with SlideMove. Townsfolk and Critter keep a circle of their own in `circles`.
// - Shows down / up / left / right on the PixelBillboard children. A missing direction falls back to down.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HD2DKit
{
    [DisallowMultipleComponent]
    public class HD2DHero : MonoBehaviour
    {
        public float speed = 3f, runSpeed = 5.5f, radius = 0.25f, maxStep = 0.6f;
        public FieldHeightTerrain terrain;
        public List<Vector3> circles = new List<Vector3>();   // x, z, radius
        public List<Vector4> boxes = new List<Vector4>();     // x0, z0, x1, z1
        public Sprite down, up, left, right;
        [Header("For tests: scriptedInput instead of the keys")] public bool useScripted; public Vector2 scriptedInput; public bool scriptedRun;
        [Header("Now, read only")] public Vector3 lastVelocity; public bool lastBlocked;
        PixelBillboard[] boards;

        void Start() { boards = GetComponentsInChildren<PixelBillboard>(); Snap(); }

        public void Snap() { var p = transform.position; float g = GroundAt(p.x, p.z); if (!float.IsNaN(g)) { p.y = g; transform.position = p; } }

        float GroundAt(float x, float z) => terrain != null ? terrain.Ground(x, z) : 0f;

        [Tooltip("Speed kept along a wall. 0: only the part along it. 1: always the full speed")] [Range(0f, 1f)] public float slideKeepSpeed = 0.35f;
        float level;   // height under the feet this frame, the base for steps

        /// <summary>Would the round foot at p be blocked?</summary>
        public bool Blocked(Vector3 p)
        {
            if (terrain != null)
            {
                for (int k = 0; k <= 8; k++)
                {
                    float a = k * Mathf.PI / 4f, r = k == 8 ? 0f : radius;
                    float x = p.x + Mathf.Cos(a) * r, z = p.z + Mathf.Sin(a) * r;
                    if (!terrain.GroundWalkable(x, z)) return true;
                }
                float g1 = terrain.Ground(p.x, p.z);
                if (float.IsNaN(g1) || g1 - level > maxStep || level - g1 > maxStep * 2f) return true;
                if (terrain.HitsObstacle(p.x, p.z, radius)) return true;
            }
            foreach (var c in circles) { float dx = p.x - c.x, dz = p.z - c.y, r = c.z + radius; if (dx * dx + dz * dz < r * r) return true; }
            foreach (var b in boxes) if (SlideMove.HitsBox(p, b, radius)) return true;
            return false;
        }
        bool ShapeNormal(Vector3 p, out Vector3 n)
        {
            n = Vector3.zero; bool any = false; const float skin = 0.04f;
            if (terrain != null) any |= terrain.AddObstacleNormals(p, radius, skin, ref n);
            foreach (var c in circles) any |= SlideMove.AddCircleNormal(p, c.x, c.y, c.z, radius, skin, ref n);
            foreach (var b in boxes) any |= SlideMove.AddBoxNormal(p, b, radius, skin, ref n);
            return any;
        }

        Vector2 ReadInput(out bool run)
        {
            run = false;
            if (useScripted) { run = scriptedRun; return Vector2.ClampMagnitude(scriptedInput, 1f); }
            Vector2 v = Vector2.zero; var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1; if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1; if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1;
                run = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            }
            var gp = Gamepad.current;
            if (gp != null) { var s = gp.leftStick.ReadValue(); if (s.sqrMagnitude > 0.04f) v = s; run |= gp.leftStickButton.isPressed; }
            return Vector2.ClampMagnitude(v, 1f);
        }

        void Update()
        {
            var inp = ReadInput(out bool run);
            var p = transform.position; lastBlocked = false;
            if (inp.sqrMagnitude > 1e-4f)
            {
                float step = (run ? runSpeed : speed) * Time.deltaTime;
                var d = new Vector3(inp.x, 0f, inp.y) * step;
                level = GroundAt(p.x, p.z); if (float.IsNaN(level)) level = p.y;
                Vector3 np = SlideMove.Move(p, d, Blocked, ShapeNormal, slideKeepSpeed);
                lastBlocked = (np - (p + d)).sqrMagnitude > 1e-10f;
                float g = GroundAt(np.x, np.z); if (!float.IsNaN(g)) np.y = g;
                lastVelocity = (np - p) / Mathf.Max(1e-5f, Time.deltaTime); transform.position = np;
                Sprite s = Mathf.Abs(inp.x) > Mathf.Abs(inp.y) ? (inp.x < 0 ? left : right) : (inp.y > 0 ? up : down);
                if (s == null) s = down;
                if (s != null && boards != null) foreach (var b in boards) if (b.sprite != s) b.sprite = s;
            }
            else lastVelocity = Vector3.zero;
        }
    }
}
