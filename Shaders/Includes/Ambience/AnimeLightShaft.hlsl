#ifndef ANIME_LIGHT_SHAFT_INCLUDED
#define ANIME_LIGHT_SHAFT_INCLUDED

// The light shaft's vertex and fragment. The mesh is one strip (RibbonMeshBuilder): position, (side -1 or 1, share of the
// length 0..1, 0). The strip runs from the object away from the main light and turns about that line to face the camera.
//
// The only clock is _ShaftDrift, 0..1 wrapped (LightShaft, unscaled time), used once over a noise that repeats every 1.
//
// Cost: per pixel, one noise read and one depth load (none with Depth Fade 0) over one card; none of it, and no pixel,
// while the sun is down.

#include "AnimeAmbienceCommon.hlsl"

TEXTURE2D(_AnimeNoiseTex);
SAMPLER(sampler_AnimeNoiseTex);

CBUFFER_START(UnityPerMaterial)
    half4 _ShaftColor;
    float4 _ShaftShape;
    float4 _ShaftSunHeight;
    float4 _ShaftSunBright;
    float _ShaftVeil;
    float _ShaftSpread;
    float _ShaftStreaks;
    float _ShaftStreakStrength;
    float _ShaftTopFade;
    float _ShaftEndFade;
    float _ShaftEdgeOnFade;
    float _ShaftDepthFade;
    float _ShaftNearFade;
    float _ShaftDrift;
CBUFFER_END

struct AnimeShaftAttributes
{
    float4 positionOS : POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct AnimeShaftVaryings
{
    float3 card : TEXCOORD0; // x: across -1..1, y: along 0..1, z: view depth
    half4 colour : TEXCOORD1;
    float4 positionCS : SV_POSITION;
    UNITY_VERTEX_OUTPUT_STEREO
};

// How much sun there is for a shaft, 0..1: it must stand high enough and shine bright enough.
half AnimeShaftSun(float3 towardSun, half3 light)
{
    half high = smoothstep(_ShaftSunHeight.x, max(_ShaftSunHeight.y, _ShaftSunHeight.x + 1e-3), towardSun.y);
    half brightness = dot(light, half3(0.2126h, 0.7152h, 0.0722h));
    return high * smoothstep(_ShaftSunBright.x, max(_ShaftSunBright.y, _ShaftSunBright.x + 1e-3), brightness);
}

AnimeShaftVaryings AnimeShaftVertex(AnimeShaftAttributes input)
{
    AnimeShaftVaryings output = (AnimeShaftVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    Light mainLight = GetMainLight();
    half3 light = mainLight.color * AnimeDirectorLightColorMultiplier();
    half sun = AnimeShaftSun(mainLight.direction, light);
    UNITY_BRANCH
    if (sun > 0.0h)
    {
        float3 opening = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
        float3 along = -mainLight.direction;
        float t = input.positionOS.y;
        float3 middle = opening + along * (t * _ShaftShape.y);
        float3 toCamera = AnimeAmbienceToCamera(middle);
        float3 side = cross(along, toCamera);
        float open = length(side);
        side /= max(open, 1e-4);

        float width = _ShaftShape.x * lerp(1.0, _ShaftSpread, t);
        float3 positionWS = middle + side * (input.positionOS.x * width * 0.5);
        output.positionCS = TransformWorldToHClip(positionWS);
        output.card = float3(input.positionOS.x, t, -TransformWorldToView(positionWS).z);

        float lens = _ShaftNearFade > 0.0 ? saturate(distance(middle, _WorldSpaceCameraPos) / _ShaftNearFade - 1.0) : 1.0;
        half edgeOn = smoothstep(0.0, max(_ShaftEdgeOnFade, 1e-3), open);
        output.colour.rgb = AnimeAmbienceFog(_ShaftColor.rgb * light, middle, output.positionCS.w);
        output.colour.a = _ShaftColor.a * sun * edgeOn * lens * saturate(1.0 - _AnimeAmbience.w);
    }
    return output;
}

half4 AnimeShaftFragment(AnimeShaftVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float x = input.card.x;
    float t = input.card.y;

    half across = saturate(1.0h - x * x);
    half ends = smoothstep(0.0, max(_ShaftTopFade, 1e-3), t) * smoothstep(0.0, max(_ShaftEndFade, 1e-3), 1.0 - t);
    half alpha = input.colour.a * across * across * ends;

    // Taken outside the branch: inside one on a pixel's own value a derivative is undefined.
    float2 noiseAt = float2(x * _ShaftStreaks * 0.0625, t * 0.05);
    float2 rightward = ddx(noiseAt);
    float2 downward = ddy(noiseAt);

    UNITY_BRANCH
    if (alpha > 0.0h)
    {
        half noise = SAMPLE_TEXTURE2D_GRAD(_AnimeNoiseTex, sampler_AnimeNoiseTex,
            noiseAt + float2(_ShaftDrift, 0.0), rightward, downward).g;
        alpha *= lerp(1.0h, smoothstep(0.35h, 0.65h, noise), _ShaftStreakStrength);

        UNITY_BRANCH
        if (_ShaftDepthFade > 0.0)
            alpha *= saturate((AnimeAmbienceSceneDepth(input.positionCS) - input.card.z) / _ShaftDepthFade);
    }
    return half4(input.colour.rgb * alpha, alpha * _ShaftVeil);
}

#endif
