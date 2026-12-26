#ifndef ANIME_GRASS_INCLUDED
#define ANIME_GRASS_INCLUDED

// The grass's shared vertex maths: thinning, growth and bending, used by every pass so their depth and colour match.
//
// The mesh (GrassMeshBuilder), with no normal (the ground's up is the object's up): position, the blade's vertex; uv0,
// x the height share (0 root, 1 tip), y the side, z the tuft's random, w the blade's random; uv1, xyz the tuft's root
// in object space, w the blade's height in metres; uv2, the tuft's texel in the field's baked ground map.
//
// A blade that is thinned away, or stands where nothing grows, has every vertex at its tuft's root: no area, no discard.
//
// The ground's answer at a root (its colour and whether something grows there) never changes while a field stands, so a
// GrassField bakes it once, a texel a tuft, with AnimeFieldAtRoot (the BakeGround pass), and each vertex reads that one
// texel. A material nothing baked (_GrassBaked 0) asks AnimeFieldAtRoot at every vertex instead.
//
// Reads per standing vertex: the baked texel (not baked: what AnimeFieldAtRoot reads), and the noise once for the gust
// while the wind blows. A thinned vertex reads nothing. A standing one also turns the benders' loop once a slot in use.
//
// GrassStanding.cs mirrors the thinning below to leave the tufts that can't stand undrawn: change the two together.

#include "../World/AnimeFieldColour.hlsl"
#include "../Wind/AnimeWind.hlsl"
#include "../Wind/AnimeWindBenders.hlsl"
#include "../Core/AnimeDirector.hlsl"

// A texel a tuft: rgb the field's colour at its root, a how much grows there.
TEXTURE2D(_GrassGround);

// How wide, in tuft draws, a tuft shrinks over as thinning reaches it, so none pops.
#define ANIME_GRASS_THIN_BAND 0.08
// How far through the thinning distances the share kept is reached; the rest of the way the survivors fade out.
#define ANIME_GRASS_THINNED_BY 0.5
#define ANIME_GRASS_FADE_FROM 0.6
// A blade's size at the camera.
#define ANIME_GRASS_NEAR_LEAST 0.4
// The most a tip leans, as a share of its blade's height.
#define ANIME_GRASS_MOST_LEAN 0.9
// The least of its height a bent vertex keeps.
#define ANIME_GRASS_LEAST_UPRIGHT 0.3

struct AnimeGrassAttributes
{
    float4 positionOS : POSITION;
    float4 blade : TEXCOORD0;
    float4 root : TEXCOORD1;
    float2 slot : TEXCOORD2;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

// A vertex once grown and bent. past: how far through the thinning distances, 0 to 1. ground: the field's colour at
// the root. stands: false for a collapsed blade, whose ground is then unread.
struct AnimeGrassBlade
{
    float3 positionWS;
    float3 rootWS;
    half3 ground;
    half past;
    bool stands;
};

// Where bodies push blades aside: the tip's offset in metres (x and z sideways, y down, so negative) for a blade
// <height> metres tall in the tuft rooted at <rootWS>.
float3 AnimeGrassPush(float3 rootWS, float height)
{
    return AnimeBendersPush(rootWS, height);
}

float AnimeGrassPast(float away)
{
    return _GrassThinEnd > 0.0 ? saturate((away - _GrassThinStart) / max(_GrassThinEnd - _GrassThinStart, 0.01)) : 0.0;
}

// How much of a tuft stands, 0 to 1: thinned by its draw as the distance or a quality tier lowers the share kept, and
// faded to nothing by the far end.
float AnimeGrassStanding(float draw, float past)
{
    float whole = 1.0 + ANIME_GRASS_THIN_BAND;
    float share = lerp(whole, _GrassShareKept, saturate(past / ANIME_GRASS_THINNED_BY));
    if (ANIME_TIER_DROPS_SCATTER && _GrassLowTierShare < 1.0)
        share = min(share, _GrassLowTierShare);
    float kept = saturate((share - draw) / ANIME_GRASS_THIN_BAND);
    return kept * (1.0 - smoothstep(ANIME_GRASS_FADE_FROM, 1.0, past));
}

// How far the wind leans a tip across x and z, as a share of its blade's height: the wind's speed with its gust,
// swaying to and fro. Still air leans nothing and reads nothing.
float2 AnimeGrassWindLean(float3 rootWS, float draw)
{
    float2 lean = float2(0.0, 0.0);
    UNITY_BRANCH
    if (_AnimeWind.z > 0.0)
    {
        half gust = AnimeWindGust(TEXTURE2D_ARGS(_AnimeNoiseTex, sampler_AnimeNoiseTex), rootWS);
        float sway = AnimeWindSway(rootWS, max(round(_GrassSwayRate), 1.0), draw);
        lean = _AnimeWind.xy * (_GrassBend * AnimeWindSpeed(gust) * (1.0 + _GrassSway * sway));
    }
    return lean;
}

// The ground at a tuft's root: the baked texel, or worked out here where nothing was baked.
AnimeFieldRoot AnimeGrassGround(float2 slot, float3 rootWS)
{
    AnimeFieldRoot field;
    UNITY_BRANCH
    if (_GrassBaked > 0.5h)
    {
        float4 texel = LOAD_TEXTURE2D_LOD(_GrassGround, int2(slot), 0);
        field.colour = texel.rgb;
        field.grows = texel.a;
    }
    else
    {
        field = AnimeFieldAtRoot(rootWS);
    }
    return field;
}

AnimeGrassBlade AnimeGrassShape(AnimeGrassAttributes input)
{
    AnimeGrassBlade blade = (AnimeGrassBlade)0;
    blade.rootWS = TransformObjectToWorld(input.root.xyz);
    blade.positionWS = blade.rootWS;

    float away = distance(blade.rootWS, _WorldSpaceCameraPos);
    float past = AnimeGrassPast(away);
    blade.past = past;
    float size = AnimeGrassStanding(input.blade.z, past);
    UNITY_BRANCH
    if (size > 0.0)
    {
        AnimeFieldRoot field = AnimeGrassGround(input.slot, blade.rootWS);
        size *= field.grows * lerp(ANIME_GRASS_NEAR_LEAST, 1.0, saturate(away / max(_GrassNearDistance, 1e-3)));
        blade.ground = field.colour;
        blade.stands = size > 0.0;
    }
    UNITY_BRANCH
    if (blade.stands)
    {
        float shorten = lerp(1.0, _GrassFarHeight, past);
        float3 fromRoot = TransformObjectToWorld(input.positionOS.xyz) - blade.rootWS;
        fromRoot.xz *= lerp(1.0, _GrassFarWidth, past);
        fromRoot.y *= shorten;
        fromRoot *= size;

        float height = input.root.w * size * shorten;
        float3 push = AnimeGrassPush(blade.rootWS, height);
        float2 tip = AnimeGrassWindLean(blade.rootWS, input.blade.z) * height + push.xz;
        float most = ANIME_GRASS_MOST_LEAN * height;
        tip *= min(1.0, most / max(length(tip), 1e-5));

        float share = input.blade.x * input.blade.x;
        float2 shift = tip * share;
        float upright = fromRoot.y;
        float least = upright * ANIME_GRASS_LEAST_UPRIGHT;
        fromRoot.y = sign(upright) * sqrt(max(upright * upright - dot(shift, shift), least * least)) + push.y * share;
        fromRoot.xz += shift;

        blade.positionWS = blade.rootWS + fromRoot;
    }
    return blade;
}

#endif
