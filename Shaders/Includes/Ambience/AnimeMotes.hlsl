#ifndef ANIME_MOTES_INCLUDED
#define ANIME_MOTES_INCLUDED

// The motes' vertex and fragment. The mesh (MoteMeshBuilder): position, the mote's place in its box, 0..1; uv0, the
// corner (xy), the mote's draw for the share (z) and size (w); uv1, three wander phases (xyz) and the rate's draw (w).
//
// The box repeats: a mote's place is wrapped round the box's middle, so it jumps a whole box only as it crosses a face,
// where it is invisible. The drift wraps at the box's own size (MoteLayer), and the wander takes whole multiples of the
// wrapped sway phase, so neither jumps. No clock is read.
//
// Cost: per vertex, a few dozen operations, three sines and a turn per push, the light and the fog only for a mote that
// shows; per pixel, one depth load (none with Depth Fade 0) over a quad a few pixels wide. A hidden mote has no area.

#include "../Wind/AnimeWind.hlsl"
#include "../Wind/AnimeWindBenders.hlsl"
#include "AnimeAmbienceCommon.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _MoteColor;
    float4 _MoteBox;
    float4 _MoteSize;
    float4 _MoteDrift;
    float _MoteGlow;
    float _MoteSoftness;
    float _MoteShare;
    float _MoteLowTierShare;
    float _MoteLeastSize;
    float _MoteFollowCamera;
    float _MoteBoxFade;
    float _MoteNearFade;
    float _MoteDepthFade;
    float _MoteWander;
    float _MoteWanderRate;
    float _MotePush;
    float _MoteShapeCount;
    float _MoteTumble;
    half4 _MoteTintLow;
    half4 _MoteTintHigh;
CBUFFER_END

TEXTURE2D(_MoteShapes);
SAMPLER(sampler_MoteShapes);

// How wide, in share draws, a mote fades as the share reaches it, so a changing share pops none.
#define ANIME_MOTE_SHARE_BAND 0.05
// The fewest pixels across a mote is drawn, whatever Least Size says.
#define ANIME_MOTE_LEAST_PIXELS 1.5
// A mote fainter than this is not drawn.
#define ANIME_MOTE_UNSEEN (1.0 / 255.0)
// The seconds a push takes to move the motes all the way, so none jumps as it lands.
#define ANIME_MOTE_PUSH_EASE 0.25

// The pixels across at which a mote is still a round dot, and at which it is its whole shape.
#define ANIME_MOTE_DOT_PIXELS 3.0
#define ANIME_MOTE_SHAPE_PIXELS 7.0
// The narrowest a tumbling mote turns, as a share of its width, and its light there.
#define ANIME_MOTE_NARROWEST 0.3
#define ANIME_MOTE_EDGE_LIGHT 0.6

struct AnimeMoteAttributes
{
    float4 positionOS : POSITION;
    float4 mote : TEXCOORD0;
    float4 phases : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct AnimeMoteVaryings
{
    half4 colour : TEXCOORD0;
    // The corner (xy), the distance along the view (z), the shape's cell with how much of the shape shows in its fraction (w).
    float4 uvDepth : TEXCOORD1;
    float4 positionCS : SV_POSITION;
    UNITY_VERTEX_OUTPUT_STEREO
};

// The mote's middle in the world, and how far inside the box's faces it is, 0 at a face.
float3 AnimeMotePlace(float3 place, float4 phases, out float inside)
{
    float3 box = max(_MoteBox.xyz, 0.01);
    float3 ahead = -UNITY_MATRIX_V[2].xyz * _MoteBox.w;
    float3 objectPosition = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
    float3 middle = _MoteFollowCamera > 0.5 ? _WorldSpaceCameraPos + ahead : objectPosition;

    float3 drift = float3(_MoteDrift.x, 0.0, _MoteDrift.y);
    float3 from = (frac((place * box + drift - middle) / box) - 0.5) * box;

    float3 halfBox = box * 0.5;
    float3 toFace = saturate((halfBox - abs(from)) / (halfBox * max(_MoteBoxFade, 0.02)));
    inside = toFace.x * toFace.y * toFace.z;

    float rate = max(round(_MoteWanderRate), 1.0);
    float faster = rate * (1.0 + step(0.5, phases.w));
    float3 turns = _AnimeWindMotion.w * float3(rate, faster, rate) + phases.xyz;
    float3 wander = sin(TWO_PI * turns) * float3(1.0, 0.6, 1.0) * _MoteWander;
    return middle + from + wander;
}

// How far the timed pushes (never the bodies) shift a mote at <middle>: away from each sphere's centre, most near it,
// easing in as the push lands and back as it fades, and never more than _MotePush altogether. One loop turn a push in
// use, none with none.
float3 AnimeMotePuffed(float3 middle)
{
    float3 puff = float3(0.0, 0.0, 0.0);
    int pushes = min((int)_AnimeBenderUse.y, ANIME_BENDER_PUSHES);
    UNITY_LOOP
    for (int i = 0; i < pushes; i++)
    {
        float4 sphere = _AnimeBenders[ANIME_BENDER_BODIES + i];
        float4 strength = _AnimeBenderStrengths[ANIME_BENDER_BODIES + i];
        float3 away = middle - sphere.xyz;
        float distanceSq = dot(away, away);
        float reach = sphere.w * sphere.w;
        UNITY_BRANCH
        if (distanceSq < reach)
        {
            float closeness = 1.0 - distanceSq / reach;
            float weight = saturate(strength.x) * closeness * closeness * smoothstep(0.0, ANIME_MOTE_PUSH_EASE, strength.y);
            puff += away * (rsqrt(max(distanceSq, reach * ANIME_BENDER_CORE * ANIME_BENDER_CORE)) * weight);
        }
    }
    return puff * (_MotePush / max(1.0, length(puff)));
}

// How much of the mote the share draws, 0..1: all of them at 1, none at 0.
float AnimeMoteKept(float draw)
{
    float share = saturate(_MoteShare) * saturate(1.0 - (_MoteGlow < 0.5 ? _AnimeAmbience.x : _AnimeAmbience.y));
    if (ANIME_TIER_DROPS_SCATTER)
        share *= saturate(_MoteLowTierShare);
    return saturate((share * (1.0 + ANIME_MOTE_SHARE_BAND) - draw) / ANIME_MOTE_SHARE_BAND);
}

// A draw 0..1 of the mote's own from its phases, another for each <salt>.
float AnimeMoteDraw(float4 phases, float salt)
{
    return frac(sin(dot(phases, float4(12.9898, 78.233, 37.719, 9.151)) + salt) * 43758.5453);
}

// Turns the mote's quad: <corner> about the view by its own angle, narrowed as it tumbles; <light>, less seen edge on.
float2 AnimeMoteTurned(float2 corner, float4 phases, out half light)
{
    light = 1.0h;
    if (_MoteShapeCount < 0.5)
        return corner;
    float spun = _MoteTumble > 0.0 ? _AnimeWindMotion.w * (AnimeMoteDraw(phases, 1.0) < 0.5 ? -1.0 : 1.0) : 0.0;
    float facing = abs(cos(TWO_PI * (_AnimeWindMotion.w + AnimeMoteDraw(phases, 2.0))));
    float narrowed = lerp(1.0, max(facing, ANIME_MOTE_NARROWEST), _MoteTumble);
    light = lerp(1.0, lerp(ANIME_MOTE_EDGE_LIGHT, 1.0, facing), _MoteTumble);
    corner.y *= narrowed;
    float s, c;
    sincos(TWO_PI * (spun + AnimeMoteDraw(phases, 3.0)), s, c);
    return float2(corner.x * c - corner.y * s, corner.x * s + corner.y * c);
}

// The mote's tint: from one end through none to the other.
half3 AnimeMoteTint(float4 phases)
{
    half draw = AnimeMoteDraw(phases, 4.0) * 2.0 - 1.0;
    return lerp(half3(1.0h, 1.0h, 1.0h), draw < 0.0h ? _MoteTintLow.rgb : _MoteTintHigh.rgb, abs(draw));
}

half3 AnimeMoteColour(float3 positionWS, float fogDepth, half3 tint)
{
    half3 colour = _MoteColor.rgb;
    UNITY_BRANCH
    if (_MoteGlow < 0.5)
        colour *= AnimeAmbienceLight();
    else
        colour = lerp(colour, _AnimeAmbienceGlow.rgb, saturate(_AnimeAmbienceGlow.a));
    colour *= tint;
    return AnimeAmbienceFog(colour, positionWS, fogDepth);
}

AnimeMoteVaryings AnimeMoteVertex(AnimeMoteAttributes input)
{
    AnimeMoteVaryings output = (AnimeMoteVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    float inside;
    float3 middle = AnimeMotePlace(input.positionOS.xyz, input.phases, inside);
    middle += AnimeMotePuffed(middle);
    float away = distance(middle, _WorldSpaceCameraPos);
    float lens = saturate(away / max(_MoteNearFade, 1e-3) - 1.0);
    float4 middleCS = TransformWorldToHClip(middle);

    float screen = _ScaledScreenParams.y;
    float pixel = 2.0 * max(middleCS.w, 0.0) / (abs(UNITY_MATRIX_P._m11) * screen);
    float least = pixel * max(_MoteLeastSize * 0.001 * screen, ANIME_MOTE_LEAST_PIXELS);
    float size = lerp(_MoteSize.x, _MoteSize.y, input.mote.w);
    float drawn = max(size, least);

    // A mote held at the least size fades by how much it was widened, so a far one dims instead of growing.
    float alpha = _MoteColor.a * AnimeMoteKept(input.mote.z) * inside * lens * saturate(size / max(drawn, 1e-5));

    UNITY_BRANCH
    if (alpha > ANIME_MOTE_UNSEEN)
    {
        half light;
        float2 corner = AnimeMoteTurned(input.mote.xy, input.phases, light);
        float3 offset = (UNITY_MATRIX_V[0].xyz * corner.x + UNITY_MATRIX_V[1].xyz * corner.y) * (drawn * 0.5);
        float3 positionWS = middle + offset;
        output.positionCS = TransformWorldToHClip(positionWS);
        output.colour = half4(AnimeMoteColour(middle, middleCS.z, AnimeMoteTint(input.phases) * light), alpha);
        float cell = min(floor(AnimeMoteDraw(input.phases, 5.0) * _MoteShapeCount), max(_MoteShapeCount - 1.0, 0.0));
        float shown = saturate((drawn / max(pixel, 1e-6) - ANIME_MOTE_DOT_PIXELS) / (ANIME_MOTE_SHAPE_PIXELS - ANIME_MOTE_DOT_PIXELS));
        output.uvDepth = float4(input.mote.xy, -TransformWorldToView(positionWS).z, cell + 0.01 + 0.98 * shown);
    }
    return output;
}

half4 AnimeMoteFragment(AnimeMoteVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    half round01 = saturate(1.0 - dot(input.uvDepth.xy, input.uvDepth.xy));
    UNITY_BRANCH
    if (_MoteShapeCount > 0.5)
    {
        float cell = floor(input.uvDepth.w);
        float2 uv = float2((cell + input.uvDepth.x * 0.5 + 0.5) / _MoteShapeCount, input.uvDepth.y * 0.5 + 0.5);
        round01 = lerp(round01, SAMPLE_TEXTURE2D(_MoteShapes, sampler_MoteShapes, uv).r, saturate((frac(input.uvDepth.w) - 0.01) / 0.98));
    }
    half shape = lerp(saturate(2.0h * round01), round01 * round01, _MoteSoftness);
    half alpha = input.colour.a * shape;
    UNITY_BRANCH
    if (alpha > 0.0h && _MoteDepthFade > 0.0)
        alpha *= saturate((AnimeAmbienceSceneDepth(input.positionCS) - input.uvDepth.z) / _MoteDepthFade);
    return half4(input.colour.rgb * alpha, alpha);
}

#endif
