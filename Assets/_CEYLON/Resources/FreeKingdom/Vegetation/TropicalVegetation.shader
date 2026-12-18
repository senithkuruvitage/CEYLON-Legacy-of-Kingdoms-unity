Shader "CEYLON/Vegetation/TropicalVertexColor"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/_CEYLON/Resources/FreeKingdom/Sky/DayCycleLighting.hlsl"
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings { float4 positionCS : SV_POSITION; half3 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings o;
                float3 world=TransformObjectToWorld(input.positionOS.xyz);
                float3 origin=TransformObjectToWorld(float3(0,0,0));
                float phase=dot(origin.xz,float2(.089,.057));
                float wind=sin(_Time.y*1.12+phase)*.11+sin(_Time.y*2.3+phase*1.77)*.035;
                // Alpha marks leaf/grass flexibility. All trunks have zero flexibility.
                world.xz+=wind*input.color.a*float2(.88,.47);
                o.positionCS=TransformWorldToHClip(world);
                float3 normal=TransformObjectToWorldNormal(input.normalOS);
                half3 light=CeylonVegetationLight(normal,world);
                float variation=.88+.24*frac(sin(dot(origin.xz,float2(12.9898,78.233)))*43758.5453);
                o.color=lerp(input.color.rgb,CeylonAuthoredColor(input.color.rgb),_CeylonCycleEnabled)*light*variation;
                return o;
            }
            half4 Frag(Varyings input) : SV_Target { return half4(input.color,1); }
            ENDHLSL
        }
    }
}
