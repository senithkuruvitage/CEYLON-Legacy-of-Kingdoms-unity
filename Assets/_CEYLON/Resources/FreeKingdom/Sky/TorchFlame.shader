Shader "CEYLON/Sky/TorchFlame"
{
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            Cull Off
            ZWrite Off
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _CeylonTorchStrength;
            struct Attributes {float4 positionOS:POSITION;float4 color:COLOR;};
            struct Varyings {float4 positionCS:SV_POSITION;half4 color:COLOR;};
            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 p=input.positionOS.xyz;
                float3 origin=TransformObjectToWorld(float3(0,0,0));
                float phase=dot(origin.xz,float2(.77,.37));
                float wave=sin(_Time.y*9.2+phase)*.065+sin(_Time.y*16.7+phase*.8)*.030;
                p.x+=wave*p.y*2.7;p.z+=sin(_Time.y*7.1+phase)*p.y*.15;
                p.y*=.90+.16*sin(_Time.y*12.0+phase);
                o.positionCS=TransformObjectToHClip(p);o.color=input.color;
                o.color.a*=saturate(_CeylonTorchStrength);
                return o;
            }
            half4 Frag(Varyings input):SV_Target{return input.color;}
            ENDHLSL
        }
    }
}
