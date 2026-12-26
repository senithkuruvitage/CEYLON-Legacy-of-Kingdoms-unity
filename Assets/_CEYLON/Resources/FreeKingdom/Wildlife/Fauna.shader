Shader "CEYLON/Wildlife/OriginalFauna"
{
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/_CEYLON/Resources/FreeKingdom/Sky/DayCycleLighting.hlsl"
            struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;half4 color:COLOR;half fog:TEXCOORD2;};
            V Vert(A a)
            {
                UNITY_SETUP_INSTANCE_ID(a);
                V o;o.world=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(a.normalOS);o.color=a.color;o.fog=ComputeFogFactor(o.positionCS.z);return o;
            }
            half4 Frag(V i):SV_Target
            {
                half3 n=normalize(i.normal),view=normalize(GetWorldSpaceViewDir(i.world));
                half3 c=CeylonAuthoredColor(i.color.rgb)*CeylonVegetationLight(n,i.world);
                half spec=pow(saturate(dot(reflect(-normalize(_CeylonLightDir.xyz),n),view)),23);
                c+=spec*i.color.a*_CeylonDirectional.rgb*.24;
                float caustic=max(0,sin(i.world.x*3.8+i.world.z*2.3+_Time.y*2)*sin(i.world.z*4.1-i.world.x*1.2-_Time.y*2.7));
                c=lerp(c,c*half3(.62,.83,.83)+caustic*.065,_CeylonUnderwater);
                return half4(MixFog(saturate(c),i.fog),1);
            }
            ENDHLSL
        }
    }
}
