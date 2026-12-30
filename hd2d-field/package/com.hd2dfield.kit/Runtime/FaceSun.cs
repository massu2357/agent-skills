// FaceSun.cs: turns a board that only casts a shadow to the sun, about the vertical axis. Set its renderer to Shadows Only.
// The sun is RenderSettings.sun, or the brightest directional light. The shadow pass of HD2DKit/PixelSpriteLit turns the board as well;
// this rotation is for culling. BillboardDriver keeps it up to date.
using UnityEngine;

namespace HD2DKit
{

[ExecuteAlways]
[DisallowMultipleComponent]
public class FaceSun : MonoBehaviour
{
    void OnEnable() { Face(); BillboardDriver.Ensure(); if (!BillboardDriver.sunBoards.Contains(this)) BillboardDriver.sunBoards.Add(this); }
    void OnDisable() { BillboardDriver.sunBoards.Remove(this); }

    /// <summary>Turn to the sun now.</summary>
    public void Face()
    {
        if (BillboardDriver.SunYaw(out var q)) transform.rotation = q;
    }
}
}
