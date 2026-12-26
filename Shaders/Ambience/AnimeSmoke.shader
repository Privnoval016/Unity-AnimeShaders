Shader "Anime/Smoke"
{
    // A thin ribbon of smoke in two flat tones (RibbonMeshBuilder's strips, placed by a SmokeSource): it rises, curls,
    // leans in the world's wind, breaks into wisps and thins away toward the top, and fades into surfaces (which needs
    // the pipeline's depth texture). Premultiplied, writes no depth, in the world's light and the pack's fog.
    Properties
    {
        [AnimeSection(Smoke)]
        _SmokeColor("Lit Colour", Color) = (0.78, 0.76, 0.72, 0.4)
        _SmokeShade("Shade Colour", Color) = (0.52, 0.52, 0.58, 1)
        _SmokeToneCut("Tone Cut", Range(-0.5, 0.5)) = 0
        _SmokeSoftness("Edge Softness", Range(0.01, 1)) = 0.35
        [NoScaleOffset] _AnimeNoiseTex("Noise", 2D) = "gray" {}

        [AnimeSection(Wisps)]
        _SmokeBreakUp("Break Up", Range(0, 1.2)) = 0.7
        _SmokeThinFrom("Thins From", Range(0, 0.95)) = 0.45
        _SmokeNoiseSize("Noise Size (m)", Range(0.3, 6)) = 2.0

        [AnimeSection(Movement)]
        _SmokeLean("Lean (m per m/s)", Range(0, 1)) = 0.22
        _SmokeCurl("Curl (m)", Range(0, 0.5)) = 0.07
        _SmokeSpread("Spread (m)", Range(0, 0.5)) = 0.08

        [AnimeSection(Fades)]
        _SmokeDepthFade("Depth Fade (m)", Range(0, 1)) = 0.08
        _SmokeNearFade("Near Fade (m)", Range(0, 5)) = 0.6

        [HideInInspector] _SmokeShape("Shape", Vector) = (1.4, 0.06, 0.3, 1.1)
        [HideInInspector] _SmokeRise("Rise", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex AnimeSmokeVertex
            #pragma fragment AnimeSmokeFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma dynamic_branch _ _ANIME_ATMOSPHERE

            #define ANIME_DIRECTOR_WORLD
            #include "../Includes/Ambience/AnimeSmoke.hlsl"
            ENDHLSL
        }
    }

    Fallback Off
    CustomEditor "AnimeShaders.EditorTools.AnimeShaderGUI"
}
