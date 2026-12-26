Shader "Anime/Motes"
{
    // Motes: small soft camera-facing dots, or specks cut from a row of shapes (MoteMeshBuilder),
    // filling a box that wraps round the camera (or, with Follow
    // Camera off, stands at the object's position, its axes the world's), drifting by the offset a MoteLayer writes and
    // wandering in time with the wind's sway. Faded near the lens, at the box's faces and against the scene's depth
    // (which needs the pipeline's depth texture), never smaller on screen than Least Size. Lit dust takes the world's
    // light and ambient; glow keeps its own colour. Premultiplied, writes no depth, in the pack's fog.
    Properties
    {
        [AnimeSection(Motes)]
        _MoteColor("Colour", Color) = (0.86, 0.82, 0.72, 0.55)
        [ToggleUI] _MoteGlow("Glows", Float) = 0
        _MoteSoftness("Softness", Range(0, 1)) = 0.5
        _MoteShare("Share Drawn", Range(0, 1)) = 1
        _MoteLowTierShare("Low Tier Share", Range(0, 1)) = 0.5
        _MoteSize("Size (m: min, max)", Vector) = (0.012, 0.024, 0, 0)
        _MoteLeastSize("Least Size", Range(0, 10)) = 2

        [NoScaleOffset] _MoteShapes("Shapes (a row of cells)", 2D) = "white" {}
        [IntRange] _MoteShapeCount("Shapes In The Row (0: round dots)", Range(0, 16)) = 0
        _MoteTumble("Tumble", Range(0, 1)) = 0
        [HDR] _MoteTintLow("Tint, One End", Color) = (1, 1, 1, 1)
        [HDR] _MoteTintHigh("Tint, Other End", Color) = (1, 1, 1, 1)

        [AnimeSection(Box)]
        [ToggleUI] _MoteFollowCamera("Follows The Camera", Float) = 1
        _MoteBox("Box (m: x, y, z, ahead)", Vector) = (16, 6, 16, 5)
        _MoteBoxFade("Face Fade", Range(0.02, 0.9)) = 0.3
        _MoteNearFade("Near Fade (m)", Range(0, 10)) = 1
        _MoteDepthFade("Depth Fade (m)", Range(0, 2)) = 0.3

        [AnimeSection(Movement)]
        _MoteWander("Wander (m)", Range(0, 1)) = 0.07
        [IntRange] _MoteWanderRate("Wander Rate", Range(1, 4)) = 1
        _MotePush("Pushed By Blows (m)", Range(0, 1)) = 0.2

        [HideInInspector] _MoteDrift("Drift", Vector) = (0, 0, 0, 0)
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
            #pragma vertex AnimeMoteVertex
            #pragma fragment AnimeMoteFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma dynamic_branch _ _ANIME_ATMOSPHERE

            #define ANIME_DIRECTOR_WORLD
            #include "../Includes/Ambience/AnimeMotes.hlsl"
            ENDHLSL
        }
    }

    Fallback Off
    CustomEditor "AnimeShaders.EditorTools.AnimeShaderGUI"
}
