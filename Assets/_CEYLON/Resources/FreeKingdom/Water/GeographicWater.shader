Shader "CEYLON/Water/GeographicSurface"
{
    Properties
    {
        _BaseColor ("Water Color", Color) = (0.105,0.32,0.32,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+1" }
        Pass
        {
            Name "GeographicWater"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/_CEYLON/Resources/FreeKingdom/Sky/DayCycleLighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half fog:TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionWS=TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.positionWS);
                o.fog=ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);

                f = f * f * (3.0 - 2.0 * f);

                return lerp(
                    lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                    lerp(
                        Hash(i + float2(0, 1)),
                        Hash(i + float2(1, 1)),
                        f.x
                    ),
                    f.y
                );
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz;
                float t = _Time.y;

                float broad = Noise(
                    p * 0.045 + float2(t * 0.025, 0)
                );

                float detail = Noise(
                    p * 0.21 + float2(0, t * 0.045)
                );

                float pixelSize = length(fwidth(p));

                float detailFade =
                    1 - smoothstep(1.0, 6.0, pixelSize);

                float wave =
                    (broad - 0.5) * 0.035 +
                    (detail - 0.5) * 0.015 * detailFade;

                float3 view = normalize(
                    GetWorldSpaceViewDir(input.positionWS)
                );

                float grazing = pow(
                    saturate(1 - abs(view.y)), 2
                );

                half3 color = _BaseColor.rgb + wave;

                color = lerp(
                    color,
                    half3(0.37, 0.52, 0.53),
                    grazing * 0.30
                );

                color=CeylonWaterLight(color,view,detail-.5);
                return half4(MixFog(saturate(color),input.fog),1);
            }
            ENDHLSL
        }
    }
}
