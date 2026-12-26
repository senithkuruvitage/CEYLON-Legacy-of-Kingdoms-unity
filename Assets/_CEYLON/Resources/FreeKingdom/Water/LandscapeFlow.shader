Shader "CEYLON/Water/LandscapeFlow"
{
    Properties { _BaseColor ("River color",Color)=(.13,.40,.36,1) }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass
        {
            Name "LandscapeWater"
            Tags {"LightMode"="UniversalForward"}
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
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
                float detailFade=1-smoothstep(.15,1.1,max(length(ddx(p)),length(ddy(p))));
                float cascade=sin(i.pos.y*3.5+time*5.0+i.uv.x*18.0);
                foam=saturate(foam+white*smoothstep(.45,.95,cascade)*.22*detailFade);
                float ripple=sin(p.x*2.1+p.y*1.5+time*2.8)*sin(p.y*2.8-p.x*.8-time*1.5);
                float rainRipple=smoothstep(.72,.97,ripple)*_CeylonWeather*detailFade;
                float3 view=normalize(GetWorldSpaceViewDir(i.pos));
                float3 normal=normalize(float3((fine-.5)*.18,1,(flow-.5)*.16));
                float fresnel=pow(saturate(1-abs(dot(normal,view))),4);
                half3 color=_BaseColor.rgb+(flow-.5)*.045+(fine-.5)*.035;
                color=lerp(color,lerp(half3(.06,.09,.15),half3(.43,.60,.69),_CeylonDaylight),fresnel*.45);
                color=lerp(color,half3(.83,.91,.90),foam*.88);
                color+=rainRipple*.07;
                color=CeylonWaterLight(color,view,flow-.5);
                half alpha=saturate(.31+fresnel*.47+foam*.48+rainRipple*.06);
                if(view.y<0){alpha=saturate(.22+fresnel*.40+foam*.44);color=lerp(color,half3(.08,.25,.23),.25);}
                return half4(MixFog(saturate(color),i.fog),alpha);
            }
            ENDHLSL
        }
    }
}
