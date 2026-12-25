Shader "CEYLON/Water/LandscapeFlow"
{
    Properties { _BaseColor ("River color",Color)=(.13,.40,.36,1) }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+1"}
        Pass
        {
            Name "LandscapeWater"
            Tags {"LightMode"="UniversalForward"}
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/_CEYLON/Resources/FreeKingdom/Sky/DayCycleLighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            CBUFFER_END
            struct A {float4 positionOS:POSITION; float3 normalOS:NORMAL;float2 uv:TEXCOORD0;};
            struct V {float4 positionCS:SV_POSITION;float3 pos:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;};
            V Vert(A a)
            {
                V o;o.pos=TransformObjectToWorld(a.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.pos);o.normal=TransformObjectToWorldNormal(a.normalOS);
                o.uv=a.uv;o.fog=ComputeFogFactor(o.positionCS.z);return o;
            }
            float Hash(float2 p){p=frac(p*float2(.1031,.11369));p+=dot(p,p.yx+19.19);return frac(p.x*p.y);}
            float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);}
            half4 Frag(V i):SV_Target
            {
                float time=_Time.y,steep=1-saturate(abs(normalize(i.normal).y));
                float2 p=i.pos.xz;
                float flow=Noise(p*.12+float2(.04,time*.38));
                float fine=Noise(p*.74+float2(flow,time*.7));
                float streak=Noise(float2(i.uv.x*35,i.pos.y*.15+time*2.3));
                float white=smoothstep(.12,.66,steep);
                float edge=1-smoothstep(0,.09,min(i.uv.x,1-i.uv.x));
                float foam=saturate(white*(.54+streak*.65)+edge*smoothstep(.62,.9,flow)*.55);
                float3 view=normalize(GetWorldSpaceViewDir(i.pos));
                float3 normal=normalize(float3((fine-.5)*.18,1,(flow-.5)*.16));
                float fresnel=pow(saturate(1-dot(normal,view)),4);
                half3 color=_BaseColor.rgb+(flow-.5)*.045+(fine-.5)*.035;
                color=lerp(color,lerp(half3(.06,.09,.15),half3(.43,.60,.69),_CeylonDaylight),fresnel*.45);
                color=lerp(color,half3(.83,.91,.90),foam*.88);
                color=CeylonWaterLight(color,view,flow-.5);
                return half4(MixFog(saturate(color),i.fog),1);
            }
            ENDHLSL
        }
    }
}
