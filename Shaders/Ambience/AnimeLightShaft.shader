Shader "Anime/Light Shaft"
{
    // A soft shaft of sunlight (one strip, placed by a LightShaft) from the object away from the main light, turned to
    // the camera about that line. Faint streaks drift across it. It fades as the sun goes low or dim, when seen along
    // its length, near the lens and into surfaces (which needs the pipeline's depth texture). It adds light, veiling
    // what is behind it by Veil; writes no depth.
    Properties
    {
        [AnimeSection(Light)]
        _ShaftColor("Tint", Color) = (1, 0.92, 0.74, 0.12)
        _ShaftVeil("Veil", Range(0, 1)) = 0.35
        _ShaftSpread("Spread", Range(1, 3)) = 1.25

        [AnimeSection(Streaks)]
        _ShaftStreaks("Streaks", Range(1, 8)) = 3
        _ShaftStreakStrength("Streak Strength", Range(0, 1)) = 0.6
        [NoScaleOffset] _AnimeNoiseTex("Noise", 2D) = "gray" {}

        [AnimeSection(Fades)]
        _ShaftTopFade("Top Fade", Range(0, 0.5)) = 0.08
        _ShaftEndFade("End Fade", Range(0, 1)) = 0.55
        _ShaftEdgeOnFade("Edge On Fade", Range(0, 1)) = 0.5
        _ShaftDepthFade("Depth Fade (m)", Range(0, 2)) = 0.35
        _ShaftNearFade("Near Fade (m)", Range(0, 5)) = 0.8

        [AnimeSection(Sun)]
        _ShaftSunHeight("Sun Height (gone, whole)", Vector) = (0.05, 0.28, 0, 0)
        _ShaftSunBright("Sun Brightness (gone, whole)", Vector) = (0.18, 0.6, 0, 0)

        [HideInInspector] _ShaftShape("Shape", Vector) = (0.8, 3.2, 0, 0)
        [HideInInspector] _ShaftDrift("Drift", Float) = 0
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
            #pragma vertex AnimeShaftVertex
            #pragma fragment AnimeShaftFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma dynamic_branch _ _ANIME_ATMOSPHERE

            #define ANIME_DIRECTOR_WORLD
            #include "../Includes/Ambience/AnimeLightShaft.hlsl"
            ENDHLSL
        }
    }

    Fallback Off
    CustomEditor "AnimeShaders.EditorTools.AnimeShaderGUI"
}
