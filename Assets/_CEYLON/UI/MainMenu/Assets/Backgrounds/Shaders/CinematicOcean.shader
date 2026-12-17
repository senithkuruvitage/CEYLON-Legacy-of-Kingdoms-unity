Shader "CEYLON/Cinematic/Ocean"
{
    Properties
    {
        _MainTex ("Historical Background", 2D) = "white" {}
        _OceanMask ("Ocean Mask", 2D) = "black" {}

        _WaveStrength ("Wave Strength", Range(0, 0.01)) = 0.0015
        _WaveSpeed ("Wave Speed", Range(0, 3)) = 0.45
        _WaveFrequency ("Wave Frequency", Range(5, 100)) = 35
        _ShimmerStrength ("Water Shimmer", Range(0, 0.1)) = 0.015
        _AnimationEnabled ("Animation Enabled", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }

        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            TEXTURE2D(_OceanMask);
            SAMPLER(sampler_OceanMask);

            CBUFFER_START(UnityPerMaterial)
                float _WaveStrength;
                float _WaveSpeed;
                float _WaveFrequency;
                float _ShimmerStrength;
                float _AnimationEnabled;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;

                output.positionHCS =
                    TransformObjectToHClip(input.positionOS.xyz);

                output.uv = input.uv;

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;

                float mask = SAMPLE_TEXTURE2D(
                    _OceanMask,
                    sampler_OceanMask,
                    uv
                ).r;

                float time = _Time.y * _WaveSpeed;

                float wave1 = sin(
                    uv.y * _WaveFrequency + time
                );

                float wave2 = cos(
                    uv.x * _WaveFrequency * 0.7 - time
                );

                float2 distortion = float2(
                    wave1,
                    wave2 * 0.4
                );

                distortion *=
                    _WaveStrength *
                    mask *
                    _AnimationEnabled;

                float2 animatedUV = saturate(
                    uv + distortion
                );

                half4 original = SAMPLE_TEXTURE2D(
                    _MainTex,
                    sampler_MainTex,
                    uv
                );

                half4 animated = SAMPLE_TEXTURE2D(
                    _MainTex,
                    sampler_MainTex,
                    animatedUV
                );

                half4 result = lerp(
                    original,
                    animated,
                    mask * _AnimationEnabled
                );

                float shimmer = sin(
                    uv.x * 75 +
                    uv.y * 45 +
                    time * 2
                );

                result.rgb = saturate(
                    result.rgb +
                    shimmer *
                    mask *
                    _ShimmerStrength *
                    _AnimationEnabled
                );

                return result;
            }

            ENDHLSL
        }
    }
}
