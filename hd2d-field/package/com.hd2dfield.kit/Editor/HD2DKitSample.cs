// HD2DKitSample.cs: builds the sample field, a harbour, a street up a slope, houses and a rocky hill, about 96 m square. Use it to see whether the kit
// works in a project. Menu HD2D Kit/3 Build sample field writes Assets/HD2DKitSample/HD2D_Sample.unity, and rebuilds everything in Generated each time.
// - Ground: a table of heights, one point per metre, as a mesh for HD2DKit/Ground. A cliff is a difference between neighbours, not a row of boards.
// - Water: HD2DKit/Water, foam along the shore, and an open sea to the horizon.
// - Houses: a box with a gabled roof and world-space tiles. Doors and windows are pictures on the wall. At night only the glass glows.
// - Plants and props: boards. Trees and bushes cast a shadow, small grass does not.
// - Hero, DioramaCamera (field of view 28, pitch 18, distance 30 m; WholeDots opens the view to 31.4 degrees at 1080), SeeThrough, ShadowRange, two volumes, shafts, dust, and four times of day (F6).
// The values are explained in references/hd2d-base.md.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HD2DKit.Editor
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class HD2DKitSample
    {
        const string Dir = "Assets/HD2DKitSample", Gen = Dir + "/Generated", Art = "Packages/com.hd2dfield.kit/Art/";
        const int N = 97; const float X0 = -48f, Z0 = -48f;
        static float[] H; static byte[] Paint; static float[] Rock;
        static Transform root;
        static readonly List<Renderer> glowRs = new List<Renderer>(); static readonly List<float> glowScale = new List<float>();
        static readonly List<Light> nightLights = new List<Light>(); static readonly List<bool> flick = new List<bool>();
        static readonly List<Renderer> nightCones = new List<Renderer>(); static readonly List<LensFlareComponentSRP> nightFlares = new List<LensFlareComponentSRP>();
        static Mesh coneMesh; static Material coneMat; static LensFlareDataSRP lampFlare;
        // A cone of light: an open tube along +z. uv.y is the share of its length.
        static Mesh ConeMesh(float r0, float r1, float L)
        {
            if (coneMesh != null && AssetDatabase.Contains(coneMesh)) return coneMesh;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); int segs = 24;
            for (int k = 0; k < segs; k++)
            {
                float a0 = k * 6.2832f / segs, a1 = (k + 1) * 6.2832f / segs, am = (a0 + a1) / 2f; var nn = new Vector3(Mathf.Cos(am), Mathf.Sin(am), -(r1 - r0) / L).normalized;
                Vector3 S(float a, float r, float zz) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, zz);
                int o = v.Count; v.AddRange(new[] { S(a0, r0, 0f), S(a0, r1, L), S(a1, r1, L), S(a1, r0, 0f) }); n.AddRange(new[] { nn, nn, nn, nn });
                uv.AddRange(new[] { new Vector2(k / (float)segs, 0), new Vector2(k / (float)segs, 1), new Vector2((k + 1) / (float)segs, 1), new Vector2((k + 1) / (float)segs, 0) });
                t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            }
            coneMesh = new Mesh { name = "HD2D_LampCone" }; coneMesh.SetVertices(v); coneMesh.SetNormals(n); coneMesh.SetUVs(0, uv); coneMesh.SetTriangles(t, 0); coneMesh.RecalculateBounds();
            AssetDatabase.CreateAsset(coneMesh, Gen + "/HD2D_LampCone.asset"); return coneMesh;
        }
        static Material ConeMat()
        {
            if (coneMat != null) return coneMat;
            coneMat = Mat("BeamCone", "HD2DKit/BeamCone"); coneMat.SetColor("_BaseColor", new Color(1f, 0.7f, 0.4f, 0.2f)); coneMat.SetFloat("_Edge", 1.3f); coneMat.SetFloat("_Fall", 1.1f); coneMat.SetFloat("_Root", 0.08f); coneMat.SetFloat("_Dust", 0.35f); coneMat.SetFloat("_SoftDepth", 0.6f);
            return coneMat;
        }
        // Flare of a street lamp: a soft ring and thin rays.
        static LensFlareDataSRP LampFlare()
        {
            if (lampFlare != null && AssetDatabase.Contains(lampFlare)) return lampFlare;
            lampFlare = ScriptableObject.CreateInstance<LensFlareDataSRP>();
            LensFlareDataElementSRP E(SRPLensFlareType ty, float inten, float size, Color c, float fall, float edge)
            { var e = new LensFlareDataElementSRP(); e.flareType = ty; e.localIntensity = inten; e.uniformScale = size; e.tint = c; e.position = 0f; e.fallOff = fall; e.edgeOffset = edge; e.blendMode = SRPLensFlareBlendMode.Additive; e.modulateByLightColor = false; if (ty == SRPLensFlareType.Polygon) e.sideCount = 8; return e; }
            lampFlare.elements = new[] { E(SRPLensFlareType.Circle, 0.3f, 0.35f, new Color(1f, 0.86f, 0.66f), 0.1f, 0.7f), E(SRPLensFlareType.Polygon, 0.25f, 0.9f, new Color(1f, 0.82f, 0.6f), 0.05f, 0.95f) };
            AssetDatabase.CreateAsset(lampFlare, Gen + "/HD2D_LampFlare.asset"); return lampFlare;
        }
        static readonly List<Vector4> boxes = new List<Vector4>(); static readonly List<Vector3> circles = new List<Vector3>();
        static System.Random rnd;

        static Sprite Sp(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + "Sprites/" + n + ".png");
        static Texture2D Tx(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Textures/" + n + ".png");
        static Texture2D TxS(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Sprites/" + n + ".png");
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        [MenuItem("HD2D Kit/3 Build sample field", priority = 3)]
        public static void Build()
        {
            // Built while Play is stopping, some pictures stay empty.
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("HD2D Kit: stop Play first."); return; }
            EnsureArt();
            // Right after the package changed, its pictures may not be loaded yet, and every face would be white.
            if (Tx("HD2D_TileStreet") == null || Sp("HD2D_Hero") == null)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                if (Tx("HD2D_TileStreet") == null || Sp("HD2D_Hero") == null) { Debug.LogError("HD2D Kit: cannot load the pictures in " + Art + ". Wait for the import and try again."); return; }
            }
            var (baseP, fieldP) = HD2DKitSetup.EnsureVolumes();
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets", "HD2DKitSample");
            if (AssetDatabase.IsValidFolder(Gen)) AssetDatabase.DeleteAsset(Gen);
            AssetDatabase.CreateFolder(Dir, "Generated");
            pendingMats.Clear(); spriteMat = null; texRecords.Clear(); nightCones.Clear(); nightFlares.Clear(); coneMesh = null; coneMat = null; lampFlare = null; glowRs.Clear(); glowScale.Clear(); nightLights.Clear(); flick.Clear(); boxes.Clear(); circles.Clear(); rnd = new System.Random(7);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            root = new GameObject("Field").transform;
            MakeHeights();
            var terrain = MakeGround();
            MakeSea();
            var houses = new GameObject("Houses").transform; houses.SetParent(root);
            House(houses, -12f, 2f, 8f, 6f, 5.2f, 0); House(houses, 0f, 6f, 7f, 6f, 6.0f, 1); House(houses, 12f, 1f, 8f, 6f, 4.6f, 2);
            Props();
            var hero = Hero(terrain);
            var sun = Lights();
            MakeCamera(hero, baseP, fieldP, out var baseVol, out var fieldVol);
            Atmosphere(sun);
            TimeOfDaySetup(sun, fieldVol);
            // Everything but the hero and the light effects is scenery and is drawn in blocks. The cones of the lamps are light.
            var effects = new List<Transform> { hero.transform, root.Find("Atmosphere") }; foreach (var c in nightCones) effects.Add(c.transform);
            if (!HD2DKitSetup.DrawsInBlocks()) Debug.LogWarning("HD2D Kit: the scenery is drawn pixel by pixel, so it will not pass dot_check.py. Run HD2D Kit > 2 Apply settings and build again.");
            else OneDotScenery.Mark(root, effects.ToArray());
            terrain.obstacles = new List<Vector3>(circles);
            var h = hero.GetComponent<HD2DHero>(); h.boxes = new List<Vector4>(boxes);
            // Save the materials last, with all values and pictures in them. Saved first and filled later, a reload in between empties them.
            foreach (var kv in pendingMats) AssetDatabase.CreateAsset(kv.Value, kv.Key);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, Dir + "/HD2D_Sample.unity");
            AssetDatabase.SaveAssets();
            // Count missing pictures.
            var missNames = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { Gen }))
            {
                // read the saved file, not the memory
                var path = AssetDatabase.GUIDToAssetPath(guid); var lines = File.ReadAllLines(path); var mm = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mm == null || !(mm.shader.name == "HD2DKit/Ground" || mm.shader.name == "HD2DKit/Box" || mm.shader.name == "HD2DKit/Water")) continue;   // shaders that always need their pictures
                for (int k = 0; k + 1 < lines.Length; k++)
                {
                    var t = lines[k].Trim(); if (!t.StartsWith("- _") || !t.EndsWith("Map:") || t.StartsWith("- _BaseMap")) continue;
                    if (lines[k + 1].Contains("fileID: 0}") && mm.HasProperty(t.Substring(2, t.Length - 3)) && ShaderUses(mm, t.Substring(2, t.Length - 3))) missNames.Add(mm.name + "." + t.Substring(2, t.Length - 3));
                }
            }
            // Were the values saved too?
            foreach (var (f, key) in new[] { ("Ground.mat", "_GrassSat: 0.8"), ("Water.mat", "_DepthFar: 5.5") })
                if (!File.ReadAllText(Gen + "/" + f).Contains(key)) missNames.Add(f + " value (" + key + ")");
            if (missNames.Count > 0) Debug.LogError("HD2D Kit: materials without a picture: " + missNames.Count + ": " + string.Join(", ", missNames));
            Debug.Log("HD2D Kit: built " + Dir + "/HD2D_Sample.unity. Play to walk: WASD, Shift runs, F6 changes the time of day.");
        }

        // The pictures of a new package can be imported before the import rules. Import them again.
        static void EnsureArt()
        {
            var ti = AssetImporter.GetAtPath(Art + "Sprites/HD2D_Hero.png") as TextureImporter;
            if (ti != null && ti.textureType == TextureImporterType.Sprite && Mathf.Approximately(ti.spritePixelsPerUnit, 32f) && ti.filterMode == FilterMode.Point) return;
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Art.TrimEnd('/') }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g); if (!(AssetImporter.GetAtPath(p) is TextureImporter t)) continue;
                if (p.Contains("/Sprites/")) HD2DPixelImport.AsSprite(t); else HD2DPixelImport.AsTexture(t); t.SaveAndReimport();
            }
        }

        // ---- heights: quay 1 m, street, town 4 m, hill 8 to 10 m, sea -2.5 m
        static float Hg(int i, int j) { i = Mathf.Clamp(i, 0, N - 1); j = Mathf.Clamp(j, 0, N - 1); return H[j * N + i]; }
        public static float Hat(float x, float z)
        {
            float fx = x - X0, fz = z - Z0; int i = Mathf.Clamp((int)fx, 0, N - 2), j = Mathf.Clamp((int)fz, 0, N - 2); float u = fx - i, v = fz - j;
            return Mathf.Lerp(Mathf.Lerp(Hg(i, j), Hg(i + 1, j), u), Mathf.Lerp(Hg(i, j + 1), Hg(i + 1, j + 1), u), v);
        }
        // The cliff has two steps. Its edges, the width of the ledge and the heights each follow their own wave.
        static float E1(float x) => 17f + 2.2f * Mathf.Sin(x * 0.17f + 0.4f) + 0.7f * Mathf.Sin(x * 0.41f) + (Mathf.PerlinNoise(x * 0.3f, 3.1f) - 0.5f) * 1.6f;
        static float E2(float x) => E1(x) + 2.4f + (Mathf.PerlinNoise(x * 0.21f, 7.7f) - 0.5f) * 2.6f;
        static float Ledge(float x) => 6.2f + (Mathf.PerlinNoise(x * 0.18f, 11.3f) - 0.5f) * 1.4f;
        static void MakeHeights()
        {
            H = new float[N * N]; Paint = new byte[N * N * 4]; Rock = new float[N * N];
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                float x = X0 + i, z = Z0 + j, h;
                float townEdge = -7f + 1.2f * Mathf.Sin(x * 0.31f) + 0.6f * Mathf.Sin(x * 0.83f + 1.3f);   // edge of the town, not straight
                float hillEdge = E1(x);
                if (z < -24f) h = -2.5f;   // sea. The quay drops 3.5 m within one point
                else if (z < townEdge) h = 1f;   // quay
                else
                {
                    // Town 4 m, ledge about 6 m, hill 8 to 10 m, rising smoothly with the distance from the edge. Steps by square make a saw edge.
                    float hill = 8f + Mathf.Clamp01((z - E2(x) - 5f) / 8f) * 2f + (Mathf.PerlinNoise(x * 0.12f, z * 0.12f) - 0.5f) * 1.2f;
                    h = 4f + (Ledge(x) - 4f) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.8f, 0.8f, z - E1(x)))
                           + (hill - Ledge(x)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.8f, 0.8f, z - E2(x)));
                }
                // street from the quay to the town
                if (Mathf.Abs(x) <= 3f && z >= -16f && z <= -4f) h = Mathf.Lerp(1f, 4f, Mathf.InverseLerp(-15f, -5f, z));
                // grassy bank
                if (x < -30f && z >= -22f && z < hillEdge) h = Mathf.Max(1f, Mathf.Lerp(1f, 4f, Mathf.InverseLerp(-20f, -6f, z)));
                H[j * N + i] = h;
                int k = (j * N + i) * 4;
                bool street = (Mathf.Abs(x) <= 3.5f && z >= -17f && z <= 12f) || (z > townEdge + 1f && z < hillEdge - 1f && Mathf.Abs(x) < 20f && (z < 0f || z > 10f));
                bool grass = h >= 7.5f || x < -24f || (h > 3.5f && Mathf.Abs(x) >= 20f) || (z > E1(x) + 0.7f && z < E2(x) - 0.7f);
                Paint[k] = (byte)(street ? 255 : 0); Paint[k + 1] = (byte)(grass && !street ? 255 : 0); Paint[k + 2] = 0;
                Paint[k + 3] = (byte)(h < 1.5f && z < -21.5f && z > -24.5f ? 255 : 0);   // wet shore
                Rock[j * N + i] = z > E1(x) - 1.5f ? 1f : 0f;
            }
        }

        // ---- mesh of the ground, and the tables under the feet of the hero
        static FieldHeightTerrain MakeGround()
        {
            var v = new Vector3[N * N]; var nr = new Vector3[N * N]; var co = new Color32[N * N]; var u2 = new Vector2[N * N];
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                int k = j * N + i; v[k] = P(X0 + i, Hg(i, j), Z0 + j);
                nr[k] = new Vector3(Hg(i - 1, j) - Hg(i + 1, j), 2f, Hg(i, j - 1) - Hg(i, j + 1)).normalized;
                co[k] = new Color32(Paint[k * 4], Paint[k * 4 + 1], Paint[k * 4 + 2], Paint[k * 4 + 3]);
                // Shade at the foot: how much higher the neighbours within 1 and 2 m are.
                float h0 = Hg(i, j), rise = 0f;
                for (int dj = -2; dj <= 2; dj++) for (int di = -2; di <= 2; di++) { if (di == 0 && dj == 0) continue; float w = (Mathf.Abs(di) <= 1 && Mathf.Abs(dj) <= 1) ? 1f : 0.6f; rise = Mathf.Max(rise, (Hg(i + di, j + dj) - h0) * w); }
                u2[k] = new Vector2(Rock[k], Mathf.Clamp01((rise - 0.3f) / 1.2f));
            }
            var t = new List<int>();
            for (int j = 0; j < N - 1; j++) for (int i = 0; i < N - 1; i++) { int a = j * N + i, b = a + 1, c = a + N, d = c + 1; t.AddRange(new[] { a, c, b, b, c, d }); }
            var mesh = new Mesh { name = "HD2D_Ground", indexFormat = IndexFormat.UInt32 }; mesh.vertices = v; mesh.normals = nr; mesh.colors32 = co; mesh.uv2 = u2; mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Gen + "/HD2D_Ground.asset");
            var m = Mat("Ground", "HD2DKit/Ground");
            ST(m, "_HarborMap", Tx("HD2D_TileHarbor")); ST(m, "_StreetMap", Tx("HD2D_TileStreet")); ST(m, "_GrassMap", Tx("HD2D_TileGrass"));
            ST(m, "_WallMap", Tx("HD2D_WallStone")); ST(m, "_DeckMap", Tx("HD2D_Planks")); ST(m, "_RockMap", Tx("HD2D_RockCliff"));
            m.SetFloat("_WallSlope", 0.85f);   // the cliffs of the hill take up to two metres to rise, so some of their triangles are only 40 to 50 degrees steep. At 0.6 those stay grass, as green wedges in the rock
            m.SetFloat("_Bright", 1f); m.SetFloat("_WallLift", 0.45f);
            m.SetColor("_GrassTint", new Color(0.90f, 0.92f, 0.82f)); m.SetColor("_GrassShade", new Color(0.62f, 0.74f, 0.58f)); m.SetFloat("_GrassSat", 0.8f);
            var g = new GameObject("Ground"); g.transform.SetParent(root); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = m;
            // height (float32) and walkable (1)
            var hb = new byte[N * N * 4]; System.Buffer.BlockCopy(H, 0, hb, 0, hb.Length); var fb = new byte[N * N];
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                float h0 = Hg(i, j), md = 0f; for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++) md = Mathf.Max(md, Mathf.Abs(Hg(i + di, j + dj) - h0));
                fb[j * N + i] = (byte)(h0 > 0.3f && md < 0.9f ? 1 : 0);
            }
            File.WriteAllBytes(Gen + "/height.bytes", hb); File.WriteAllBytes(Gen + "/flags.bytes", fb); AssetDatabase.ImportAsset(Gen + "/height.bytes"); AssetDatabase.ImportAsset(Gen + "/flags.bytes");
            var ft = g.AddComponent<FieldHeightTerrain>(); ft.heightData = AssetDatabase.LoadAssetAtPath<TextAsset>(Gen + "/height.bytes"); ft.flagData = AssetDatabase.LoadAssetAtPath<TextAsset>(Gen + "/flags.bytes"); ft.size = N; ft.x0 = X0; ft.z0 = Z0;
            return ft;
        }

        // ---- sea, foam and reflection
        static void MakeSea()
        {
            var wm = Mat("Water", "HD2DKit/Water"); ST(wm, "_SkyMap", Tx("HD2D_CloudSky"));
            wm.SetColor("_Shallow", new Color(0.30f, 0.80f, 0.76f)); wm.SetColor("_Deep", new Color(0.04f, 0.34f, 0.48f)); wm.SetColor("_Sky", new Color(0.72f, 0.87f, 0.96f));
            wm.SetFloat("_DepthFar", 5.5f); wm.SetFloat("_Clear", 5.0f); wm.SetFloat("_Reflect", 0.45f); wm.SetFloat("_Wave", 0.35f); wm.SetFloat("_Refract", 0.012f); wm.SetFloat("_Sparkle", 2.2f); wm.SetVector("_Flow", new Vector4(0.35f, 0.12f, 0f, 0f));
            var wv = new List<Vector3>(); var wc = new List<Color>(); var wt = new List<int>(); var idx = new Dictionary<int, int>();
            var shoreD = new float[N * N]; var q = new Queue<int>();
            for (int k = 0; k < N * N; k++) { shoreD[k] = 1e9f; if (H[k] > 0.3f) { shoreD[k] = 0f; q.Enqueue(k); } }
            while (q.Count > 0) { int c = q.Dequeue(); int ci = c % N, cj = c / N; foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { int ni = ci + di, nj = cj + dj; if (ni < 0 || nj < 0 || ni >= N || nj >= N) continue; int nk = nj * N + ni; if (shoreD[nk] > shoreD[c] + 1f) { shoreD[nk] = shoreD[c] + 1f; q.Enqueue(nk); } } }
            int WV(int i, int j) { int key = j * N + i; if (idx.TryGetValue(key, out var k)) return k; k = wv.Count; idx[key] = k; wv.Add(P(X0 + i, 0f, Z0 + j)); wc.Add(new Color(1, 1, 1, Mathf.Clamp01(shoreD[key] / 7f))); return k; }
            var foamV = new List<Vector3>(); var foamU = new List<Vector2>(); var foamT = new List<int>();
            var qV = new List<Vector3>(); var qN = new List<Vector3>(); var qT = new List<int>();
            var rV = new List<Vector3>(); var rC = new List<Color>(); var rT = new List<int>();
            void QFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n) { int o = qV.Count; qV.AddRange(new[] { a, b, c, d }); qN.AddRange(new[] { n, n, n, n }); qT.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); }
            void Foam(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int o = foamV.Count; foamV.AddRange(new[] { a, b, c, d }); foamU.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }); foamT.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3, o, o + 2, o + 1, o, o + 3, o + 2 }); }
            void Quay(int i, int j)
            {
                float x0 = X0 + i, x1 = x0 + 1f, zf = Z0 + j, zb = zf + 1f, top = Hg(i, j + 1), bot = -2.6f;
                QFace(P(x0, bot, zf), P(x0, top, zf), P(x1, top, zf), P(x1, bot, zf), Vector3.back);   // face to the sea
                QFace(P(x0, top, zf), P(x0, top, zb), P(x1, top, zb), P(x1, top, zf), Vector3.up);   // top
                if (Hg(i - 1, j + 1) <= 0.8f || Hg(i - 1, j) > 0.3f) QFace(P(x0, bot, zb), P(x0, top, zb), P(x0, top, zf), P(x0, bot, zf), Vector3.left);
                if (Hg(i + 1, j + 1) <= 0.8f || Hg(i + 1, j) > 0.3f) QFace(P(x1, bot, zf), P(x1, top, zf), P(x1, top, zb), P(x1, bot, zb), Vector3.right);
                // foam 1.4 m out from the face, and a breaking wave 1.5 m high in front of it
                float y = 0.03f, fz = zf - 0.02f;
                Foam(P(x0, y, fz), P(x1, y, fz), P(x1, y, fz - 1.4f), P(x0, y, fz - 1.4f));
                Foam(P(x0, 0f, fz - 0.02f), P(x1, 0f, fz - 0.02f), P(x1, 1.5f, fz - 0.02f), P(x0, 1.5f, fz - 0.02f));
                // dark strip of reflection, fading outward
                float rl = Mathf.Min(2f, top * 0.8f); int o = rV.Count;
                rV.AddRange(new[] { P(x0, 0.02f, fz), P(x1, 0.02f, fz), P(x1, 0.02f, fz - rl), P(x0, 0.02f, fz - rl) });
                rC.AddRange(new[] { Color.white, Color.white, new Color(1, 1, 1, 0), new Color(1, 1, 1, 0) });
                rT.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            }
            for (int j = 0; j < N - 1; j++) for (int i = 0; i < N - 1; i++)
            {
                if (Hg(i, j) > 0.3f && Hg(i + 1, j) > 0.3f && Hg(i, j + 1) > 0.3f && Hg(i + 1, j + 1) > 0.3f) continue;
                int a0 = WV(i, j), a1 = WV(i, j + 1), a2 = WV(i + 1, j + 1), a3 = WV(i + 1, j); wt.AddRange(new[] { a0, a1, a2, a0, a2, a3 });
                // Quay: a box of stonework. The slope of the height table would show through clear water as a pale band.
                if (Hg(i, j) <= 0.3f && Hg(i, j + 1) > 0.8f) { Quay(i, j); continue; }
                // foam where land lies to the north
                if (Hg(i, j + 1) <= 0.3f && Hg(i, j + 2) > 0.3f)
                {
                    float x = X0 + i, z = Z0 + j + 1, y = 0.03f; int b0 = foamV.Count;
                    foamV.AddRange(new[] { P(x, y, z), P(x + 1, y, z), P(x + 1, y, z - 0.9f), P(x, y, z - 0.9f) });
                    foamU.AddRange(new[] { new Vector2(x, 0), new Vector2(x + 1, 0), new Vector2(x + 1, 1), new Vector2(x, 1) });
                    foamT.AddRange(new[] { b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3 });
                }
            }
            var m = new Mesh { name = "HD2D_Sea", indexFormat = IndexFormat.UInt32 }; m.SetVertices(wv); m.SetColors(wc); m.SetTriangles(wt, 0); m.RecalculateNormals(); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, Gen + "/HD2D_Sea.asset");
            var sea = new GameObject("Sea"); sea.transform.SetParent(root); sea.AddComponent<MeshFilter>().sharedMesh = m; var sr = sea.AddComponent<MeshRenderer>(); sr.sharedMaterial = wm; sr.shadowCastingMode = ShadowCastingMode.Off;
            // open sea
            var far = new Mesh { name = "HD2D_FarSea" };
            far.vertices = new[] { P(-400, 0, -400), P(-400, 0, Z0), P(400, 0, Z0), P(400, 0, -400), P(-400, 0, Z0), P(-400, 0, 400), P(X0, 0, 400), P(X0, 0, Z0), P(X0 + N - 1, 0, Z0), P(X0 + N - 1, 0, 400), P(400, 0, 400), P(400, 0, Z0) };
            far.colors = new Color[12].Populate(new Color(1, 1, 1, 1)); far.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7, 8, 9, 10, 8, 10, 11 }; far.RecalculateNormals(); far.RecalculateBounds();
            AssetDatabase.CreateAsset(far, Gen + "/HD2D_FarSea.asset");
            var fs = new GameObject("FarSea"); fs.transform.SetParent(root); fs.transform.position = P(0, -0.01f, 0); fs.AddComponent<MeshFilter>().sharedMesh = far; var fr = fs.AddComponent<MeshRenderer>(); fr.sharedMaterial = wm; fr.shadowCastingMode = ShadowCastingMode.Off;
            if (foamV.Count > 0)
            {
                var fm = new Mesh { name = "HD2D_Foam" }; fm.SetVertices(foamV); fm.SetUVs(0, foamU); fm.SetTriangles(foamT, 0); fm.RecalculateNormals(); fm.RecalculateBounds(); AssetDatabase.CreateAsset(fm, Gen + "/HD2D_Foam.asset");
                var fo = new GameObject("Foam"); fo.transform.SetParent(root); fo.AddComponent<MeshFilter>().sharedMesh = fm; var r = fo.AddComponent<MeshRenderer>(); r.sharedMaterial = Mat("Foam", "HD2DKit/Foam"); r.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (qV.Count > 0)
            {
                var qm = new Mesh { name = "HD2D_Quay", indexFormat = IndexFormat.UInt32 }; qm.SetVertices(qV); qm.SetNormals(qN); qm.SetTriangles(qT, 0); qm.RecalculateBounds(); AssetDatabase.CreateAsset(qm, Gen + "/HD2D_Quay.asset");
                var qmat = Mat("QuayStone", "HD2DKit/Box"); ST(qmat, "_Map", Tx("HD2D_WallStone")); qmat.SetFloat("_TileM", 4f); qmat.SetFloat("_Lift", 0.45f); qmat.SetFloat("_Peek", 0f);
                var qg = new GameObject("QuayWall"); qg.transform.SetParent(root); qg.AddComponent<MeshFilter>().sharedMesh = qm; qg.AddComponent<MeshRenderer>().sharedMaterial = qmat;
                var rm2 = new Mesh { name = "HD2D_QuayRefl" }; rm2.SetVertices(rV); rm2.SetColors(rC); rm2.SetUVs(0, new Vector2[rV.Count]); rm2.SetTriangles(rT, 0); rm2.RecalculateNormals(); rm2.RecalculateBounds(); AssetDatabase.CreateAsset(rm2, Gen + "/HD2D_QuayRefl.asset");
                var rg2 = new GameObject("WallReflection"); rg2.transform.SetParent(root); rg2.AddComponent<MeshFilter>().sharedMesh = rm2; var rr2 = rg2.AddComponent<MeshRenderer>(); rr2.sharedMaterial = FxMat("QuayRefl", new Color(0.03f, 0.13f, 0.20f, 0.42f), false, null); rr2.shadowCastingMode = ShadowCastingMode.Off; rr2.receiveShadows = false;
            }
            // reflection probe above the harbour
            var pg = new GameObject("SeaReflection"); pg.transform.SetParent(root); pg.transform.position = P(0, 4f, -30f);
            var rp = pg.AddComponent<ReflectionProbe>(); rp.mode = ReflectionProbeMode.Realtime; rp.refreshMode = ReflectionProbeRefreshMode.OnAwake; rp.size = P(120, 40, 60); rp.resolution = 256; rp.boxProjection = false;
        }

        // ---- houses
        static void House(Transform parent, float x, float z, float w, float d, float hgt, int seed)
        {
            float gy = Hat(x, z); var hr = new GameObject("House_" + seed).transform; hr.SetParent(parent);
            var wall = Mat("Plaster" + seed, "HD2DKit/Box"); ST(wall, "_Map", Tx("HD2D_WallPlaster")); wall.SetColor("_Tint", seed == 1 ? new Color(0.97f, 0.94f, 0.88f) : Color.white); wall.SetFloat("_TileM", 4f); wall.SetFloat("_Lift", 0.3f);
            var body = Prim(PrimitiveType.Cube, "Body", P(x, gy + hgt / 2f - 0.3f, z), P(w, hgt + 0.6f, d), wall, hr);
            var roof = Mat("Roof" + seed, "HD2DKit/Box"); ST(roof, "_Map", Tx("HD2D_Roof")); roof.SetColor("_Tint", seed == 2 ? new Color(0.90f, 0.82f, 0.80f) : new Color(0.96f, 0.94f, 0.92f)); roof.SetFloat("_TileM", 4f); roof.SetFloat("_Lift", 0.3f); roof.SetFloat("_Sat", 0.72f); roof.SetFloat("_Vary", 1f);   // less saturated, with variation by tile
            float ry = gy + hgt, rh = d * 0.45f, ov = 0.35f;   // ridge and eaves
            var rm = new Mesh { name = "Roof_" + seed };
            Vector3 a = P(-w / 2 - ov, 0, -d / 2 - ov), b = P(w / 2 + ov, 0, -d / 2 - ov), c = P(w / 2 + ov, rh, 0), e = P(-w / 2 - ov, rh, 0), f = P(-w / 2 - ov, 0, d / 2 + ov), g = P(w / 2 + ov, 0, d / 2 + ov);
            rm.vertices = new[] { a, e, c, b, g, c, e, f };
            rm.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };
            rm.RecalculateNormals(); rm.RecalculateBounds(); AssetDatabase.CreateAsset(rm, Gen + "/Roof_" + seed + ".asset");
            var rg = new GameObject("Roof"); rg.transform.SetParent(hr); rg.transform.position = P(x, ry, z); rg.AddComponent<MeshFilter>().sharedMesh = rm;
            rg.AddComponent<MeshRenderer>().sharedMaterials = new[] { roof };
            // gable, as a mesh of its own
            var gm = new Mesh { name = "Gable_" + seed }; gm.vertices = new[] { P(-w / 2, 0, -d / 2), P(-w / 2, rh - 0.1f, 0), P(-w / 2, 0, d / 2), P(w / 2, 0, -d / 2), P(w / 2, 0, d / 2), P(w / 2, rh - 0.1f, 0) };
            gm.triangles = new[] { 0, 2, 1, 3, 5, 4 }; gm.RecalculateNormals(); AssetDatabase.CreateAsset(gm, Gen + "/Gable_" + seed + ".asset");
            var gg = new GameObject("Gable"); gg.transform.SetParent(hr); gg.transform.position = P(x, ry, z); gg.AddComponent<MeshFilter>().sharedMesh = gm; gg.AddComponent<MeshRenderer>().sharedMaterial = wall;
            // door and windows on the front, 32 px = 1 m
            float fz = z - d / 2f - 0.02f;
            Face(hr, "Door", TxS("HD2D_DoorBlue"), P(x + (seed - 1) * 1.2f, gy, fz));
            foreach (float wx in new[] { x - w / 2f + 1.4f, x + w / 2f - 1.4f })
            {
                var win = TxS("HD2D_WinShutter"); float wy = gy + (hgt > 4.8f ? 2.9f : 2.2f) - win.height / 64f;
                Face(hr, "Window", win, P(wx, wy, fz));
                // lit windows: 60% bright, 25% dim, 15% dark
                var lit = Prim(PrimitiveType.Quad, "NightLit", P(wx, wy + win.height / 64f, fz - 0.02f), P(win.width / 32f, win.height / 32f, 1f), FxMat("WinLit", Color.white, false, Tx("HD2D_WinShutterLit")), hr);
                var lr = lit.GetComponent<MeshRenderer>(); lr.shadowCastingMode = ShadowCastingMode.Off; lr.enabled = false; double qq = rnd.NextDouble(); glowRs.Add(lr); glowScale.Add(qq < 0.6 ? 1f : qq < 0.85 ? 0.55f : 0f);
                var l = new GameObject("WindowLight").AddComponent<Light>(); l.transform.SetParent(hr); l.transform.position = P(wx, wy + 1f, fz - 1.2f); l.type = LightType.Point; l.range = 7f; l.intensity = 2.6f; l.color = new Color(1f, 0.72f, 0.42f); l.shadows = LightShadows.None; l.enabled = false; nightLights.Add(l); flick.Add(false);
            }
            boxes.Add(new Vector4(x - w / 2f, z - d / 2f, x + w / 2f, z + d / 2f));
        }
        static void Face(Transform parent, string nm, Texture2D tex, Vector3 bottom)
        {
            var m = pendingMats.TryGetValue(Gen + "/Face_" + tex.name + ".mat", out var fm) ? fm : Mat("Face_" + tex.name, "HD2DKit/Box"); ST(m, "_Map", tex); m.SetFloat("_UseUV", 1f); m.SetFloat("_Cutoff", 0.5f); m.SetFloat("_Lift", 0.3f);
            var q = Prim(PrimitiveType.Quad, nm, bottom + P(0, tex.height / 64f, 0), P(tex.width / 32f, tex.height / 32f, 1f), m, parent); q.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---- plants, props and lamps
        static Material spriteMat;
        static GameObject Board(string nm, Sprite s, Vector3 pos, float wind, bool castShadow, Transform parent)
        {
            if (spriteMat == null) { spriteMat = Mat("Sprite_PixelLit", "HD2DKit/PixelSpriteLit"); spriteMat.SetFloat("_Cutoff", 0.5f); spriteMat.SetFloat("_Wrap", 0.5f); spriteMat.SetFloat("_ShadowSampleToLight", 0.3f); }
            var r = new GameObject(nm); r.transform.SetParent(parent); r.transform.position = pos;
            void Part(string pn, bool faceCam, ShadowCastingMode cast)
            {
                var g = new GameObject(pn); g.transform.SetParent(r.transform, false); g.AddComponent<MeshFilter>(); var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = spriteMat; mr.shadowCastingMode = cast;
                var bb = g.AddComponent<PixelBillboard>(); bb.sprite = s; bb.faceCamera = faceCam; bb.wind = wind; bb.Apply(); if (!faceCam) g.AddComponent<FaceSun>();
            }
            Part("Sprite", true, ShadowCastingMode.Off);
            if (castShadow) Part("ShadowBoard", false, ShadowCastingMode.ShadowsOnly);   // hundreds of small shadows would cost a frame
            return r;
        }
        static void Props()
        {
            var pr = new GameObject("Props").transform; pr.SetParent(root);
            // Trees and bushes. The tips sway by 5 cm; more looks like water.
            foreach (var (x, z) in new[] { (-20f, 4f), (20f, 9f), (-6f, 13f) }) { Board("Tree", Sp("HD2D_Plane"), P(x, Hat(x, z), z), 0.05f, true, pr); circles.Add(P(x, z, 0.45f)); }
            foreach (var (x, z) in new[] { (-34f, 22f), (-30f, 25f), (26f, 24f) }) { Board("Cypress", Sp("HD2D_Cypress"), P(x, Hat(x, z), z), 0.05f, true, pr); circles.Add(P(x, z, 0.35f)); }
            foreach (var (x, z) in new[] { (-17f, -3f), (6f, -2f), (16f, -4f), (-36f, -10f), (-26f, 14f), (24f, 14f) }) Board("Bush", Sp("HD2D_Bush"), P(x, Hat(x, z), z), 0.04f, true, pr);
            // Grass, flowers and stones in groups, never evenly.
            foreach (var (cx, cz, n) in new[] { (-38f, -14f, 14), (-28f, 18f, 14), (22f, 20f, 12), (-18f, 9f, 8), (30f, -2f, 8), (8f, -20f, 6), (-8f, -21f, 6) })
                for (int k = 0; k < n; k++)
                {
                    float x = cx + (float)(rnd.NextDouble() - 0.5) * 7f, z = cz + (float)(rnd.NextDouble() - 0.5) * 5f; double p = rnd.NextDouble();
                    Board("Small", p < 0.55 ? Sp("HD2D_Tuft") : p < 0.8 ? Sp("HD2D_Flowers") : Sp("HD2D_Pebbles"), P(x, Hat(x, z), z), p < 0.8 ? 0.06f : 0f, false, pr);
                }
            // Edge of the cliff: tufts and bushes above, rubble below, so that no straight line remains.
            for (float x = -46f; x < 46f; x += 0.7f + (float)rnd.NextDouble() * 0.9f)
            {
                if (Mathf.Abs(x) <= 4f) continue;
                foreach (var e in new[] { E1(x), E2(x) })
                {
                    float zt = e + 0.55f + (float)rnd.NextDouble() * 0.4f; double p = rnd.NextDouble();
                    Board("EdgeGrass", p < 0.18 ? Sp("HD2D_Bush") : p < 0.85 ? Sp("HD2D_Tuft") : Sp("HD2D_Flowers"), P(x, Hat(x, zt), zt), 0.05f, false, pr);
                    if (rnd.NextDouble() < 0.45) { float zf = e - 1.0f - (float)rnd.NextDouble() * 0.5f; double q = rnd.NextDouble(); Board("Scree", q < 0.5 ? Sp("HD2D_Pebbles") : Sp("HD2D_Tuft"), P(x + 0.3f, Hat(x + 0.3f, zf), zf), q < 0.5 ? 0f : 0.05f, false, pr); }
                }
            }
            foreach (var (x, z) in new[] { (-14f, 19f), (10f, 19.5f), (30f, 18f) }) { Board("Boulder", Sp("HD2D_Boulder"), P(x, Hat(x, z) - 0.1f, z), 0f, true, pr); circles.Add(P(x, z, 0.9f)); }
            // crates and barrels are solid
            var crate = Mat("Crate", "HD2DKit/Box"); ST(crate, "_Map", TxS("HD2D_Crate")); crate.SetFloat("_UseUV", 1f); crate.SetFloat("_Cutoff", 0f); crate.SetFloat("_Peek", 0f); crate.SetFloat("_Sat", 0.86f);
            var barrel = Mat("Barrel", "HD2DKit/Box"); ST(barrel, "_Map", TxS("HD2D_Barrel")); barrel.SetFloat("_UseUV", 1f); barrel.SetFloat("_Cutoff", 0f); barrel.SetFloat("_Peek", 0f); barrel.SetFloat("_Sat", 0.86f);
            foreach (var (x, z) in new[] { (8f, -18f), (9.1f, -18.2f), (8.5f, -17f) }) { Prim(PrimitiveType.Cube, "Crate", P(x, Hat(x, z) + 0.5f, z), P(1f, 1f, 1f), crate, pr); circles.Add(P(x, z, 0.6f)); }
            foreach (var (x, z) in new[] { (-9f, -18f), (-10f, -18.5f) }) { Prim(PrimitiveType.Cylinder, "Barrel", P(x, Hat(x, z) + 0.55f, z), P(0.8f, 0.55f, 0.8f), barrel, pr); circles.Add(P(x, z, 0.45f)); }
            // lamps: only the glass glows, with a point light that flickers a little
            foreach (var (x, z) in new[] { (-4.5f, -12f), (4.5f, -8f), (-6f, -19f) })
            {
                float gy = Hat(x, z); var lamp = Board("Lamp", Sp("HD2D_Lamp"), P(x, gy, z), 0f, true, pr); var s = Sp("HD2D_Lamp");
                var lit = Prim(PrimitiveType.Quad, "NightLit", P(x, gy + s.rect.height / 64f, z - 0.03f), P(s.rect.width / 32f, s.rect.height / 32f, 1f), FxMat("LampLit", Color.white, false, Tx("HD2D_LampLit")), lamp.transform);
                var lr = lit.GetComponent<MeshRenderer>(); lr.shadowCastingMode = ShadowCastingMode.Off; lr.enabled = false; glowRs.Add(lr); glowScale.Add(1.6f);
                var l = new GameObject("LampLight").AddComponent<Light>(); l.transform.SetParent(lamp.transform); l.transform.position = P(x, gy + s.rect.height / 32f * 0.86f, z - 0.4f); l.type = LightType.Point; l.range = 9f; l.intensity = 5.5f; l.color = new Color(1f, 0.66f, 0.36f); l.shadows = LightShadows.None; l.enabled = false; nightLights.Add(l); flick.Add(true);
                // cone of light and flare, lit by TimeOfDay at night
                float hh = s.rect.height / 32f * 0.86f; var head = P(x, gy + hh, z - 0.05f);
                var cone = new GameObject("LampCone"); cone.transform.SetParent(lamp.transform); cone.transform.position = head; cone.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                cone.AddComponent<MeshFilter>().sharedMesh = ConeMesh(0.12f, 1.7f, hh + 0.1f); var cr = cone.AddComponent<MeshRenderer>(); cr.sharedMaterial = ConeMat(); cr.shadowCastingMode = ShadowCastingMode.Off; cr.receiveShadows = false; cr.enabled = false; nightCones.Add(cr);
                var fl = l.gameObject.AddComponent<LensFlareComponentSRP>(); fl.lensFlareData = LampFlare(); fl.intensity = 0.45f; fl.scale = 0.45f; fl.useOcclusion = true; fl.occlusionRadius = 0.15f; fl.sampleCount = 8; fl.maxAttenuationDistance = 45f; fl.attenuationByLightShape = false; fl.enabled = false; nightFlares.Add(fl);
                circles.Add(P(x, z, 0.2f));
            }
        }

        // ---- hero: the board, its shadow board, and a contact shadow
        static GameObject Hero(FieldHeightTerrain terrain)
        {
            float x = 0f, z = -19f; var s = Sp("HD2D_Hero");
            var hero = Board("Hero", s, P(x, Hat(x, z), z), 0f, true, root);
            var blob = Prim(PrimitiveType.Quad, "GroundShadow", P(x, Hat(x, z) + 0.02f, z), P(0.5f, 0.25f, 1f), FxMat("HeroBlob", new Color(0, 0, 0, 0.45f), false, TxS("HD2D_ShadowBlob")), hero.transform, 90f);
            blob.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var h = hero.AddComponent<HD2DHero>(); h.terrain = terrain; h.down = s; h.circles = circles;
            return hero;
        }

        // ---- sun, sky and fog by day
        static Light Lights()
        {
            var sg = new GameObject("Sun"); var sun = sg.AddComponent<Light>(); sun.type = LightType.Directional; sg.transform.rotation = Quaternion.Euler(42f, 60f, 0f);
            sun.color = new Color(1f, 0.85f, 0.64f); sun.intensity = 2f; sun.shadows = LightShadows.Soft; sun.shadowStrength = 1f; sun.shadowBias = 0.05f; sun.shadowNormalBias = 0.4f;
            RenderSettings.sun = sun; RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.50f, 0.57f, 0.82f); RenderSettings.ambientEquatorColor = new Color(0.54f, 0.50f, 0.52f); RenderSettings.ambientGroundColor = new Color(0.36f, 0.32f, 0.30f); RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(0.66f, 0.80f, 0.92f); RenderSettings.fogStartDistance = 140f; RenderSettings.fogEndDistance = 620f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            return sun;
        }

        // ---- camera and volumes: base (priority 0) and override of the field (10)
        static Camera MakeCamera(GameObject hero, VolumeProfile baseP, VolumeProfile fieldP, out Volume baseVol, out Volume fieldVol)
        {
            var cg = new GameObject("Main Camera"); cg.tag = "MainCamera"; var cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.62f, 0.78f, 0.92f); cam.nearClipPlane = 1f; cam.farClipPlane = 700f; cam.allowHDR = true;
            var acd = cg.AddComponent<UniversalAdditionalCameraData>(); acd.renderPostProcessing = true; acd.antialiasing = AntialiasingMode.None; acd.renderShadows = true; acd.requiresDepthOption = CameraOverrideOption.On;
            var vb = new GameObject("PostFx"); baseVol = vb.AddComponent<Volume>(); baseVol.isGlobal = true; baseVol.priority = 0; baseVol.sharedProfile = baseP;
            var vf = new GameObject("FieldVolume"); fieldVol = vf.AddComponent<Volume>(); fieldVol.isGlobal = true; fieldVol.priority = 10; fieldVol.sharedProfile = fieldP;
            var dio = cg.AddComponent<DioramaCamera>(); dio.target = hero.transform; dio.fieldOfView = 28f; dio.pitch = 18f; dio.yaw = 0f; dio.distance = 30f; dio.focusHeight = 1.1f; dio.followSharpness = 6f; dio.focusVolume = baseVol; dio.Snap();
            cg.AddComponent<WholeDots>();   // pictures of 32 dots a metre
            var st = cg.AddComponent<SeeThrough>(); st.minHeight = 99f;   // trees stay solid; houses open by _Peek
            cg.AddComponent<ShadowRange>();
            cg.AddComponent<FxOverlay>();   // part of the graded look of this sample
            return cam;
        }

        // ---- shafts, dust, sparkle on the sea
        static void Atmosphere(Light sun)
        {
            var fx = new GameObject("Atmosphere").transform; fx.SetParent(root);
            var shaft = FxMat("Shaft", new Color(1.7f, 1.55f, 1.1f, 0.12f), true, Tx("HD2D_Shaft"));
            var fwd = sun.transform.forward; var camDir = Quaternion.Euler(18f, 0f, 0f) * Vector3.forward; var side = Vector3.Cross(fwd, camDir).normalized;
            int n = 0; var shafts = new List<GameObject>();
            foreach (var (x, z, len, w, a) in new[] { (-14f, -2f, 16f, 1.0f, 0.8f), (6f, 4f, 18f, 1.2f, 0.9f), (18f, -3f, 15f, 0.7f, 0.7f), (-26f, 10f, 15f, 0.8f, 0.7f) })
            {
                var bottom = P(x, Hat(x, z), z); var top = bottom - fwd * len; var s2 = side * (w * 0.7f / 2f);
                var m = new Mesh { name = "Shaft_" + (++n) }; m.vertices = new[] { bottom - s2, top - s2, top + s2, bottom + s2 }; m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.RecalculateNormals(); m.RecalculateBounds();
                AssetDatabase.CreateAsset(m, Gen + "/Shaft_" + n + ".asset");
                var g = new GameObject("Shaft_" + n); g.transform.SetParent(fx); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = shaft; r.shadowCastingMode = ShadowCastingMode.Off;
                var mpb = new MaterialPropertyBlock(); mpb.SetColor("_BaseColor", new Color(1.6f, 1.45f, 1.15f, 0.3f * a)); r.SetPropertyBlock(mpb); shafts.Add(g);
            }
            dayOnly = shafts.ToArray();
            Particles("Dust", fx, P(0f, 6f, -6f), FxMat("Dust", new Color(1.35f, 1.12f, 0.78f, 1f), true, Tx("HD2D_SoftDot")), 400, 40f, 9f, 0.17f, P(80f, 6f, 40f), P(0.25f, 0.04f, 0.06f), 0.25f, 0.55f);
            Particles("SeaSparkle", fx, P(0f, 0.08f, -36f), FxMat("SeaSpark", new Color(2.4f, 2.3f, 2.0f, 1f), true, Tx("HD2D_SoftDot")), 300, 90f, 1.1f, 0.07f, P(96f, 0.05f, 22f), P(0.15f, 0f, 0.05f), 0f, 1f);
        }
        static GameObject[] dayOnly;
        static void Particles(string name, Transform parent, Vector3 at, Material mat, int max, float rate, float life, float size, Vector3 box, Vector3 vel, float noise, float alpha)
        {
            var g = new GameObject(name); g.transform.SetParent(parent); g.transform.position = at;
            var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.prewarm = true; main.duration = 5f; main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life * 1.2f); main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.8f, size * 2.4f); main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = rate; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box;
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = vel.x; v.y = vel.y; v.z = vel.z;
            if (noise > 0f) { var nz = ps.noise; nz.enabled = true; nz.strength = noise; nz.frequency = 0.9f; nz.scrollSpeed = 0.6f; }
            var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, 0.25f), new GradientAlphaKey(alpha, 0.7f), new GradientAlphaKey(0f, 1f) }); col.color = gr;
            var pr = g.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = mat; pr.renderMode = ParticleSystemRenderMode.Billboard; pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false; pr.maxParticleSize = 1f;
        }

        // ---- times of day
        static void TimeOfDaySetup(Light sun, Volume fieldVol)
        {
            var td = new GameObject("TimeOfDay").AddComponent<TimeOfDay>(); td.transform.SetParent(root);
            td.sun = sun; td.volume = fieldVol;
            var seas = new List<Renderer>(); foreach (var nm in new[] { "Sea", "FarSea" }) { var t = root.Find(nm); if (t != null) seas.Add(t.GetComponent<Renderer>()); }
            td.seas = seas.ToArray(); td.nightGlows = glowRs.ToArray(); td.glowColor = new Color(1.8f, 1.55f, 1.3f, 1f); td.glowScale = glowScale.ToArray();
            td.nightLights = nightLights.ToArray(); td.flicker = flick.ToArray(); td.dayOnly = dayOnly;
            td.nightCones = nightCones.ToArray(); td.coneColor = new Color(1f, 0.66f, 0.36f, 0.16f); td.nightFlares = nightFlares.ToArray();
            TimeOfDay.Preset Pr(string n) => new TimeOfDay.Preset { name = n };
            var mo = Pr("Morning"); mo.sunAngles = P(17f, 32f, 0f); mo.sunColor = new Color(1f, 0.84f, 0.66f); mo.sunIntensity = 1.75f; mo.ambSky = new Color(0.62f, 0.70f, 0.88f); mo.ambEquator = new Color(0.66f, 0.64f, 0.66f); mo.ambGround = new Color(0.38f, 0.36f, 0.38f);
            mo.background = new Color(0.93f, 0.88f, 0.84f); mo.fogColor = new Color(0.93f, 0.90f, 0.88f); mo.fogStart = 25f; mo.fogEnd = 260f; mo.exposure = 0.2f; mo.contrast = 26f; mo.saturation = 12f; mo.temperature = -4f; mo.colorFilter = new Color(1.0f, 0.98f, 0.97f);
            mo.seaShallow = new Color(0.24f, 0.74f, 0.74f); mo.seaDeep = new Color(0.05f, 0.33f, 0.50f); mo.seaSky = new Color(0.94f, 0.90f, 0.88f); mo.seaSparkle = 2.6f; mo.glow = 0f; mo.lighthouse = 0.6f; mo.beam = 0.2f; mo.dayOnly = true;
            var no = Pr("Day"); no.sunAngles = P(42f, 60f, 0f); no.sunColor = new Color(1f, 0.85f, 0.64f); no.sunIntensity = 2f; no.ambSky = new Color(0.50f, 0.57f, 0.82f); no.ambEquator = new Color(0.54f, 0.50f, 0.52f); no.ambGround = new Color(0.36f, 0.32f, 0.30f);
            no.background = new Color(0.62f, 0.78f, 0.92f); no.fogColor = new Color(0.66f, 0.80f, 0.92f); no.fogStart = 140f; no.fogEnd = 620f; no.exposure = 0.1f; no.contrast = 42f; no.saturation = 28f; no.temperature = -14f; no.colorFilter = new Color(1f, 0.99f, 0.97f);
            no.seaShallow = new Color(0.20f, 0.72f, 0.70f); no.seaDeep = new Color(0.03f, 0.30f, 0.46f); no.seaSky = new Color(0.72f, 0.87f, 0.96f); no.seaSparkle = 2.2f; no.glow = 0f; no.lighthouse = 1f; no.beam = 0.25f; no.dayOnly = true;
            var du = Pr("Dusk"); du.sunAngles = P(13f, 75f, 0f); du.sunColor = new Color(1f, 0.56f, 0.30f); du.sunIntensity = 1.9f; du.ambSky = new Color(0.52f, 0.42f, 0.66f); du.ambEquator = new Color(0.62f, 0.44f, 0.44f); du.ambGround = new Color(0.30f, 0.24f, 0.26f);
            du.background = new Color(0.96f, 0.64f, 0.50f); du.fogColor = new Color(0.92f, 0.62f, 0.52f); du.fogStart = 90f; du.fogEnd = 520f; du.exposure = 0.02f; du.contrast = 40f; du.saturation = 30f; du.temperature = 22f; du.colorFilter = new Color(1.02f, 0.96f, 0.94f);
            du.seaShallow = new Color(0.66f, 0.56f, 0.50f); du.seaDeep = new Color(0.34f, 0.28f, 0.42f); du.seaSky = new Color(1.0f, 0.72f, 0.46f); du.seaSparkle = 3.4f; du.glow = 0.55f; du.lighthouse = 1.6f; du.beam = 0.7f; du.dayOnly = true;
            var ni = Pr("Night"); ni.sunAngles = P(48f, -35f, 0f); ni.sunColor = new Color(0.60f, 0.70f, 1f); ni.sunIntensity = 0.55f; ni.ambSky = new Color(0.22f, 0.28f, 0.50f); ni.ambEquator = new Color(0.16f, 0.18f, 0.30f); ni.ambGround = new Color(0.09f, 0.09f, 0.13f);
            ni.background = new Color(0.04f, 0.06f, 0.15f); ni.fogColor = new Color(0.06f, 0.08f, 0.17f); ni.fogStart = 80f; ni.fogEnd = 460f; ni.exposure = 0.35f; ni.contrast = 30f; ni.saturation = 6f; ni.temperature = -12f; ni.colorFilter = new Color(0.92f, 0.96f, 1.06f);
            ni.seaShallow = new Color(0.10f, 0.26f, 0.36f); ni.seaDeep = new Color(0.03f, 0.08f, 0.18f); ni.seaSky = new Color(0.24f, 0.32f, 0.52f); ni.seaSparkle = 1.8f; ni.glow = 1f; ni.lighthouse = 3.2f; ni.beam = 1.0f; ni.dayOnly = false;
            td.presets = new[] { mo, no, du, ni }; td.index = 1;
        }

        // ---- tools
        static Material Mat(string nm, string shader)
        {
            var sh = Shader.Find(shader); if (sh == null) { Debug.LogError("HD2D Kit: missing shader " + shader); sh = Shader.Find("Universal Render Pipeline/Lit"); }
            var m = new Material(sh) { name = nm }; pendingMats[Gen + "/" + nm + ".mat"] = m; return m;   // written to a file at the end of Build
        }
        static Material FxMat(string nm, Color c, bool additive, Texture2D tex)
        {
            var path = Gen + "/Fx_" + nm + ".mat"; if (pendingMats.TryGetValue(path, out var m)) return m;
            m = new Material(Shader.Find("HD2DKit/FxUnlit")) { name = nm }; ST(m, "_BaseMap", tex); m.SetColor("_BaseColor", c); m.SetFloat("_Blend", additive ? 1f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            pendingMats[path] = m; return m;
        }
        static GameObject Prim(PrimitiveType t, string nm, Vector3 pos, Vector3 scale, Material m, Transform parent, float rollX = 0f)
        {
            var g = GameObject.CreatePrimitive(t); g.name = nm; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(parent); g.transform.position = pos; g.transform.localScale = scale;
            if (rollX != 0f) g.transform.rotation = Quaternion.Euler(rollX, 0f, 0f);
            g.GetComponent<MeshRenderer>().sharedMaterial = m; return g;
        }
        static readonly Dictionary<string, Material> pendingMats = new Dictionary<string, Material>();
        static readonly List<(Material, string, string)> texRecords = new List<(Material, string, string)>();
        static void ST(Material m, string prop, Texture tex) { m.SetTexture(prop, tex); if (tex != null) texRecords.Add((m, prop, AssetDatabase.GetAssetPath(tex))); }
        static bool ShaderUses(Material m, string prop) => m.shader.FindPropertyIndex(prop) >= 0;
        static T[] Populate<T>(this T[] a, T v) { for (int i = 0; i < a.Length; i++) a[i] = v; return a; }
    }
}
