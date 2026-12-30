// HD2DPeek.hlsl: cuts a window of dots (4 x 4 dither) into faces that hide the hero.
// _HD2DSeeThrough is set by SeeThrough.cs every frame: xyz the chest of the hero, w the radius as the tangent of an angle.
// Call it in the colour pass and in DepthOnly and DepthNormals alike, or SSAO blackens the hole. Leave the shadow whole.
// Nothing lower than 0.3 m under the feet is cut.
#ifndef HD2D_PEEK_INCLUDED
#define HD2D_PEEK_INCLUDED
float4 _HD2DSeeThrough;
void HD2DPeekClip(float3 positionWS, float4 positionCS, float peek)
{
    if (peek <= 0 || _HD2DSeeThrough.w <= 0) return;
    if (positionWS.y < _HD2DSeeThrough.y - 1.1) return;
    float3 v = TransformWorldToView(positionWS);
    float3 h = TransformWorldToView(_HD2DSeeThrough.xyz);
    if (-v.z > -h.z - 1.0) return;   // only what is nearer than the hero
    float r = length(v.xy / -v.z - h.xy / -h.z) / (_HD2DSeeThrough.w * 1.15);
    if (r >= 1) return;
    static const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    uint2 px = (uint2)positionCS.xy % 4;
    clip(lerp(0.2, 1, smoothstep(0.45, 1, r)) - (bayer[px.y * 4 + px.x] + 0.5) / 16);   // keep a fifth of the dots, so that the shape can be read
}
#endif
