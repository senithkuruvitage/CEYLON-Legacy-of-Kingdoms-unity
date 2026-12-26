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
            #pragma multi_compile_fog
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
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : COLOR;
                float3 local : TEXCOORD0;
                half2 surface : TEXCOORD1;
                half fog : TEXCOORD2;
            };
            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings o;
                float3 world=TransformObjectToWorld(input.positionOS.xyz);
                float3 origin=TransformObjectToWorld(float3(0,0,0));
                float phase=dot(origin.xz,float2(.089,.057));
                float wind=sin(_Time.y*1.12+phase)*.11+sin(_Time.y*2.3+phase*1.77)*.035;
                // Alpha marks leaf/grass flexibility. All trunks have zero flexibility.
                world.xz+=wind*input.color.a*float2(.88,.47)*(1+_CeylonWind*2.2);
                o.positionCS=TransformWorldToHClip(world);
                o.local=input.positionOS.xyz;
                o.surface=half2(input.color.a,saturate((input.color.r-input.color.g)*6));
                o.fog=ComputeFogFactor(o.positionCS.z);
                float3 normal=TransformObjectToWorldNormal(input.normalOS);
                half3 light=CeylonVegetationLight(normal,world);
                float variation=.88+.24*frac(sin(dot(origin.xz,float2(12.9898,78.233)))*43758.5453);
                o.color=lerp(input.color.rgb,CeylonAuthoredColor(input.color.rgb),_CeylonCycleEnabled)*light*variation;
                return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                // Low-cost object-space grain, antialiased as it recedes. Leaf and bark
                // patterns remain attached to the mesh during wind and tree felling.
                float3 p=input.local;
                float pixel=max(length(ddx(p)),length(ddy(p)));
                half nearDetail=1-smoothstep(.025,.17,pixel);
                float bark=sin(p.x*41+p.z*29+sin(p.y*3.2)*2.1)*.5+
                           sin(p.x*87-p.z*53+p.y*5.5)*.22;
                float leaf=sin(p.x*25+p.y*19)*sin(p.z*31-p.y*12);
                half grain=lerp(leaf,bark,input.surface.y*(1-input.surface.x));
                half3 shaded=input.color*(1+grain*.14*nearDetail)*(1-_CeylonWetness*.20);
                return half4(MixFog(saturate(shaded),input.fog),1);
            }
            ENDHLSL
        }
    }
}
