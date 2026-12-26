Shader "Hidden/AnimeShaders/Tests/WindProbe"
{
    // For the tests only: calls every helper of AnimeWind.hlsl from a vertex shader, so the include is compiled for
    // each graphics API.
    Properties
    {
        [NoScaleOffset] _NoiseTex("Noise", 2D) = "gray" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "../../../../Shaders/Includes/Wind/AnimeWind.hlsl"

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            float4 Vertex(float4 positionOS : POSITION) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                half gust = AnimeWindGust(TEXTURE2D_ARGS(_NoiseTex, sampler_NoiseTex), positionWS);
                positionWS.xz += _AnimeWind.xy * (AnimeWindSpeed(gust) * AnimeWindSway(positionWS, 2.0, 0.25));
                return TransformWorldToHClip(positionWS);
            }

            half4 Fragment() : SV_Target
            {
                return half4(1, 1, 1, 1);
            }
            ENDHLSL
        }
    }
}
