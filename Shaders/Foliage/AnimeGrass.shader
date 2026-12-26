Shader "Anime/Grass"
{
    // Grass: opaque blade tufts (GrassMeshBuilder) standing on an Anime/Ground, lit in the vertex shader. Each blade
    // takes the field's colour at its root, so it shares the ground's look: copy the ground material's values into the
    // grass material (CopyMatchingPropertiesFromMaterial); the hidden settings below are the ground's. The pack's two
    // tones, cast and cloud shadows and fog; bends in the wind (WorldWind); grows nowhere in the ground's circle or on
    // bare earth; thins with distance. Casts no shadow. Two-sided. Groups: ground, grass.
    // A GrassField bakes the ground's answer at each tuft once (the BakeGround pass, never drawn by a camera).
    Properties
    {
        [AnimeSection(Blades)]
        _GrassTipLight("Tip Lightness", Range(0, 1)) = 0.15
        _GrassShadeJitter("Blade Shade Jitter", Range(0, 0.5)) = 0.06

        [AnimeSection(Wind)]
        _GrassBend("Wind Bend", Range(0, 0.5)) = 0.12
        _GrassSway("Sway", Range(0, 1)) = 0.35
        [IntRange] _GrassSwayRate("Sway Rate", Range(1, 6)) = 2

        [AnimeSection(Distance)]
        _GrassThinStart("Thinning Start (m)", Float) = 15
        _GrassThinEnd("Thinning End (m, 0 never)", Float) = 30
        _GrassShareKept("Share Kept", Range(0, 1)) = 0.35
        _GrassLowTierShare("Low Tier Share", Range(0, 1)) = 0.5
        _GrassFarWidth("Far Width", Range(1, 4)) = 2
        _GrassFarHeight("Far Height", Range(0, 1)) = 0.6
        _GrassNearDistance("Near Camera Shrink (m)", Range(0, 5)) = 1
        [HideInInspector] _GrassBaked("Ground Baked", Float) = 0

        [HideInInspector] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _ShadowTint("Shadow Tint", Color) = (0.7, 0.72, 0.82, 1)
        [HideInInspector] _ShadowThreshold("Shadow Threshold", Range(0, 1)) = 0.45
        [HideInInspector] _ShadowSoftness("Shadow Softness", Range(0, 1)) = 0.08
        [HideInInspector] _LightInfluence("Light Colour Influence", Range(0, 1)) = 1
        [HideInInspector] _AmbientStrength("Ambient Strength", Range(0, 1)) = 0.25
        [HideInInspector] _CastShadowStrength("Cast Shadow Strength", Range(0, 1)) = 1
        [HideInInspector] _CloudShadow("Cloud Shadow", Range(0, 1)) = 1
        [HideInInspector] _ContactShading("Contact Shading", Range(0, 1)) = 1
        [HideInInspector] _ContactThreshold("Contact Threshold", Range(0, 1)) = 0.6
        [HideInInspector] _ExtraLightStrength("Additional Light Strength", Range(0, 2)) = 1
        [HideInInspector] _ExtraLightCap("Additional Light Cap", Range(0, 2)) = 0.6
        [HideInInspector] _BumpScale("Normal Scale", Float) = 1
        [HideInInspector] _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.5

        [HideInInspector] [NoScaleOffset] _FieldDetail("Field Detail (packed)", 2D) = "linearGrey" {}
        [HideInInspector] _FieldTile("Field Tile Size (m)", Range(0.1, 20)) = 2
        [HideInInspector] _FieldDark("Field Dark", Color) = (0.3, 0.45, 0.22, 1)
        [HideInInspector] _FieldLight("Field Light", Color) = (0.56, 0.68, 0.4, 1)
        [HideInInspector] _FieldSecondDark("Field Second Dark (mask off)", Color) = (0.36, 0.42, 0.22, 1)
        [HideInInspector] _FieldSecondLight("Field Second Light (mask off)", Color) = (0.6, 0.62, 0.36, 1)
        [HideInInspector] _FieldSteps("Field Shade Steps (0 smooth)", Range(0, 6)) = 0
        [HideInInspector] _FieldNormal("Field Normal Strength", Range(0, 2)) = 0.3
        [HideInInspector] _FieldBreakUp("Field Break Up Tiling", Range(0, 1)) = 1
        [HideInInspector] _FieldStoneShade("Field Stone Shade", Range(0, 0.5)) = 0
        [HideInInspector] _FieldStoneMix("Field Stone Mix", Range(0, 1)) = 0
        [HideInInspector] _FieldStoneJoint("Field Stone Joint", Range(0, 1)) = 0.25
        [HideInInspector] _CircleTile("Circle Tile Size (m)", Range(0.1, 20)) = 2
        [HideInInspector] _CircleDark("Circle Dark", Color) = (0.5, 0.48, 0.45, 1)
        [HideInInspector] _CircleLight("Circle Light", Color) = (0.8, 0.78, 0.73, 1)
        [HideInInspector] _CircleSecondDark("Circle Second Dark (mask off)", Color) = (0.5, 0.48, 0.45, 1)
        [HideInInspector] _CircleSecondLight("Circle Second Light (mask off)", Color) = (0.8, 0.78, 0.73, 1)
        [HideInInspector] _CircleSteps("Circle Shade Steps (0 smooth)", Range(0, 6)) = 0
        [HideInInspector] _CircleNormal("Circle Normal Strength", Range(0, 2)) = 0.5
        [HideInInspector] _CircleBreakUp("Circle Break Up Tiling", Range(0, 1)) = 0
        [HideInInspector] _CircleStoneShade("Circle Stone Shade", Range(0, 0.5)) = 0
        [HideInInspector] _CircleStoneMix("Circle Stone Mix", Range(0, 1)) = 0
        [HideInInspector] _CircleStoneJoint("Circle Stone Joint", Range(0, 1)) = 0.25
        [HideInInspector] _PatchScale("Patch Scale (per metre)", Float) = 0.04
        [HideInInspector] _PatchStrength("Patch Strength", Range(0, 1)) = 0.15
        [HideInInspector] _EarthColor("Bare Earth Colour", Color) = (0.55, 0.45, 0.32, 1)
        [HideInInspector] _EarthAmount("Bare Earth Amount", Range(0, 0.5)) = 0.06
        [HideInInspector] _PatchTint("Field Patch Tint (alpha: strength)", Color) = (0.42, 0.58, 0.36, 0)
        [HideInInspector] _PatchTintScale("Field Patch Tint Scale (per metre)", Float) = 0.01
        [HideInInspector] _PatchTintCover("Field Patch Tint Cover", Range(0, 1)) = 0.4
        [HideInInspector] _PatchTintSoftness("Field Patch Tint Softness", Range(0.01, 0.5)) = 0.15
        [HideInInspector] _BreakUpScale("Break Up Second Read Scale", Range(0.1, 4)) = 0.43
        [HideInInspector] _BreakUpAngle("Break Up Second Read Angle", Range(0, 360)) = 37
        [HideInInspector] _GroundCircle("Circle", Vector) = (0, 0, 15, 0.6)
        [HideInInspector] _EdgeSoftness("Circle Edge Softness (m)", Range(0.01, 5)) = 0.8
        [HideInInspector] _DetailFadeStart("Detail Fade Start (m)", Float) = 25
        [HideInInspector] _DetailFadeRange("Detail Fade Range (m)", Float) = 40
        [HideInInspector] [NoScaleOffset] _AnimeNoiseTex("Noise (baked)", 2D) = "gray" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 300

        HLSLINCLUDE
        #define ANIME_GROUP_GROUND
        #define ANIME_GROUP_GRASS
        #define ANIME_DIRECTOR_WORLD
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex AnimeGrassVertex
            #pragma fragment AnimeGrassFragment

            // Hard shadows only: soft filtering would cost several samples a vertex. Screen-space shadows can't be
            // read per vertex, so under them grass receives none.
            #pragma multi_compile_vertex _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma dynamic_branch _ _ANIME_ATMOSPHERE
            #pragma dynamic_branch _ _ANIME_CLOUD_SHADOWS

            #include "../Includes/Foliage/AnimeGrass.hlsl"
            #include "../Includes/Core/AnimeLighting.hlsl"
            #include "../Includes/Core/AnimeFog.hlsl"

            struct AnimeGrassVaryings
            {
                half3 colour : TEXCOORD0;
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // The two tones at the root (one light, one shadow read and one cloud read for the whole blade), then fog.
            half3 AnimeGrassShade(AnimeGrassBlade blade, half3 albedo, float fogDepth)
            {
                half3 up = half3(TransformObjectToWorldNormal(float3(0.0, 1.0, 0.0)));
                Light mainLight = GetMainLight();
                half3 lightDirection = half3(AnimeDirectorLightDirection(mainLight.direction));
                half litWeight = AnimeToneWeight(AnimeHalfLambert(up, lightDirection), _ShadowThreshold, _ShadowSoftness);
                half castLit = AnimeCastLit(MainLightRealtimeShadow(TransformWorldToShadowCoord(blade.rootWS)));
                litWeight = lerp(litWeight, min(litWeight, castLit), AnimeCastStrength(blade.rootWS));
            #if defined(_ANIME_CLOUD_SHADOWS_KEYWORD_DECLARED) || defined(_ANIME_CLOUD_SHADOWS)
                UNITY_BRANCH
                if (ANIME_CLOUD_SHADOWS_ON)
                    litWeight *= 1.0h - AnimeCloudShadowLod(blade.rootWS, normalize(mainLight.direction)) * _CloudShadow;
            #endif
                half3 lightColor = mainLight.color * AnimeDirectorLightColorMultiplier();
                half3 ambient = AnimeDirectorAmbient(AnimeProbeAmbient());
                half3 colour = lerp(AnimeShadeTone(albedo, ambient), AnimeLitTone(albedo, lightColor), litWeight);

                float fogFactor = 0.0;
            #if !defined(_FOG_FRAGMENT)
                fogFactor = ComputeFogFactor(fogDepth);
            #endif
                return AnimeApplyFog(colour, blade.rootWS, InitializeInputDataFog(float4(blade.rootWS, 1.0), fogFactor));
            }

            AnimeGrassVaryings AnimeGrassVertex(AnimeGrassAttributes input)
            {
                AnimeGrassVaryings output = (AnimeGrassVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                AnimeGrassBlade blade = AnimeGrassShape(input);
                output.positionCS = TransformWorldToHClip(blade.positionWS);
                UNITY_BRANCH
                if (blade.stands)
                {
                    half detail = 1.0h - blade.past;
                    half light = _GrassTipLight * input.blade.x + (input.blade.w * 2.0h - 1.0h) * _GrassShadeJitter;
                    output.colour = AnimeGrassShade(blade, blade.ground * (1.0h + light * detail), output.positionCS.z);
                }
                return output;
            }

            half4 AnimeGrassFragment(AnimeGrassVaryings input) : SV_Target
            {
                return half4(input.colour, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex AnimeGrassDepthVertex
            #pragma fragment AnimeGrassDepthFragment

            #include "../Includes/Foliage/AnimeGrass.hlsl"

            struct AnimeGrassDepthVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            AnimeGrassDepthVaryings AnimeGrassDepthVertex(AnimeGrassAttributes input)
            {
                AnimeGrassDepthVaryings output = (AnimeGrassDepthVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformWorldToHClip(AnimeGrassShape(input).positionWS);
                return output;
            }

            half AnimeGrassDepthFragment(AnimeGrassDepthVaryings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }

        // Depth and normals for the passes that read them (SSAO's DepthNormals prepass): the same shape as DepthOnly,
        // so grass is in the depth texture there too, and the ground's up as its normal.
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex AnimeGrassDepthNormalsVertex
            #pragma fragment AnimeGrassDepthNormalsFragment

            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #include "../Includes/Foliage/AnimeGrass.hlsl"

            struct AnimeGrassDepthNormalsVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            AnimeGrassDepthNormalsVaryings AnimeGrassDepthNormalsVertex(AnimeGrassAttributes input)
            {
                AnimeGrassDepthNormalsVaryings output = (AnimeGrassDepthNormalsVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformWorldToHClip(AnimeGrassShape(input).positionWS);
                return output;
            }

            void AnimeGrassDepthNormalsFragment(AnimeGrassDepthNormalsVaryings input, out half4 outNormalWS : SV_Target0
            #if defined(_WRITE_RENDERING_LAYERS)
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                float3 normalWS = float3(0.0, 1.0, 0.0);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                outNormalWS = half4(PackFloat2To888(saturate(octNormalWS * 0.5 + 0.5)), 0.0);
            #else
                outNormalWS = half4(normalWS, 0.0);
            #endif
            #if defined(_WRITE_RENDERING_LAYERS)
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }

        // Not a drawing pass: GrassField runs it over its ground map, a texel a tuft, when it builds. No camera draws its
        // light mode. It runs the ground's own AnimeFieldAtRoot with this material's copy of the ground's values.
        Pass
        {
            Name "BakeGround"
            Tags { "LightMode" = "AnimeGrassBake" }

            ZWrite Off
            ZTest Always
            Cull Off
            Blend Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex AnimeGrassBakeVertex
            #pragma fragment AnimeGrassBakeFragment

            #include "../Includes/Foliage/AnimeGrass.hlsl"

            // A texel a tuft, as the map's: the root's world x and z.
            TEXTURE2D_FLOAT(_GrassRoots);

            float4 AnimeGrassBakeVertex(uint vertex : SV_VertexID) : SV_POSITION
            {
                return GetFullScreenTriangleVertexPosition(vertex);
            }

            // The pixel's own coordinates name the texel on every API, so no flip can cross two tufts.
            float4 AnimeGrassBakeFragment(float4 positionCS : SV_POSITION) : SV_Target
            {
                float2 root = LOAD_TEXTURE2D_LOD(_GrassRoots, int2(positionCS.xy), 0).xy;
                AnimeFieldRoot field = AnimeFieldAtRoot(float3(root.x, 0.0, root.y));
                return float4(field.colour, field.grows);
            }
            ENDHLSL
        }
    }

    Fallback Off
    CustomEditor "AnimeShaders.EditorTools.AnimeShaderGUI"
}
