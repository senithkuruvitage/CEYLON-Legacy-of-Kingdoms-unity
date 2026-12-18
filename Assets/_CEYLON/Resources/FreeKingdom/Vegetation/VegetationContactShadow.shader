Shader "CEYLON/Vegetation/ContactShadow"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Pass
        {
            Name "ContactShadow"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _CeylonCycleEnabled,_CeylonDaylight;
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; half alpha : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                o.alpha=input.color.a;
                return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                return half4(.025,.045,.025,smoothstep(0,.38,input.alpha)*.38*lerp(1,lerp(.24,1,_CeylonDaylight),_CeylonCycleEnabled));
            }
            ENDHLSL
        }
    }
}
