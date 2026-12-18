Shader "CEYLON/Vegetation/InstancedVertexColor"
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
                float3 world=TransformObjectToWorld(input.positionOS.xyz);o.positionCS=TransformWorldToHClip(world);
                float3 normal=TransformObjectToWorldNormal(input.normalOS);
                half3 light=CeylonVegetationLight(normal,world);
                o.color=lerp(input.color.rgb,CeylonAuthoredColor(input.color.rgb),_CeylonCycleEnabled)*light*half3(.78,.88,.78);
                return o;
            }
            half4 Frag(Varyings input) : SV_Target { return half4(input.color,1); }
            ENDHLSL
        }
    }
}
