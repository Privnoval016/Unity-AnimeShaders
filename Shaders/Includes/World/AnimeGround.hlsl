#ifndef ANIME_GROUND_INCLUDED
#define ANIME_GROUND_INCLUDED

// The ground's surface (ANIME_CUSTOM_SURFACE): two layers, the field and, inside an optional disc (a plaza, an arena,
// a ring; radius 0 for none), the circle. Each is painted from a packed detail map (AnimeDetailPacker: R shade with a
// mean of 0.5, G mask, B and A the normal's X and Y) in world XZ: its shade picks a colour between the layer's dark and
// light (or its second pair where the mask is off) and its normal tilts the surface. The pack's noise adds large soft
// patches, the field's tinted patches, bare earth and the circle's wobbly edge.
//
// A layer with a stone map (AnimeDetailPacker's, from a detail set with Stones) varies each stone on the floor: its
// shade (Stone Shade) and, for a share of stones, the second colour pair (Stone Mix). The map gives each texel its
// stone's value and the tile holding the stone's centre; hashed with that tile, every stone on the floor differs, and
// both pieces of a stone crossing a tile's edge agree.
//
// The layers, their reads, painting and weights are in AnimeFieldColour.hlsl, shared with grass.
//
// Reads: the noise once (twice with a patch tint), then each layer's map only where that layer shows (once, or twice
// with Break Up Tiling, and its stone map once, point-sampled, while it varies stones).
// Those reads sit in branches, so every gradient they use is taken before the branches and everything that needs a
// derivative (the steps, the lighting) runs after them.

#include "AnimeFieldColour.hlsl"

// The tangent turns from world X to world Z as the surface normal leans this far toward X, so no slope sees a seam.
#define ANIME_GROUND_FRAME_TURN_FROM 0.7
#define ANIME_GROUND_FRAME_TURN_TO 0.95

// The surface normal tilted by a detail normal's X and Y. The frame: world X made perpendicular to the normal (turning
// smoothly to world Z as the normal leans toward X) and the bitangent cross(tangent, normal), which is +Z on a flat
// floor, where V runs.
half3 AnimeGroundTilt(half3 normalWS, half2 normalXY, half strength)
{
    float3 normal = normalWS;
    float turn = smoothstep(ANIME_GROUND_FRAME_TURN_FROM, ANIME_GROUND_FRAME_TURN_TO, abs(normal.x));
    float3 axis = normalize(lerp(float3(1.0, 0.0, 0.0), float3(0.0, 0.0, 1.0), turn));
    float3 tangent = normalize(axis - normal * dot(axis, normal));
    float3 bitangent = cross(tangent, normal);
    float z = sqrt(saturate(1.0 - dot(float2(normalXY), float2(normalXY))));
    float2 tilt = float2(normalXY) * strength;
    return half3(normalize(tangent * tilt.x + bitangent * tilt.y + normal * z));
}

void AnimeCustomSurface(float3 positionWS, float2 uv, inout AnimeSurface surface)
{
    float2 p = positionWS.xz;
    half4 patch = AnimeGroundNoise(p * _PatchScale);
    half tintNoise = 0.0h;
    UNITY_BRANCH
    if (_PatchTint.a > 0.0h)
        tintNoise = AnimeGroundNoise(p * _PatchTintScale).g;
    half near = 1.0h - half(saturate((distance(positionWS, _WorldSpaceCameraPos) - _DetailFadeStart) / max(_DetailFadeRange, 0.01)));

    half inside = AnimeGroundCircleWeight(p, patch.g);

    float2x2 rotation = AnimeGroundBreakUpRotation();
    float2 positionDx = ddx(p);
    float2 positionDy = ddy(p);
    AnimeGroundCoordinates fieldUV = AnimeGroundCoordinatesOf(p, positionDx, positionDy, _FieldTile, rotation);
    AnimeGroundCoordinates circleUV = AnimeGroundCoordinatesOf(p, positionDx, positionDy, _CircleTile, rotation);

    bool fieldStones = _FieldStoneShade > 0.0h || _FieldStoneMix > 0.0h;
    bool circleStones = _CircleStoneShade > 0.0h || _CircleStoneMix > 0.0h;
    AnimeGroundSample field = AnimeGroundNeutral();
    AnimeGroundSample circle = AnimeGroundNeutral();
    UNITY_BRANCH
    if (inside < 1.0h)
        field = AnimeGroundRead(TEXTURE2D_ARGS(_FieldDetail, sampler_FieldDetail), TEXTURE2D_ARGS(_FieldStones, sampler_PointRepeat), fieldUV, _FieldBreakUp, patch.r, rotation, fieldStones);
    UNITY_BRANCH
    if (inside > 0.0h)
        circle = AnimeGroundRead(TEXTURE2D_ARGS(_CircleDetail, sampler_CircleDetail), TEXTURE2D_ARGS(_CircleStones, sampler_PointRepeat), circleUV, _CircleBreakUp, patch.r, rotation, circleStones);

    half shift = (patch.g - 0.5h) * _PatchStrength;
    half3 fieldColour = AnimeGroundPatchTint(AnimeGroundPaint(field, AnimeFieldLayer(), shift, near), tintNoise);
    half earth = AnimeGroundEarthWeight(patch.g);
    fieldColour = lerp(fieldColour, _EarthColor.rgb, earth);
    half3 circleColour = AnimeGroundPaint(circle, AnimeCircleLayer(), shift, near);
    surface.albedo *= lerp(fieldColour, circleColour, inside);

    half2 normalXY = lerp(field.normalXY, circle.normalXY, inside);
    half strength = lerp(_FieldNormal * (1.0h - earth), _CircleNormal, inside) * near;
    surface.normalWS = AnimeGroundTilt(surface.normalWS, normalXY, strength);
}

#endif
