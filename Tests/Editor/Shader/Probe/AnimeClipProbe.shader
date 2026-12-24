Shader "Hidden/AnimeShaders/Tests/ClipProbe"
{
    // A thin entry shader for the tests only: the core's forward and line passes with a clip of its own
    // (ANIME_CUSTOM_CLIP) above a height of the second UV set, and a surface hook that shows the second and third sets
    // it is handed (ANIME_EXTRA_UVS) as colour.
    Properties
    {
        [Header(Surface)]
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)

        [Header(Tones)]
        _ShadowTint("Shadow Tint", Color) = (0.7, 0.72, 0.82, 1)
        _ShadowThreshold("Shadow Threshold", Range(0, 1)) = 0.45
        _ShadowSoftness("Shadow Softness", Range(0, 1)) = 0.08
        _LightInfluence("Light Colour Influence", Range(0, 1)) = 1
        _AmbientStrength("Ambient Strength", Range(0, 1)) = 0.25

        [Header(Shadows and Lights)]
        _CastShadowStrength("Cast Shadow Strength", Range(0, 1)) = 1
        _CloudShadow("Cloud Shadow (how much the clouds shade it)", Range(0, 1)) = 1
        _ContactShading("Contact Shading (how much ambient occlusion shades it)", Range(0, 1)) = 1
        _ContactThreshold("Contact Threshold (occlusion turns to shade below it)", Range(0, 1)) = 0.6
        _ExtraLightStrength("Additional Light Strength", Range(0, 2)) = 1
        _ExtraLightCap("Additional Light Cap", Range(0, 2)) = 0.6

        [Header(Normal Map and Clipping)]
        [Normal] [NoScaleOffset] _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Scale", Float) = 1
        _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.5

        [Header(Line)]
        _OutlineColor("Line Colour", Color) = (0, 0, 0, 1)
        _OutlineWidth("Line Width", Range(0, 10)) = 1.5
        _OutlineDistanceMin("Line Near Distance", Float) = 1
        _OutlineDistanceMax("Line Far Distance", Float) = 12
        _OutlineZOffset("Line Z Offset", Float) = 0
        _OutlineOpenEdges("Line On Open Edges", Range(0, 1)) = 0
        _OutlineBaseTint("Line Base Tint", Range(0, 1)) = 0
        _OutlineWidthChannel("Line Width Channel", Float) = 3
        _OutlineZChannel("Line Z Channel", Float) = 2
        _OutlineVertexZ("Line Z Offset From Vertex Colour", Float) = 0

        [Header(Probe)]
        _ProbeTop("Probe Top (second UV set's V)", Float) = 1
        _ProbeShow("Probe Shows The UV Sets", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #define ANIME_NO_FADE
        #define ANIME_GROUP_LINE
        #define ANIME_CUSTOM_SURFACE
        #define ANIME_EXTRA_UVS
        #define ANIME_CUSTOM_CLIP
        #define ANIME_ENTRY_PROPERTIES float _ProbeTop; half _ProbeShow;
        #include "../../../../Shaders/Includes/Core/AnimeSurface.hlsl"

        void AnimeCustomClip(float2 uv1)
        {
            clip(_ProbeTop - uv1.y);
        }

        void AnimeCustomSurface(float3 positionWS, float2 uv, float2 uv1, float2 uv2, inout AnimeSurface surface)
        {
            surface.albedo = lerp(surface.albedo, half3(uv1.x, uv2.x, uv2.y), _ProbeShow);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex AnimeForwardVertex
            #pragma fragment AnimeForwardFragment
            #include "../../../../Shaders/Includes/Passes/AnimeForwardPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front

            HLSLPROGRAM
            #pragma vertex AnimeOutlineVertex
            #pragma fragment AnimeOutlineFragment
            #include "../../../../Shaders/Includes/Passes/AnimeOutline.hlsl"
            ENDHLSL
        }
    }

    Fallback Off
}
