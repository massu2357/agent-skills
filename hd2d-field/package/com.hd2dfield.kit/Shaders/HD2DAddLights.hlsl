// HD2DAddLights.hlsl: point lights of lamps and windows (Forward+) for Ground and Box. No shadows.
// Include it after Lighting.hlsl with: #pragma multi_compile _ _ADDITIONAL_LIGHTS  and  _ _CLUSTER_LIGHT_LOOP
//   lit += col * HD2DAddLights(position, normal, SV_POSITION)
// Soft wrap: (N.L + 0.35) / 1.35.
#ifndef HD2DKIT_ADD_LIGHTS_INCLUDED
#define HD2DKIT_ADD_LIGHTS_INCLUDED
half3 HD2DAddLights(float3 positionWS, half3 normalWS, float4 positionCS)
{
    half3 light = 0;
#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS; inputData.normalWS = normalWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    half4 shadowMask = half4(1, 1, 1, 1);
    uint lightCount = GetAdditionalLightsCount();
#if USE_CLUSTER_LIGHT_LOOP
    [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)   // has to be called lightIndex: a macro of URP 17.7 uses the name
    {
        CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
        Light al = GetAdditionalLight(lightIndex, positionWS, shadowMask);
        light += al.color * (al.distanceAttenuation * saturate((dot(normalWS, al.direction) + 0.35) / 1.35));
    }
#endif
    LIGHT_LOOP_BEGIN(lightCount)
        Light al = GetAdditionalLight(lightIndex, positionWS, shadowMask);
        light += al.color * (al.distanceAttenuation * saturate((dot(normalWS, al.direction) + 0.35) / 1.35));
    LIGHT_LOOP_END
#endif
    return light;
}
#endif
