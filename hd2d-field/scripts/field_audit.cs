// Unity CLI script eval. Inspect the active field without changing scenes or assets.
// Set the expected project-relative asset and optional sub-sprite in a working copy.
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;
using System.Collections.Generic;
string heroName = "Hero";
string expectedPath = "";
string expectedSprite = "";

var scene = SceneManager.GetActiveScene();
var roots = scene.GetRootGameObjects();
var issues = new List<string>();
var heroes = roots.SelectMany(r => r.GetComponentsInChildren<Transform>())
    .Where(t => t.name == heroName && t.gameObject.activeInHierarchy).ToArray();
var cameras = roots.SelectMany(r => r.GetComponentsInChildren<Camera>())
    .Where(c => c.isActiveAndEnabled && c.CompareTag("MainCamera")).ToArray();
if (heroes.Length != 1) issues.Add($"active {heroName}: {heroes.Length}");
if (cameras.Length != 1) issues.Add($"active MainCamera: {cameras.Length}");
Sprite portrait = null;
if (heroes.Length == 1)
{
    var hero = heroes[0];
    var board = hero.GetComponent<HD2DKit.PixelBillboard>() ?? hero.GetComponentInChildren<HD2DKit.PixelBillboard>();
    var sr = hero.GetComponentInChildren<SpriteRenderer>();
    portrait = board ? board.sprite : sr ? sr.sprite : null;
    if (!portrait) issues.Add("no hero sprite");
    if (cameras.Length == 1)
    {
        var follow = cameras[0].GetComponent<HD2DKit.DioramaCamera>();
        if (follow && (!follow.target || !follow.target.IsChildOf(hero))) issues.Add("check camera target");
    }
}
string path = portrait ? AssetDatabase.GetAssetPath(portrait) : "";
string sprite = portrait ? portrait.name : "";
if (expectedPath.Length > 0 && path != expectedPath) issues.Add("unexpected hero asset");
if (expectedSprite.Length > 0 && sprite != expectedSprite) issues.Add("unexpected sub-sprite");

// Inspect textures actually bound to scene renderers, including billboard sprites.
// Compare aspect after import, allowing one pixel of rounding on the shorter side.
var textures = new HashSet<Texture2D>();
var materials = new HashSet<Material>();
foreach (var root in roots)
{
    foreach (var b in root.GetComponentsInChildren<HD2DKit.PixelBillboard>())
        if (b.sprite) textures.Add(b.sprite.texture);
    foreach (var renderer in root.GetComponentsInChildren<Renderer>())
    {
        if (!renderer.enabled) continue;
        if (renderer is SpriteRenderer sr && sr.sprite) textures.Add(sr.sprite.texture);
        foreach (var m in renderer.sharedMaterials)
        {
            if (!m || !materials.Add(m) || !m.shader) continue;
            foreach (var key in m.GetTexturePropertyNames())
                if (m.GetTexture(key) is Texture2D tex) textures.Add(tex);
        }
    }
}
int checkedTextures = 0;
var distorted = new List<string>();
foreach (var tex in textures)
{
    if (!tex) continue;
    var file = AssetDatabase.GetAssetPath(tex);
    if (!(AssetImporter.GetAtPath(file) is TextureImporter ti)) continue;
    ti.GetSourceTextureWidthAndHeight(out int w, out int h);
    if (w <= 0 || h <= 0) continue;
    checkedTextures++;
    if (System.Math.Abs((long)tex.width*h - (long)tex.height*w) > System.Math.Max(w,h))
        distorted.Add($"{file} {w}x{h} -> {tex.width}x{tex.height}");
}
if (distorted.Count > 0) issues.Add("check import aspect");
return new { scene = scene.path, scene.isDirty, Application.isPlaying, heroes = heroes.Length,
    mainCameras = cameras.Length, path, sprite, checkedTextures, distorted, issues,
    portraitCompared = expectedPath.Length > 0, ok = issues.Count == 0 && expectedPath.Length > 0 };
