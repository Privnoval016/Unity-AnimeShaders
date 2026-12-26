#ifndef ANIME_WIND_INCLUDED
#define ANIME_WIND_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// The wind's global properties, published by WorldWind. Never set, every value is zero: still air.
//
//   _AnimeWind        xy: direction across world x and z (unit, or zero)   z: steady strength (m/s)
//                     w: what a gust adds, as a share of the strength
//   _AnimeWindMotion  xy: how far the gust field has travelled across x and z (m), wrapped at its own period
//                     z: 1 / that period (per metre)   w: the sway phase, 0..1, wrapped
//
// No clock is read here: everything that moves does so from these two, so it never runs on game time.

CBUFFER_START(AnimeWind)
    float4 _AnimeWind;
    float4 _AnimeWindMotion;
CBUFFER_END

// How far apart, in sways per metre along the wind, neighbours sway, so the motion rolls across a field.
#define ANIME_WIND_SWAY_PER_METRE 0.12

// The gust at a point, 0 to 1: one read of the pack's noise (its G channel), carried along by the wind. Takes the noise
// from the caller (a material's noise property), and reads mip 0, so a vertex shader may call it.
half AnimeWindGust(TEXTURE2D_PARAM(noise, noiseSampler), float3 positionWS)
{
    float2 uv = (positionWS.xz - _AnimeWindMotion.xy) * _AnimeWindMotion.z;
    return SAMPLE_TEXTURE2D_LOD(noise, noiseSampler, uv, 0).g;
}

// The wind's speed (m/s) where the gust is <gust>.
float AnimeWindSpeed(half gust)
{
    return _AnimeWind.z * (1.0 + _AnimeWind.w * gust);
}

// The to and fro at a point, -1 to 1. <rate> must be a whole number (a multiple of the sway rate), or the motion jumps
// as the phase wraps; <shift> (in sways) sets one thing apart from its neighbours.
float AnimeWindSway(float3 positionWS, float rate, float shift)
{
    float behind = dot(positionWS.xz, _AnimeWind.xy) * ANIME_WIND_SWAY_PER_METRE;
    return sin(TWO_PI * (_AnimeWindMotion.w * rate - behind + shift));
}

#endif
