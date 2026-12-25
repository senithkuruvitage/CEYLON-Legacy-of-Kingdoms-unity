Shader "CEYLON/Water/GeographicShoreline"
{
    Properties
    {
        _BaseColor ("Water Color", Color) = (0.105,0.32,0.32,1)
        _ShoreData ("Distance field", 2D) = "white" {}
        _WaterMap ("Origin XY, Inv Size, Cell Size", Vector) = (0,0,0.00025,10)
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
            TEXTURE2D(_ShoreData);
            SAMPLER(sampler_ShoreData);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _WaterMap;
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
                p=frac(p*float2(.1031,.11369));
                p+=dot(p,p.yx+19.19);
                return frac(p.x*p.y);
            }
            float Noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                            lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 p=input.positionWS.xz;
                float2 uv=(p-_WaterMap.xy)*_WaterMap.z;
                float cells=SAMPLE_TEXTURE2D(_ShoreData,sampler_ShoreData,uv).r*8;
                // Trim only inside existing water geometry, never expand water onto land.
                clip(cells-.53);
                float shoreMeters=max(0,cells-.53)*_WaterMap.w;
                float shallowness=1-smoothstep(0,24,shoreMeters);
                float t=_Time.y;
                float flow=Noise(p*.075+float2(t*.045,-t*.026));
                float2 q=p*.31+float2(flow*2,t*.11);
                float ripples=Noise(q+float2(t*.055,flow));
                float filter=1-smoothstep(.22,1.1,max(length(ddx(q)),length(ddy(q))));
                float3 view=normalize(GetWorldSpaceViewDir(input.positionWS));
                float grazing=pow(saturate(1-abs(view.y)),3);
                half3 color=lerp(_BaseColor.rgb,half3(.24,.43,.34),shallowness*.53);
                color=lerp(color,half3(.39,.54,.59),grazing*.23);
                color+=(flow-.5)*.028+(ripples-.5)*.032*filter;
                color+=smoothstep(.74,.93,ripples)*.034*filter;
                // Two traveling wave directions and derivative-filtered fine surface ripples.
                float2 a=p*1.3+float2(t*.17,-t*.10);
                float fine=Noise(a)*.55+Noise(p*.86+float2(-t*.12,t*.08))*.45;
                float fineFilter=1-smoothstep(.18,.82,max(length(ddx(a)),length(ddy(a))));
                float wave=(fine-.5)*fineFilter;
                float3 normal=normalize(float3((ripples-.5)*.13+wave*.15,1,(flow-.5)*.09-wave*.12));
                float fresnel=pow(saturate(1-dot(normal,view)),4);
                half3 reflected=lerp(half3(.055,.08,.14),half3(.37,.56,.65),_CeylonDaylight);
                color=lerp(color,reflected,fresnel*.36);
                color+=wave*.026;
                color=CeylonWaterLight(color,view,ripples-.5+wave*.45);
                return half4(MixFog(saturate(color),input.fog),1);
            }
            ENDHLSL
        }
    }
}
