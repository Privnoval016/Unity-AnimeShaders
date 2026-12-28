#ifndef ANIME_WIND_BENDERS_INCLUDED
#define ANIME_WIND_BENDERS_INCLUDED

// What parts grass, published by WorldWind from WindBenders. Never set, every value is zero: nothing parts.
//
//   _AnimeBenders          xyz: a sphere's world centre   w: its radius (m)
//   _AnimeBenderStrengths  x: how hard it pushes (1 lays a blade over)
//   _AnimeBenderUse        x: body slots in use, from slot 0   y: push slots in use, from slot ANIME_BENDER_BODIES
//
// Reads no texture. Costs one loop turn a slot in use, and nothing but the counts with none.

#define ANIME_BENDER_BODIES 12
#define ANIME_BENDER_PUSHES 8
#define ANIME_BENDER_SLOTS 20

CBUFFER_START(AnimeWindBenders)
    float4 _AnimeBenders[ANIME_BENDER_SLOTS];
    float4 _AnimeBenderStrengths[ANIME_BENDER_SLOTS];
    float4 _AnimeBenderUse;
CBUFFER_END

// The share of the radius round the centre inside which the sideways push eases to nothing, so it has no jump there.
#define ANIME_BENDER_CORE 0.25
// The gap in height (m) between a blade and a sphere over which the push fades out.
#define ANIME_BENDER_CLEARANCE 0.3
// How far down a full push takes a tip, as a share of the blade's height.
#define ANIME_BENDER_DOWN 0.2

// Where the benders push the tip of a blade <height> metres tall rooted at <rootWS>: metres across x and z, and down
// (y, negative), never farther down than a single full push.
float3 AnimeBendersPush(float3 rootWS, float height)
{
    float3 push = float3(0.0, 0.0, 0.0);
    int bodies = min((int)_AnimeBenderUse.x, ANIME_BENDER_BODIES);
    int used = bodies + min((int)_AnimeBenderUse.y, ANIME_BENDER_PUSHES);
    UNITY_LOOP
    for (int i = 0; i < used; i++)
    {
        int slot = i < bodies ? i : ANIME_BENDER_BODIES + i - bodies;
        float4 sphere = _AnimeBenders[slot];
        float2 away = rootWS.xz - sphere.xz;
        float across = dot(away, away);
        float reach = sphere.w * sphere.w;
        UNITY_BRANCH
        if (across < reach)
        {
            // Above the blade's tip, or wholly under its root.
            float gap = max(sphere.y - sphere.w - (rootWS.y + height), rootWS.y - (sphere.y + sphere.w));
            float closeness = 1.0 - across / reach;
            float weight = saturate(_AnimeBenderStrengths[slot].x * closeness * closeness * (1.0 - smoothstep(0.0, ANIME_BENDER_CLEARANCE, gap)));
            away *= rsqrt(max(across, reach * ANIME_BENDER_CORE * ANIME_BENDER_CORE));
            push += float3(away.x, -ANIME_BENDER_DOWN, away.y) * (weight * height);
        }
    }
    push.y = max(push.y, -ANIME_BENDER_DOWN * height);
    return push;
}

#endif
