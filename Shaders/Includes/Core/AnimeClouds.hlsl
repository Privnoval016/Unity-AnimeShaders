#ifndef ANIME_CLOUDS_INCLUDED
#define ANIME_CLOUDS_INCLUDED

// The cloud field: one layer of clouds on a world plane at the published altitude, drifting with game time. The sky
// draws it where the view ray meets the plane; a lit surface reads it where the ray from it toward the sun meets the
// plane, so a cloud's shadow lies under the cloud. Sampled in uniform flow (its edge is anti-aliased by its own
// derivative).

#include "AnimeWorld.hlsl"
#include "AnimeDirector.hlsl"

// The lowest the sun's height is taken as when projecting shadows, so a sun on the horizon throws them far, not to infinity.
#define ANIME_CLOUD_MIN_SUN_HEIGHT 0.05
// The lowest a view ray's height is taken as when meeting the plane, for rays at the horizon.
#define ANIME_CLOUD_MIN_VIEW_HEIGHT 0.01
// The second read's scale and angle against the first: an awkward ratio and angle, so the two never line up again and
// the field never shows the noise's tile.
#define ANIME_CLOUD_SECOND_SCALE 0.437
#define ANIME_CLOUD_SECOND_SIN 0.6018
#define ANIME_CLOUD_SECOND_COS 0.7986
#define ANIME_CLOUD_SECOND_OFFSET 0.31

// The cloud field's two noise reads at a point of the cloud plane (world x and z): scales and angles that never line up.
void AnimeCloudReads(float2 planeXZ, out float2 first, out float2 second)
{
    first = (planeXZ - _AnimeCloudMotion.xy * _Time.y) * _AnimeCloudShape.x;
    float2 turned = float2(first.x * ANIME_CLOUD_SECOND_COS - first.y * ANIME_CLOUD_SECOND_SIN, first.x * ANIME_CLOUD_SECOND_SIN + first.y * ANIME_CLOUD_SECOND_COS);
    second = turned * ANIME_CLOUD_SECOND_SCALE + ANIME_CLOUD_SECOND_OFFSET;
}

// The two reads blended so the contrast holds.
half AnimeCloudShapeOf(half first, half second)
{
    return saturate((first + second - 1.0h) * 1.41421h + 0.5h);
}

// The cloud where the shape passes the cover's threshold, over an edge <width> wide.
half AnimeCloudEdge(half shape, half coverage, half width)
{
    half threshold = (1.0h - coverage) * (1.0h + 2.0h * width) - width;
    return smoothstep(threshold - width, threshold + width, shape);
}

half AnimeCloudCoverage()
{
    return max(half(_AnimeCloudShape.y), AnimeDirectorSkyCover());
}

// How much cloud there is at a point of the cloud plane (world x and z), 0 to 1. The shape is two reads of the noise at
// scales and angles that never line up, blended so the contrast holds, so the field never repeats.
half AnimeCloudDensity(float2 planeXZ)
{
    half density = 0.0h;
    half coverage = AnimeCloudCoverage();
    UNITY_BRANCH
    if (coverage > 0.0h)
    {
        float2 firstUV, secondUV;
        AnimeCloudReads(planeXZ, firstUV, secondUV);
        half first = SAMPLE_TEXTURE2D_BIAS(_AnimeCloudNoise, sampler_AnimeCloudNoise, firstUV, _AnimeCloudMotion.z).g;
        half second = SAMPLE_TEXTURE2D_BIAS(_AnimeCloudNoise, sampler_AnimeCloudNoise, secondUV, _AnimeCloudMotion.z).g;
        half shape = AnimeCloudShapeOf(first, second);
        half width = max(max(half(fwidth(shape)), half(_AnimeCloudShape.z)), 1e-3h);
        density = AnimeCloudEdge(shape, coverage, width);
    }
    return density;
}

// Where a view ray from <cameraPosition> in <direction> meets the cloud plane (rays at or below the horizon held just above it).
float2 AnimeCloudPlaneAlongView(float3 cameraPosition, float3 direction)
{
    float rise = max(direction.y, ANIME_CLOUD_MIN_VIEW_HEIGHT);
    return cameraPosition.xz + direction.xz * ((_AnimeCloudShape.w - cameraPosition.y) / rise);
}

// Where the ray from <positionWS> toward the sun meets the cloud plane.
float2 AnimeCloudPlaneTowardSun(float3 positionWS, float3 towardSun)
{
    float rise = max(towardSun.y, ANIME_CLOUD_MIN_SUN_HEIGHT);
    return positionWS.xz + towardSun.xz * ((_AnimeCloudShape.w - positionWS.y) / rise);
}

// The shadow a cloud of <density> casts on <positionWS>, 0 to the published shadow strength: none above the plane or with
// the sun down, and none within the clear radius round the camera (so the action round the camera never changes light), coming in past it.
half AnimeCloudShadowOf(half density, float3 positionWS, float3 towardSun)
{
    half above = positionWS.y < _AnimeCloudShape.w && towardSun.y > 0.0 ? 1.0h : 0.0h;
    float fromCamera = distance(positionWS.xz, _WorldSpaceCameraPos.xz);
    half past = _AnimeCloudShadowClear.x > 0.0
        ? half(smoothstep(_AnimeCloudShadowClear.x, _AnimeCloudShadowClear.x + max(_AnimeCloudShadowClear.y, 0.01), fromCamera))
        : 1.0h;
    return density * half(_AnimeCloudMotion.w) * above * past;
}

// How much a cloud shades <positionWS> from the sun.
half AnimeCloudShadow(float3 positionWS, float3 towardSun)
{
    return AnimeCloudShadowOf(AnimeCloudDensity(AnimeCloudPlaneTowardSun(positionWS, towardSun)), positionWS, towardSun);
}

// The same for a vertex shader: the reads at an explicit mip, and the edge at its own softness (no derivative).
half AnimeCloudShadowLod(float3 positionWS, float3 towardSun)
{
    half density = 0.0h;
    half coverage = AnimeCloudCoverage();
    UNITY_BRANCH
    if (coverage > 0.0h)
    {
        float2 firstUV, secondUV;
        AnimeCloudReads(AnimeCloudPlaneTowardSun(positionWS, towardSun), firstUV, secondUV);
        half first = SAMPLE_TEXTURE2D_LOD(_AnimeCloudNoise, sampler_AnimeCloudNoise, firstUV, _AnimeCloudMotion.z).g;
        half second = SAMPLE_TEXTURE2D_LOD(_AnimeCloudNoise, sampler_AnimeCloudNoise, secondUV, _AnimeCloudMotion.z).g;
        density = AnimeCloudEdge(AnimeCloudShapeOf(first, second), coverage, max(half(_AnimeCloudShape.z), 1e-3h));
    }
    return AnimeCloudShadowOf(density, positionWS, towardSun);
}

#endif
