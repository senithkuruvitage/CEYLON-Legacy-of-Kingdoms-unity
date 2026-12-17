Shader "CEYLON/Cinematic/AdvancedMotion"
{
    Properties
    {
        _MainTex ("Historical Background", 2D) = "white" {}
        _OceanMask ("Ocean Mask", 2D) = "black" {}
        _MotionMask ("Packed Motion Mask", 2D) = "black" {}

        [Header(Ocean Animation)]
        _WaveStrength ("Wave Strength", Range(0, 0.01)) = 0.0035
        _WaveSpeed ("Wave Speed", Range(0, 3)) = 0.8
        _WaveFrequency ("Wave Frequency", Range(5, 100)) = 30
        _ShimmerStrength ("Water Shimmer", Range(0, 0.1)) = 0.025

        [Header(Ship Animation)]
        _ShipStrength ("Ship Motion Strength", Range(0, 0.01)) = 0.0015
        _ShipSpeed ("Ship Motion Speed", Range(0, 3)) = 0.7

        [Header(Sail Animation)]
        _SailStrength ("Sail Strength", Range(0, 0.01)) = 0.0015
        _SailSpeed ("Sail Speed", Range(0, 5)) = 1.2

        [Header(Flag Animation)]
        _FlagStrength ("Flag Strength", Range(0, 0.01)) = 0.003
        _FlagSpeed ("Flag Speed", Range(0, 8)) = 2.5
        _FlagFrequency ("Flag Frequency", Range(10, 250)) = 120

        [Header(Animation Controls)]
        _EnableShips ("Enable Ships", Range(0, 1)) = 1
        _EnableSails ("Enable Sails", Range(0, 1)) = 1
        _EnableFlags ("Enable Flags", Range(0, 1)) = 1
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

            TEXTURE2D(_MotionMask);
            SAMPLER(sampler_MotionMask);

            CBUFFER_START(UnityPerMaterial)

            float _WaveStrength;
            float _WaveSpeed;
            float _WaveFrequency;
            float _ShimmerStrength;

            float _ShipStrength;
            float _ShipSpeed;

            float _SailStrength;
            float _SailSpeed;

            float _FlagStrength;
            float _FlagSpeed;
            float _FlagFrequency;

            float _EnableShips;
            float _EnableSails;
            float _EnableFlags;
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
                float time = _Time.y;

                float ocean = SAMPLE_TEXTURE2D(
                    _OceanMask, sampler_OceanMask, uv
                ).r;

                float3 motion = SAMPLE_TEXTURE2D(
                    _MotionMask, sampler_MotionMask, uv
                ).rgb;

                float ships = motion.r * _EnableShips;
                float sails = motion.g * _EnableSails;
                float flags = motion.b * _EnableFlags;

                // Keep ocean distortion away from moving objects.
                ocean *= 1.0 - saturate(max(motion.r, motion.b));

                float2 distortion = float2(0.0, 0.0);

                // Ocean waves
                float oceanTime = time * _WaveSpeed;

                distortion += float2(
                    sin(uv.y * _WaveFrequency + oceanTime),
                    cos(uv.x * _WaveFrequency * 0.7 - oceanTime) * 0.4
                ) * _WaveStrength * ocean;

                // Gentle ship bobbing
                float shipPhase = time * _ShipSpeed + uv.x * 12.0;

                distortion.y +=
                    sin(shipPhase) * _ShipStrength * ships;

                distortion.x +=
                    cos(shipPhase) * _ShipStrength * ships * 0.3;

                // Sail deformation
                float sailWave = sin(
                    uv.y * 90.0 + time * _SailSpeed
                );

                distortion.x +=
                    sailWave * _SailStrength * sails;

                // Wind-driven flags
                float flagWave = sin(
                    uv.x * _FlagFrequency - time * _FlagSpeed
                );

                float secondaryWave = sin(
                    uv.y * 80.0 + time * _FlagSpeed * 0.7
                );

                distortion.y +=
                    flagWave * _FlagStrength * flags;

                distortion.x +=
                    secondaryWave * _FlagStrength * flags * 0.3;

                distortion *= _AnimationEnabled;

                float2 animatedUV = saturate(uv + distortion);

                half4 result = SAMPLE_TEXTURE2D(
                    _MainTex, sampler_MainTex, animatedUV
                );

                // Water shimmer
                float shimmer = sin(
                    uv.x * 75.0 +
                    uv.y * 45.0 +
                    oceanTime * 2.0
                );

                result.rgb = saturate(
                    result.rgb +
                    shimmer *
                    ocean *
                    _ShimmerStrength *
                    _AnimationEnabled
                );

                return result;
            }

            ENDHLSL
        }
    }
}
