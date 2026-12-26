#ifndef ANIME_DIRECTOR_INCLUDED
#define ANIME_DIRECTOR_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// The light director's global properties, in two channels: the characters' (the default) and the world's (an entry
// shader that defines ANIME_DIRECTOR_WORLD in its HLSLINCLUDE, before any include). A project sets them
// (AnimeLightDirector) to relight a scene or a shot; never set, every value is zero and means "no change":
//
//   _AnimeDirectorLightDirection  characters only. xyz: world direction TOWARD the light (normalised by the sender),
//                                 w: weight 0..1 of the override (0 = the scene's main light)
//   _AnimeDirector[World]LightColor   rgb: light colour multiplier MINUS 1 (0 = x1, -1 = black, 1 = x2)
//   _AnimeDirector[World]ShadowColor  rgb: shadow tone multiplier MINUS 1 (after the material's tint and the sky's shade)
//   _AnimeDirector[World]Ambient      rgb: ambient colour, w: weight 0..1 of replacing the probe's ambient
//   _AnimeDirector[World]Scalars      x: cast shadow strength multiplier MINUS 1; y: rim and z: line width multipliers
//                                     MINUS 1 (characters only), the world's y: the sky's and haze's brightness
//                                     multiplier MINUS 1 (read by every shader the haze reaches), the world's z: the
//                                     cloud cover the sky is raised to (0..1, a floor on the sky's own); w: reserved (keep 0)
//   _AnimeDirectorSkyTint          rgb: the sky's, its clouds' and the haze's colour multiplier MINUS 1 (linear)
//
//   _AnimeTierDrops                the features a quality tier drops, as the sum of their bits (AnimeTierDrop's values:
//                                 1 the fresnel rim, 2 the second band, 4 the angel ring, 8 the extra lights, 16 part of
//                                 the scattered grass; AnimeTiers sets it; never set, nothing is dropped). Read with float maths (exact for powers of
//                                 two, on every API) in each feature's own branch: no variant, and the dropped
//                                 feature's work is skipped. A new drop is a new enum value and a new line below.
//                                 Screen-space features drop by leaving their renderer feature off a tier's renderer.
//
// The world has no direction override: the sun's angle is the sky's, so the haze, the sky and the cloud shadows read the
// real light. Cast shadows always come from the real light.

CBUFFER_START(AnimeDirector)
    float4 _AnimeDirectorLightDirection;
    float4 _AnimeDirectorLightColor;
    float4 _AnimeDirectorShadowColor;
    float4 _AnimeDirectorAmbient;
    float4 _AnimeDirectorScalars;
    float4 _AnimeDirectorWorldLightColor;
    float4 _AnimeDirectorWorldShadowColor;
    float4 _AnimeDirectorWorldAmbient;
    float4 _AnimeDirectorWorldScalars;
    float4 _AnimeDirectorSkyTint;
    float _AnimeTierDrops;
CBUFFER_END

// Whether the drop with the value <bit> (a power of two) is set.
#define ANIME_TIER_DROPS(bit) (fmod(floor(_AnimeTierDrops / (bit)), 2.0) >= 1.0)
#define ANIME_TIER_DROPS_RIM ANIME_TIER_DROPS(1.0)
#define ANIME_TIER_DROPS_BAND2 ANIME_TIER_DROPS(2.0)
#define ANIME_TIER_DROPS_RING ANIME_TIER_DROPS(4.0)
#define ANIME_TIER_DROPS_EXTRA_LIGHTS ANIME_TIER_DROPS(8.0)
#define ANIME_TIER_DROPS_SCATTER ANIME_TIER_DROPS(16.0)

#if defined(ANIME_DIRECTOR_WORLD)
    #define ANIME_DIRECTOR_LIGHT_COLOR _AnimeDirectorWorldLightColor
    #define ANIME_DIRECTOR_SHADOW_COLOR _AnimeDirectorWorldShadowColor
    #define ANIME_DIRECTOR_AMBIENT _AnimeDirectorWorldAmbient
    #define ANIME_DIRECTOR_SCALARS _AnimeDirectorWorldScalars
#else
    #define ANIME_DIRECTOR_LIGHT_COLOR _AnimeDirectorLightColor
    #define ANIME_DIRECTOR_SHADOW_COLOR _AnimeDirectorShadowColor
    #define ANIME_DIRECTOR_AMBIENT _AnimeDirectorAmbient
    #define ANIME_DIRECTOR_SCALARS _AnimeDirectorScalars
#endif

// The direction toward the light this surface is lit from: the characters' override blended in, the world's real light.
float3 AnimeDirectorLightDirection(float3 lightDirectionWS)
{
#if defined(ANIME_DIRECTOR_WORLD)
    return normalize(lightDirectionWS);
#else
    float3 blended = lerp(lightDirectionWS, _AnimeDirectorLightDirection.xyz, _AnimeDirectorLightDirection.w);
    return dot(blended, blended) > 1e-6 ? normalize(blended) : normalize(lightDirectionWS);
#endif
}

half3 AnimeDirectorLightColorMultiplier()
{
    return max(half3(0, 0, 0), 1.0h + half3(ANIME_DIRECTOR_LIGHT_COLOR.rgb));
}

half3 AnimeDirectorShadowColorMultiplier()
{
    return max(half3(0, 0, 0), 1.0h + half3(ANIME_DIRECTOR_SHADOW_COLOR.rgb));
}

half3 AnimeDirectorAmbient(half3 probeAmbient)
{
    return lerp(probeAmbient, half3(ANIME_DIRECTOR_AMBIENT.rgb), half(ANIME_DIRECTOR_AMBIENT.w));
}

half AnimeDirectorShadowStrengthMultiplier()
{
    return max(0.0h, 1.0h + half(ANIME_DIRECTOR_SCALARS.x));
}

// The rim and the line width are the characters' alone: the world's scalars hold other things in those places.
half AnimeDirectorRimStrengthMultiplier()
{
#if defined(ANIME_DIRECTOR_WORLD)
    return 1.0h;
#else
    return max(0.0h, 1.0h + half(_AnimeDirectorScalars.y));
#endif
}

float AnimeDirectorOutlineWidthMultiplier()
{
#if defined(ANIME_DIRECTOR_WORLD)
    return 1.0;
#else
    return max(0.0, 1.0 + _AnimeDirectorScalars.z);
#endif
}

// The sky's and the haze's brightness: always the world channel's, whatever shader the haze or sky is drawn in.
half AnimeDirectorSkyMultiplier()
{
    return max(0.0h, 1.0h + half(_AnimeDirectorWorldScalars.y));
}

// The sky's and the haze's colour: its brightness times its tint, so the haze and the sky agree at the horizon.
half3 AnimeDirectorSkyColour()
{
    return AnimeDirectorSkyMultiplier() * max(0.0h, 1.0h + half3(_AnimeDirectorSkyTint.rgb));
}

// The cloud cover the director raises the sky to (0 leaves the sky's own).
half AnimeDirectorSkyCover()
{
    return saturate(half(_AnimeDirectorWorldScalars.z));
}

#endif
