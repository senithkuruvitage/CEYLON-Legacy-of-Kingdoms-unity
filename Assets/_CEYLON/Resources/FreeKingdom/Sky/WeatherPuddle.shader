Shader "CEYLON/Weather/Puddle"
{
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/_CEYLON/Resources/FreeKingdom/Sky/DayCycleLighting.hlsl"
            struct A{float4 positionOS:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;half fog:TEXCOORD2;};
            V Vert(A a){UNITY_SETUP_INSTANCE_ID(a);V o;o.world=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.uv=a.uv;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
            half4 Frag(V i):SV_Target
            {
                float r=length(i.uv-.5)*2, ripple=sin(i.world.x*23+_Time.y*8)*sin(i.world.z*18-_Time.y*6);
                half3 c=lerp(half3(.045,.082,.1),half3(.23,.31,.35),_CeylonDaylight)+max(0,ripple)*.055*_CeylonWeather;
                return half4(MixFog(c,i.fog),saturate((1-smoothstep(.68,1,r))*_CeylonWetness*.52));
            }
            ENDHLSL
        }
    }
}
