#ifndef ANIME_AMBIENCE_COMMON_INCLUDED
#define ANIME_AMBIENCE_COMMON_INCLUDED

// What the ambience's shaders (motes, smoke, light shaft) share: the world's light on something with no surface, and
// the scene's distance for their soft fade into it.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "../Core/AnimeDirector.hlsl"
#include "../Core/AnimeFog.hlsl"

// The ambience's globals (AmbienceDirector), zero when never set, which changes nothing. _AnimeAmbience: x one minus
// the lit motes' share, y one minus the glowing motes', z one minus the smoke's strength, w one minus the light
// shafts'. _AnimeAmbienceGlow: the glowing motes' colour, its alpha how much of it replaces the material's.
float4 _AnimeAmbience;
half4 _AnimeAmbienceGlow;

// The main light and the ambient as a speck of dust or a wisp takes them: no normal, no shadow.
half3 AnimeAmbienceLight()
{
    Light mainLight = GetMainLight();
    half3 light = mainLight.color * AnimeDirectorLightColorMultiplier();
    // The pack's probe ambient (AnimeProbeAmbient's, which lives with the lit shaders' material block).
    half3 probe = max(half3(0, 0, 0), half3(unity_SHAr.w, unity_SHAg.w, unity_SHAb.w));
    return light + AnimeDirectorAmbient(probe);
}

// <colour> at <positionWS> (<fogDepth>: its clip w) through the pack's fog.
half3 AnimeAmbienceFog(half3 colour, float3 positionWS, float fogDepth)
{
    float fogFactor = 0.0;
#if !defined(_FOG_FRAGMENT)
    fogFactor = ComputeFogFactor(fogDepth);
#endif
    return AnimeApplyFog(colour, positionWS, InitializeInputDataFog(float4(positionWS, 1.0), fogFactor));
}

// The direction from <positionWS> toward the camera, unit; the view's own for an orthographic one.
float3 AnimeAmbienceToCamera(float3 positionWS)
{
    float3 toCamera = unity_OrthoParams.w > 0.5 ? UNITY_MATRIX_V[2].xyz : _WorldSpaceCameraPos - positionWS;
    return toCamera * rsqrt(max(dot(toCamera, toCamera), 1e-8));
}

// The scene's distance along the view at this pixel, in metres.
float AnimeAmbienceSceneDepth(float4 positionCS)
{
    float raw = SampleSceneDepth(GetNormalizedScreenSpaceUV(positionCS));
    if (unity_OrthoParams.w > 0.5)
    {
#if UNITY_REVERSED_Z
        raw = 1.0 - raw;
#endif
        return lerp(_ProjectionParams.y, _ProjectionParams.z, raw);
    }
    return LinearEyeDepth(raw, _ZBufferParams);
}

#endif
