#ifndef ANIME_FORWARD_PASS_INCLUDED
#define ANIME_FORWARD_PASS_INCLUDED

// The lit forward pass of every lit pack shader: vertex and fragment. An entry shader may define ANIME_CUSTOM_SURFACE
// and, before this include, void AnimeCustomSurface(float3 positionWS, float2 uv, inout AnimeSurface surface) to change
// the surface once its base colour, faced normal and emission are set (the ground paints its colour and tilts its
// normal); with a hook, the alpha clip waits until after it, so the hook's derivatives never follow a discard. Characters ignore lightmaps, reflection probes,
// decals and vertex lights; the ambient comes from the probe's average (or the director's tint). An entry shader's pass
// may define ANIME_FORWARD_ALPHA (an expression over the fragment's input and inputData) for the colour's alpha, for a
// blended pass; otherwise it is 1.
// An entry shader may also define ANIME_EXTRA_UVS: its hook then takes the mesh's second and third UV sets too, void
// AnimeCustomSurface(float3 positionWS, float2 uv, float2 uv1, float2 uv2, inout AnimeSurface surface). One with a clip
// of its own (ANIME_CUSTOM_CLIP, Core/AnimeCustomClip.hlsl) has it called after the hook, as the alpha clip is.
// A shader in the emission vertex mask group (ANIME_GROUP_EMISSION_VERTEX_MASK) reads the vertex colour: with the
// material's mask on, emission is multiplied by the chosen channel, so only marked vertices glow.
// AnimeInitializeInputData follows URP's LitForwardPass.hlsl InitializeInputData (Unity Companion License).

#include "../Core/AnimeLighting.hlsl"
#include "../Core/AnimeFade.hlsl"
#include "../Core/AnimeFog.hlsl"
#include "../Core/AnimeColour.hlsl"

#if !defined(ANIME_FORWARD_ALPHA)
    #define ANIME_FORWARD_ALPHA 1.0h
#endif

#if defined(_NORMALMAP)
    #define ANIME_REQUIRES_TANGENT_INTERPOLATOR
#endif

#if defined(ANIME_EXTRA_UVS) || defined(ANIME_CUSTOM_CLIP)
    #define ANIME_REQUIRES_EXTRA_UV_INTERPOLATOR
#endif

struct AnimeForwardAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 tangentOS : TANGENT;
    float2 texcoord : TEXCOORD0;
#if defined(ANIME_REQUIRES_EXTRA_UV_INTERPOLATOR)
    float2 texcoord1 : TEXCOORD1;
    float2 texcoord2 : TEXCOORD2;
#endif
#if defined(ANIME_GROUP_EMISSION_VERTEX_MASK)
    half4 color : COLOR;
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct AnimeForwardVaryings
{
    float2 uv : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    float3 normalWS : TEXCOORD2;
#if defined(ANIME_REQUIRES_TANGENT_INTERPOLATOR)
    half4 tangentWS : TEXCOORD3;
#endif
#if defined(ANIME_GROUP_EMISSION_VERTEX_MASK)
    half emissionMask : TEXCOORD4;
#endif
    half fogFactor : TEXCOORD5;
#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    float4 shadowCoord : TEXCOORD6;
#endif
#if defined(ANIME_REQUIRES_EXTRA_UV_INTERPOLATOR)
    float4 extraUV : TEXCOORD7;
#endif
    float4 positionCS : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

AnimeForwardVaryings AnimeForwardVertex(AnimeForwardAttributes input)
{
    AnimeForwardVaryings output = (AnimeForwardVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
    VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

    output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
    if (ANIME_WORLD_UV_ON)
        output.uv = vertexInput.positionWS.xz * _BaseMap_ST.xy + _BaseMap_ST.zw;
    output.positionWS = vertexInput.positionWS;
    output.normalWS = normalInput.normalWS;
#if defined(ANIME_REQUIRES_TANGENT_INTERPOLATOR)
    output.tangentWS = half4(normalInput.tangentWS.xyz, input.tangentOS.w * GetOddNegativeScale());
#endif
#if !defined(_FOG_FRAGMENT)
    output.fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
#endif
#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    output.shadowCoord = GetShadowCoord(vertexInput);
#endif
#if defined(ANIME_GROUP_EMISSION_VERTEX_MASK)
    output.emissionMask = input.color[(uint)_EmissionVertexChannel];
#endif
#if defined(ANIME_REQUIRES_EXTRA_UV_INTERPOLATOR)
    output.extraUV = float4(input.texcoord1, input.texcoord2);
#endif
    output.positionCS = AnimeFadeCull(vertexInput.positionCS);
    return output;
}

half3 AnimeSurfaceNormal(AnimeForwardVaryings input, half faceSign, float2 uv)
{
    half3 normalWS = half3(input.normalWS);
#if defined(_NORMALMAP)
    half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, uv), _BumpScale);
    float3 bitangent = input.tangentWS.w * cross(input.normalWS.xyz, input.tangentWS.xyz);
    half3x3 tangentToWorld = half3x3(input.tangentWS.xyz, bitangent.xyz, input.normalWS.xyz);
    normalWS = TransformTangentToWorld(normalTS, tangentToWorld);
#endif
    return NormalizeNormalPerPixel(normalWS) * faceSign;
}

void AnimeInitializeInputData(AnimeForwardVaryings input, half3 normalWS, out InputData inputData)
{
    inputData = (InputData)0;
    inputData.positionWS = input.positionWS;
    inputData.positionCS = input.positionCS;
    inputData.normalWS = normalWS;
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    inputData.shadowCoord = input.shadowCoord;
#elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
#else
    inputData.shadowCoord = float4(0, 0, 0, 0);
#endif
    inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
}

void AnimeForwardFragment(
    AnimeForwardVaryings input,
    FRONT_FACE_TYPE isFront : FRONT_FACE_SEMANTIC,
    out half4 outColor : SV_Target0
#if defined(_WRITE_RENDERING_LAYERS)
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    AnimeFadeClip(input.positionCS);

    half4 baseSample = AnimeSampleBase(input.uv);
    half alpha = baseSample.a * _BaseColor.a;
#if !defined(ANIME_CUSTOM_SURFACE)
    AnimeAlphaClip(alpha);
#endif

    half faceSign = IS_FRONT_VFACE(isFront, 1.0h, -1.0h);

    AnimeSurface surface;
    surface.albedo = baseSample.rgb * _BaseColor.rgb;
    surface.alpha = alpha;
    surface.normalWS = AnimeSurfaceNormal(input, faceSign, input.uv);
    surface.emission = half3(0, 0, 0);
    surface.formOverride = 0.0h;
    surface.formOverrideWeight = 0.0h;
    surface.litHighlight = half3(0, 0, 0);
#if defined(ANIME_GROUP_EMISSION)
    if (ANIME_EMISSION_ON)
        surface.emission = AnimeSampleEmission(input.uv);
#endif
#if defined(ANIME_GROUP_EMISSION_VERTEX_MASK)
    if (_EmissionVertexMask > 0.5h)
        surface.emission *= input.emissionMask;
#endif
#if defined(ANIME_CUSTOM_SURFACE)
#if defined(ANIME_EXTRA_UVS)
    AnimeCustomSurface(input.positionWS, input.uv, input.extraUV.xy, input.extraUV.zw, surface);
#else
    AnimeCustomSurface(input.positionWS, input.uv, surface);
#endif
    AnimeAlphaClip(surface.alpha);
#endif
#if defined(ANIME_CUSTOM_CLIP)
    AnimeCustomClip(input.extraUV.xy);
#endif
#if defined(ANIME_GROUP_INSIDE)
    [branch] if (faceSign < 0.0h && ANIME_INSIDE_TONE_ON)
        surface.albedo = AnimeApplyInsideTone(surface.albedo, input.uv);
#endif

    InputData inputData;
    AnimeInitializeInputData(input, surface.normalWS, inputData);

    half3 color = AnimeShade(surface, inputData);
#if defined(ANIME_GROUP_COLOUR)
    color = AnimeColour(color);
#endif
    color = AnimeApplyFog(color, input.positionWS, inputData.fogCoord);
    outColor = half4(color, ANIME_FORWARD_ALPHA);

#if defined(_WRITE_RENDERING_LAYERS)
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#endif
