#ifndef ANIME_FIELD_COLOUR_INCLUDED
#define ANIME_FIELD_COLOUR_INCLUDED

// The ground's painting: how its two layers (the field and the circle) are read and coloured, and where the circle and
// bare earth lie. Used by the ground (AnimeGround.hlsl, per pixel) and by grass standing on it (AnimeFieldAtRoot, per
// vertex), so both show one colour from one set of values.
//
// Reads the ground group's properties (ANIME_GROUP_GROUND) and _AnimeNoiseTex, declared here. AnimeFieldAtRoot reads
// _AnimeNoiseTex, _FieldDetail, _BaseColor, _FieldTile, _FieldDark, _FieldLight, _FieldSecondDark, _FieldSecondLight,
// _FieldBreakUp, _BreakUpScale, _BreakUpAngle, _PatchScale, _PatchStrength, _PatchTint, _PatchTintScale,
// _PatchTintCover, _PatchTintSoftness, _EarthColor, _EarthAmount, _GroundCircle and _EdgeSoftness.

#include "../Core/AnimeSurface.hlsl"

#if !defined(ANIME_GROUP_GROUND)
    #error The field colour needs ANIME_GROUP_GROUND in the shader's HLSLINCLUDE.
#endif

TEXTURE2D(_AnimeNoiseTex);
SAMPLER(sampler_AnimeNoiseTex);

// Where the noise's value channel turns from the first read to the second when Break Up Tiling is on.
#define ANIME_GROUND_BREAK_UP_FROM 0.3h
#define ANIME_GROUND_BREAK_UP_TO 0.7h
// How sharply bare earth starts once the noise passes its amount.
#define ANIME_GROUND_EARTH_EDGE 0.05h
// The second read's offset in tiles, so the two reads never line up at the origin.
#define ANIME_GROUND_BREAK_UP_OFFSET 0.5
// The narrowest a step's soft edge gets, so a flat shade never meets a zero-width edge.
#define ANIME_GROUND_STEP_MIN_WIDTH 1e-3h
// A stone map's home-tile code per axis (StoneMath.Code in the pack's Editor code writes it: 0 none, else 1 + the
// shift's x index times this + its y index, each index the shift plus one).
#define ANIME_GROUND_STONE_CODES_PER_AXIS 3u
// A byte channel's largest value, to read a stone map's values and codes back as whole numbers.
#define ANIME_GROUND_BYTE_MAX 255.0h
// How wide, in shade, the stone variation's fade is round a layer's Stone Joint.
#define ANIME_GROUND_JOINT_FADE 0.2h

// A layer's painting settings, gathered so one function paints either layer.
struct AnimeGroundLayer
{
    half3 dark;
    half3 light;
    half3 secondDark;
    half3 secondLight;
    half steps;
    half stoneShade;
    half stoneMix;
    half stoneJoint;
};

struct AnimeGroundCoordinates
{
    float2 uv;
    float2 dx;
    float2 dy;
    float2 uv2;
    float2 dx2;
    float2 dy2;
};

// stoneShade is the stone's shade offset (-1 to 1), stoneKey its draw for the mix (0 to 1), stoneStrength how much of
// the variation applies (0 off the stones, less where Break Up Tiling blends in reads whose stones don't line up).
struct AnimeGroundSample
{
    half shade;
    half mask;
    half2 normalXY;
    half stoneShade;
    half stoneKey;
    half stoneStrength;
};

half4 AnimeGroundNoise(float2 position)
{
    return SAMPLE_TEXTURE2D(_AnimeNoiseTex, sampler_AnimeNoiseTex, position);
}

// The rotation from a layer's UV to its second read's.
float2x2 AnimeGroundBreakUpRotation()
{
    float s, c;
    sincos(radians(_BreakUpAngle), s, c);
    return float2x2(c, -s, s, c);
}

AnimeGroundLayer AnimeFieldLayer()
{
    AnimeGroundLayer layer;
    layer.dark = _FieldDark.rgb;
    layer.light = _FieldLight.rgb;
    layer.secondDark = _FieldSecondDark.rgb;
    layer.secondLight = _FieldSecondLight.rgb;
    layer.steps = round(_FieldSteps);
    layer.stoneShade = _FieldStoneShade;
    layer.stoneMix = _FieldStoneMix;
    layer.stoneJoint = _FieldStoneJoint;
    return layer;
}

AnimeGroundLayer AnimeCircleLayer()
{
    AnimeGroundLayer layer;
    layer.dark = _CircleDark.rgb;
    layer.light = _CircleLight.rgb;
    layer.secondDark = _CircleSecondDark.rgb;
    layer.secondLight = _CircleSecondLight.rgb;
    layer.steps = round(_CircleSteps);
    layer.stoneShade = _CircleStoneShade;
    layer.stoneMix = _CircleStoneMix;
    layer.stoneJoint = _CircleStoneJoint;
    return layer;
}

// A layer's UVs and their screen gradients, from the position's gradients taken once in uniform flow.
AnimeGroundCoordinates AnimeGroundCoordinatesOf(float2 positionXZ, float2 positionDx, float2 positionDy, float tile, float2x2 rotation)
{
    float scale = 1.0 / max(tile, 1e-3);
    AnimeGroundCoordinates coordinates;
    coordinates.uv = positionXZ * scale;
    coordinates.dx = positionDx * scale;
    coordinates.dy = positionDy * scale;
    coordinates.uv2 = mul(rotation, coordinates.uv) * _BreakUpScale + ANIME_GROUND_BREAK_UP_OFFSET;
    coordinates.dx2 = mul(rotation, coordinates.dx) * _BreakUpScale;
    coordinates.dy2 = mul(rotation, coordinates.dy) * _BreakUpScale;
    return coordinates;
}

AnimeGroundSample AnimeGroundUnpack(half4 packed)
{
    AnimeGroundSample unpacked;
    unpacked.shade = packed.r;
    unpacked.mask = packed.g;
    unpacked.normalXY = packed.ba * 2.0h - 1.0h;
    unpacked.stoneShade = 0.0h;
    unpacked.stoneKey = 1.0h;
    unpacked.stoneStrength = 0.0h;
    return unpacked;
}

// What a layer reads where it doesn't show: the neutral map's values (it is weighted 0 there).
AnimeGroundSample AnimeGroundNeutral()
{
    AnimeGroundSample neutral;
    neutral.shade = 0.5h;
    neutral.mask = 1.0h;
    neutral.normalXY = half2(0.0h, 0.0h);
    neutral.stoneShade = 0.0h;
    neutral.stoneKey = 1.0h;
    neutral.stoneStrength = 0.0h;
    return neutral;
}

// An integer hash (PCG3D): the same bits on every graphics API.
uint3 AnimeGroundHash(uint3 v)
{
    v = v * 1664525u + 1013904223u;
    v.x += v.y * v.z;
    v.y += v.z * v.x;
    v.z += v.x * v.y;
    v ^= v >> 16u;
    v.x += v.y * v.z;
    v.y += v.z * v.x;
    v.z += v.x * v.y;
    return v;
}

// The stone at a layer UV: its shade offset (-1 to 1), its mix draw (0 to 1) and 1, or (0, 1, 0) where the map has
// none. The map is read at the UV's place in its tile, so the tile index and the texel never disagree at the seam.
half3 AnimeGroundStoneAt(TEXTURE2D_PARAM(stones, stonesSampler), float2 uv)
{
    float2 tile = floor(uv);
    half2 texel = SAMPLE_TEXTURE2D_LOD(stones, stonesSampler, uv - tile, 0).rg;
    uint code = uint(round(texel.g * ANIME_GROUND_BYTE_MAX));
    uint value = uint(round(texel.r * ANIME_GROUND_BYTE_MAX));
    uint index = max(code, 1u) - 1u;
    int2 home = int2(tile) + int2(int(index / ANIME_GROUND_STONE_CODES_PER_AXIS) - 1, int(index % ANIME_GROUND_STONE_CODES_PER_AXIS) - 1);
    uint3 hash = AnimeGroundHash(uint3(asuint(home), value));
    float2 draws = float2(hash.xy) * (1.0 / 4294967296.0);
    return code == 0u ? half3(0.0h, 1.0h, 0.0h) : half3(half(draws.x * 2.0 - 1.0), half(draws.y), 1.0h);
}

// How much of the second read Break Up Tiling takes, from the noise's value channel.
half AnimeGroundBreakUpWeight(half breakUpNoise, half breakUp)
{
    return smoothstep(ANIME_GROUND_BREAK_UP_FROM, ANIME_GROUND_BREAK_UP_TO, breakUpNoise) * breakUp;
}

// The second read blended into the first. The blend keeps the shade's spread about its mean of 0.5 and the normal's about
// flat, so a mixed patch is as contrasted and as bumpy as a plain one; the second read's normal is turned back into the
// layer's frame.
AnimeGroundSample AnimeGroundBlend(AnimeGroundSample first, AnimeGroundSample second, half weight, float2x2 rotation)
{
    second.normalXY = half2(mul(float2(second.normalXY), rotation));
    half spread = rsqrt(weight * weight + (1.0h - weight) * (1.0h - weight));
    first.shade = saturate((lerp(first.shade, second.shade, weight) - 0.5h) * spread + 0.5h);
    first.mask = lerp(first.mask, second.mask, weight);
    first.normalXY = lerp(first.normalXY, second.normalXY, weight) * spread;
    first.stoneStrength *= 1.0h - weight;
    return first;
}

// One layer's reads: one, or two blended by the noise where Break Up Tiling reaches, and its stone while it varies them.
AnimeGroundSample AnimeGroundRead(TEXTURE2D_PARAM(detail, detailSampler), TEXTURE2D_PARAM(stones, stonesSampler),
    AnimeGroundCoordinates coordinates, half breakUp, half breakUpNoise, float2x2 rotation, bool readStones)
{
    AnimeGroundSample first = AnimeGroundUnpack(SAMPLE_TEXTURE2D_GRAD(detail, detailSampler, coordinates.uv, coordinates.dx, coordinates.dy));
    if (readStones)
    {
        half3 stone = AnimeGroundStoneAt(TEXTURE2D_ARGS(stones, stonesSampler), coordinates.uv);
        first.stoneShade = stone.x;
        first.stoneKey = stone.y;
        first.stoneStrength = stone.z;
    }
    half weight = AnimeGroundBreakUpWeight(breakUpNoise, breakUp);
    UNITY_BRANCH
    if (weight > 0.0h)
    {
        AnimeGroundSample second = AnimeGroundUnpack(SAMPLE_TEXTURE2D_GRAD(detail, detailSampler, coordinates.uv2, coordinates.dx2, coordinates.dy2));
        first = AnimeGroundBlend(first, second, weight, rotation);
    }
    return first;
}

// The shade in a whole number of tones (fewer than 2: unchanged), each edge softened over about a pixel.
half AnimeGroundSteps(half shade, half steps)
{
    half intervals = max(steps - 1.0h, 1.0h);
    half scaled = shade * intervals;
    half width = clamp(half(fwidth(scaled)), ANIME_GROUND_STEP_MIN_WIDTH, 0.5h);
    half below = floor(scaled);
    half stepped = saturate((below + smoothstep(0.5h - width, 0.5h + width, scaled - below)) / intervals);
    return steps >= 2.0h ? stepped : shade;
}

// Between two colours by a perceptual shade: the colours' square roots are blended, then squared.
half3 AnimeGroundGradient(half3 dark, half3 light, half shade)
{
    half3 blended = lerp(sqrt(dark), sqrt(light), shade);
    return blended * blended;
}

// A layer's colour at a shade: its second pair where the mask is off or the stone is mixed, else its first.
half3 AnimeGroundTones(AnimeGroundLayer layer, half shade, half mask, half mixed)
{
    half3 first = AnimeGroundGradient(layer.dark, layer.light, shade);
    half3 second = AnimeGroundGradient(layer.secondDark, layer.secondLight, shade);
    return lerp(second, first, mask * (1.0h - mixed));
}

// The stone's variation applies near (it fades with the detail) and off the joints, so it never steps where grout is.
half3 AnimeGroundPaint(AnimeGroundSample sample, AnimeGroundLayer layer, half shift, half near)
{
    half joint = smoothstep(layer.stoneJoint - ANIME_GROUND_JOINT_FADE * 0.5h, layer.stoneJoint + ANIME_GROUND_JOINT_FADE * 0.5h, sample.shade);
    half stone = sample.stoneStrength * near * joint;
    half shade = saturate(sample.shade + shift + sample.stoneShade * layer.stoneShade * stone);
    shade = lerp(shade, AnimeGroundSteps(shade, layer.steps), near);
    half mixed = sample.stoneKey < layer.stoneMix ? stone : 0.0h;
    return AnimeGroundTones(layer, shade, sample.mask, mixed);
}

// The field's tinted patches: where the noise's fbm, read at the tint's own scale, passes 1 - cover, the colour takes
// the tint's hue and keeps its own brightness, by the tint's alpha.
half3 AnimeGroundPatchTint(half3 colour, half value)
{
    half from = 1.0h - _PatchTintCover;
    half weight = smoothstep(from, from + max(_PatchTintSoftness, ANIME_GROUND_STEP_MIN_WIDTH), value) * _PatchTint.a;
    half3 tinted = saturate(_PatchTint.rgb * (AnimeLuma(colour) / max(AnimeLuma(_PatchTint.rgb), ANIME_GROUND_STEP_MIN_WIDTH)));
    return lerp(colour, tinted, weight);
}

// The circle's weight at a point: 1 inside, 0 outside, over its soft edge, the edge wobbled by the noise.
half AnimeGroundCircleWeight(float2 p, half noise)
{
    float fromCentre = distance(p, _GroundCircle.xy) + (noise - 0.5) * 2.0 * _GroundCircle.w;
    float softness = max(_EdgeSoftness, 1e-3);
    return _GroundCircle.z > 0.0
        ? half(1.0 - smoothstep(_GroundCircle.z - softness, _GroundCircle.z + softness, fromCentre))
        : 0.0h;
}

// The bare earth's weight on the field, from the patches' noise.
half AnimeGroundEarthWeight(half noise)
{
    return smoothstep(1.0h - _EarthAmount, 1.0h - _EarthAmount + ANIME_GROUND_EARTH_EDGE, noise);
}

// The vertex-safe entry: no derivatives and no screen reads, every texture at an explicit mip, so a vertex shader may
// call it. Needs a shader target that reads textures in the vertex stage (3.0).

struct AnimeFieldRoot
{
    half3 colour;
    half grows;
};

half4 AnimeGroundNoiseLod(float2 position)
{
    return SAMPLE_TEXTURE2D_LOD(_AnimeNoiseTex, sampler_AnimeNoiseTex, position, 0);
}

// The field at a world position as the ground shows it from afar (no steps, no stones): its painted colour under Base
// Color (not the base map) with the patch shift, patch tint and bare earth; and grows, 1 on open field, 0 inside the
// circle and on bare earth, over the ground's own soft edges.
AnimeFieldRoot AnimeFieldAtRoot(float3 positionWS)
{
    float2 p = positionWS.xz;
    half4 patch = AnimeGroundNoiseLod(p * _PatchScale);
    half tintNoise = 0.0h;
    UNITY_BRANCH
    if (_PatchTint.a > 0.0h)
        tintNoise = AnimeGroundNoiseLod(p * _PatchTintScale).g;

    float2x2 rotation = AnimeGroundBreakUpRotation();
    AnimeGroundCoordinates coordinates = AnimeGroundCoordinatesOf(p, float2(0.0, 0.0), float2(0.0, 0.0), _FieldTile, rotation);
    AnimeGroundSample field = AnimeGroundUnpack(SAMPLE_TEXTURE2D_LOD(_FieldDetail, sampler_FieldDetail, coordinates.uv, 0));
    half weight = AnimeGroundBreakUpWeight(patch.r, _FieldBreakUp);
    UNITY_BRANCH
    if (weight > 0.0h)
    {
        AnimeGroundSample second = AnimeGroundUnpack(SAMPLE_TEXTURE2D_LOD(_FieldDetail, sampler_FieldDetail, coordinates.uv2, 0));
        field = AnimeGroundBlend(field, second, weight, rotation);
    }

    half shift = (patch.g - 0.5h) * _PatchStrength;
    half3 colour = AnimeGroundTones(AnimeFieldLayer(), saturate(field.shade + shift), field.mask, 0.0h);
    colour = AnimeGroundPatchTint(colour, tintNoise);
    half earth = AnimeGroundEarthWeight(patch.g);

    AnimeFieldRoot root;
    root.colour = lerp(colour, _EarthColor.rgb, earth) * _BaseColor.rgb;
    root.grows = (1.0h - AnimeGroundCircleWeight(p, patch.g)) * (1.0h - earth);
    return root;
}

#endif
