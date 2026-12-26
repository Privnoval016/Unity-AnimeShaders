#ifndef ANIME_SMOKE_INCLUDED
#define ANIME_SMOKE_INCLUDED

// The smoke ribbon's vertex and fragment. The mesh (RibbonMeshBuilder): position, (side -1 or 1, height 0..1, 0); uv0,
// the card's four draws (curl phase x, curl phase y, place in the noise z, width and spread w).
//
// The only clock is _SmokeRise, 0..1 wrapped, one turn as the smoke climbs one noise tile (SmokeSource, unscaled time).
// Every use multiplies it by a whole number, and the noise repeats every 1, so the wrap never shows.
//
// Cost: per vertex, one noise read (the gust), four sines and two fogs; per pixel, two noise reads and one depth load (none with
// Depth Fade 0), over two narrow strips.

#include "../Wind/AnimeWind.hlsl"
#include "AnimeAmbienceCommon.hlsl"

TEXTURE2D(_AnimeNoiseTex);
SAMPLER(sampler_AnimeNoiseTex);

CBUFFER_START(UnityPerMaterial)
    half4 _SmokeColor;
    half4 _SmokeShade;
    float4 _SmokeShape;
    float _SmokeToneCut;
    float _SmokeSoftness;
    float _SmokeBreakUp;
    float _SmokeThinFrom;
    float _SmokeNoiseSize;
    float _SmokeLean;
    float _SmokeCurl;
    float _SmokeSpread;
    float _SmokeDepthFade;
    float _SmokeNearFade;
    float _SmokeRise;
CBUFFER_END

// Curls along the ribbon's height, on each axis.
#define ANIME_SMOKE_CURLS float2(1.3, 1.7)
// How far along the ribbon its direction is measured.
#define ANIME_SMOKE_STEP 0.02

struct AnimeSmokeAttributes
{
    float4 positionOS : POSITION;
    float4 draws : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct AnimeSmokeVaryings
{
    float4 ribbon : TEXCOORD0; // x: across -1..1, y: height 0..1, z: view depth, w: the light's side
    float2 card : TEXCOORD1;   // x: place in the noise, y: fade
    half3 lit : TEXCOORD2;
    half3 shade : TEXCOORD3;
    float4 positionCS : SV_POSITION;
    UNITY_VERTEX_OUTPUT_STEREO
};

// The ribbon's middle at height <t>, 0..1.
float3 AnimeSmokeMiddle(float3 foot, float t, float2 lean, float4 draws)
{
    float3 middle = foot + float3(0.0, t * _SmokeShape.x, 0.0);
    float2 turns = _SmokeRise * float2(1.0, 2.0) - t * ANIME_SMOKE_CURLS + draws.xy;
    float2 curl = sin(TWO_PI * turns) * _SmokeCurl * t;
    float2 spread = (draws.wz - 0.5) * _SmokeSpread * t;
    middle.xz += lean * (t * t) + curl + spread;
    return middle;
}

AnimeSmokeVaryings AnimeSmokeVertex(AnimeSmokeAttributes input)
{
    AnimeSmokeVaryings output = (AnimeSmokeVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    float3 foot = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
    half gust = AnimeWindGust(TEXTURE2D_ARGS(_AnimeNoiseTex, sampler_AnimeNoiseTex), foot);
    float2 lean = _AnimeWind.xy * AnimeWindSpeed(gust) * _SmokeLean;
    lean *= min(1.0, _SmokeShape.w / max(length(lean), 1e-4));

    float t = input.positionOS.y;
    float3 middle = AnimeSmokeMiddle(foot, t, lean, input.draws);
    float3 along = normalize(AnimeSmokeMiddle(foot, t + ANIME_SMOKE_STEP, lean, input.draws) - middle);
    float3 toCamera = AnimeAmbienceToCamera(middle);
    float3 side = cross(along, toCamera);
    float open = length(side);
    side /= max(open, 1e-4);

    float width = lerp(_SmokeShape.y, _SmokeShape.z, t) * lerp(0.75, 1.25, input.draws.w);
    float3 positionWS = middle + side * (input.positionOS.x * width * 0.5);
    output.positionCS = TransformWorldToHClip(positionWS);

    float lens = _SmokeNearFade > 0.0 ? saturate(distance(middle, _WorldSpaceCameraPos) / _SmokeNearFade - 1.0) : 1.0;
    output.ribbon = float4(input.positionOS.x, t, -TransformWorldToView(positionWS).z, dot(side, GetMainLight().direction));
    output.card = float2(input.draws.z, lens * smoothstep(0.1, 0.45, open));

    half3 light = AnimeAmbienceLight();
    output.lit = AnimeAmbienceFog(_SmokeColor.rgb * light, middle, output.positionCS.w);
    output.shade = AnimeAmbienceFog(_SmokeShade.rgb * light, middle, output.positionCS.w);
    return output;
}

half4 AnimeSmokeFragment(AnimeSmokeVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float x = input.ribbon.x;
    float t = input.ribbon.y;
    float climbed = t * _SmokeShape.x / max(_SmokeNoiseSize, 0.1);

    half ends = smoothstep(0.0, 0.08, t) * (1.0 - smoothstep(_SmokeThinFrom, 1.0, t));
    half fade = _SmokeColor.a * input.card.y * ends * saturate(1.0 - _AnimeAmbience.z);
    half alpha = 0.0h;
    half3 colour = input.lit;

    // One smooth line winding along the ribbon parts the two tones: flat shapes, never a mottle. Its derivative is taken
    // out here with the noise's: inside a branch on a pixel's own value a derivative is undefined.
    half winding = sin(TWO_PI * (climbed * 2.0 - _SmokeRise * 2.0 + input.card.x)) * 0.35h;
    half side = x * input.ribbon.w + winding - _SmokeToneCut;
    half edge = max(fwidth(side), 0.02h);
    float2 noiseAt = float2(x, climbed);
    float2 across = ddx(noiseAt);
    float2 down = ddy(noiseAt);

    UNITY_BRANCH
    if (fade > 0.0h)
    {
        const float2 broadly = float2(0.12, 1.0);
        const float2 finely = float2(0.27, 2.0);
        half broad = SAMPLE_TEXTURE2D_GRAD(_AnimeNoiseTex, sampler_AnimeNoiseTex,
            noiseAt * broadly + float2(input.card.x, -_SmokeRise), across * broadly, down * broadly).g;
        half fine = SAMPLE_TEXTURE2D_GRAD(_AnimeNoiseTex, sampler_AnimeNoiseTex,
            noiseAt * finely + float2(-input.card.x, -_SmokeRise * 3.0), across * finely, down * finely).g;
        half noise = saturate((broad * 0.65h + fine * 0.35h - 0.5h) * 2.2h + 0.5h);

        half breaking = lerp(_SmokeBreakUp, 1.2h, smoothstep(_SmokeThinFrom * 0.5h, 1.0h, t));
        half density = 1.0h - x * x - (1.0h - noise) * breaking;
        alpha = fade * smoothstep(0.0h, max(_SmokeSoftness, 0.01h), density);
        colour = lerp(input.shade, input.lit, smoothstep(-edge, edge, side));

        UNITY_BRANCH
        if (alpha > 0.0h && _SmokeDepthFade > 0.0)
            alpha *= saturate((AnimeAmbienceSceneDepth(input.positionCS) - input.ribbon.z) / _SmokeDepthFade);
    }
    return half4(colour * alpha, alpha);
}

#endif
