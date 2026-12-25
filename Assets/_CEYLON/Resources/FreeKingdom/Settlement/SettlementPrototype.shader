Shader "CEYLON/Settlement/PrototypeVertexColor"
{
    Properties
    {
        _SurfaceDetail ("Architectural weathering", Range(0,1)) = 0
        _StoneMap ("Weathered masonry", 2D) = "white" {}
        _WoodMap ("Timber grain", 2D) = "white" {}
        _ClayMap ("Clay plaster", 2D) = "white" {}
        _ThatchMap ("Woven palm thatch", 2D) = "white" {}
        _EarthMap ("Packed earth", 2D) = "white" {}
        _VatadageBrick ("Ancient brick coursing", 2D) = "gray" {}
        _VatadageGranite ("Weathered granite", 2D) = "gray" {}
        _SurfaceMap ("Packed stone, wood, thatch detail", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _SurfaceDetail;
        CBUFFER_END
        ENDHLSL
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/_CEYLON/Resources/FreeKingdom/Sky/DayCycleLighting.hlsl"
            TEXTURE2D(_SurfaceMap); SAMPLER(sampler_SurfaceMap);
            TEXTURE2D(_StoneMap); SAMPLER(sampler_StoneMap);
            TEXTURE2D(_WoodMap); SAMPLER(sampler_WoodMap);
            TEXTURE2D(_ClayMap); SAMPLER(sampler_ClayMap);
            TEXTURE2D(_ThatchMap); SAMPLER(sampler_ThatchMap);
            TEXTURE2D(_EarthMap); SAMPLER(sampler_EarthMap);
            TEXTURE2D(_VatadageBrick); SAMPLER(sampler_VatadageBrick);
            TEXTURE2D(_VatadageGranite); SAMPLER(sampler_VatadageGranite);
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv:TEXCOORD0; float2 surface:TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half3 color : COLOR; float4 shadowCoord : TEXCOORD2; float2 uv:TEXCOORD3; float surface:TEXCOORD4; half fog:TEXCOORD5; };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs position=GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS=position.positionCS;o.positionWS=position.positionWS;
                o.normalWS=TransformObjectToWorldNormal(input.normalOS);
                o.color=input.color.rgb;o.shadowCoord=GetShadowCoord(position);o.uv=input.uv;o.surface=input.surface.x;o.fog=ComputeFogFactor(position.positionCS.z);
                return o;
            }
            half3 AuthoredToWorkingColor(half3 c)
            {
                // Mesh colors are authored in display RGB. Unity does not sRGB-decode vertex attributes.
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    return c*(c*(c*.305306011h+.682171111h)+.012522878h);
                #else
                    return c;
                #endif
            }
            half4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half3 n=normalize(input.normalWS)*IS_FRONT_VFACE(face,1,-1);
                half3 rgb=saturate(input.color);
                half3 albedo=AuthoredToWorkingColor(rgb);
                if(input.surface>.5 && _SurfaceDetail>.01)
                {
                    float2 uv=input.uv;
                    half4 tex=half4(1,1,1,.5);
                    if(input.surface<1.5)tex=SAMPLE_TEXTURE2D(_StoneMap,sampler_StoneMap,uv*.72);
                    else if(input.surface<2.5)tex=SAMPLE_TEXTURE2D(_WoodMap,sampler_WoodMap,uv.yx*float2(.7,1.1));
                    else if(input.surface<3.5)tex=SAMPLE_TEXTURE2D(_ClayMap,sampler_ClayMap,uv*.72);
                    else if(input.surface<4.5)tex=SAMPLE_TEXTURE2D(_ThatchMap,sampler_ThatchMap,uv*1.1);
                    else if(input.surface>7.5)
                    {
                        if(input.surface<8.5)
                        {
                            tex=SAMPLE_TEXTURE2D(_VatadageBrick,sampler_VatadageBrick,uv*.5);
                            tex.rgb=.4h+.95h*saturate(tex.rgb*1.7h);
                        }
                        else
                        {
                            tex=SAMPLE_TEXTURE2D(_VatadageGranite,sampler_VatadageGranite,uv*.85);
                            tex.rgb=.77h+.47h*saturate(tex.rgb*1.8h);
                        }
                    }
                    else if(input.surface>6.5)
                    {
                        tex=SAMPLE_TEXTURE2D(_StoneMap,sampler_StoneMap,uv*.85);
                        // Monument vertex colors carry the individual bricks and carving.
                        // Modulate that palette instead of repainting historical features.
                        tex.rgb=lerp(.72,1.22, saturate(dot(tex.rgb,half3(.333,.333,.334))*2));
                    }
                    else if(input.surface>5.5)tex=SAMPLE_TEXTURE2D(_EarthMap,sampler_EarthMap,uv*.6);
                    albedo*=tex.rgb;
                    // Small-scale height perturbation from the authored texture alpha.
                    float3 dx=ddx(input.positionWS),dy=ddy(input.positionWS);
                    float3 r1=cross(dy,n),r2=cross(n,dx);
                    float det=dot(dx,r1);
                    if(abs(det)>1e-7)
                        n=normalize(n-(r1*ddx(tex.a)+r2*ddy(tex.a))*((input.surface>9.5?.004:.018)/det));
                }
                else if(_SurfaceDetail>.01)
                {
                    float3 p=input.positionWS*.72;
                    half3 w=abs(n);w*=w;w/=max(.001,w.x+w.y+w.z);
                    half3 grain=SAMPLE_TEXTURE2D(_SurfaceMap,sampler_SurfaceMap,p.zy).rgb*w.x
                        +SAMPLE_TEXTURE2D(_SurfaceMap,sampler_SurfaceMap,p.xz).rgb*w.y
                        +SAMPLE_TEXTURE2D(_SurfaceMap,sampler_SurfaceMap,p.xy).rgb*w.z;
                    // Neutral masonry, darker warm timber, ochre thatch. Retain authored colors.
                    half timber=saturate((rgb.r-rgb.b-.10h)*4)*saturate((.54h-rgb.r)*5);
                    half roof=saturate((abs(n.y)-.35h)*2)*saturate((rgb.r-rgb.b-.12h)*4);
                    half detail=lerp(lerp(grain.r,grain.g,timber),grain.b,roof);
                    albedo*=lerp(1,lerp(.57h,1.36h,detail),_SurfaceDetail);
                }
                Light sun=GetMainLight(input.shadowCoord);
                half ndl=saturate(dot(n,sun.direction));
                half3 ambient=max(SampleSH(n),half3(.18,.19,.19));
                // Restrained daylight; shadowed faces keep the original material hue.
                half3 illumination=ambient*.64h+sun.color*(.13h+.76h*ndl*sun.shadowAttenuation);
                if(_CeylonCycleEnabled>.5)
                {
                    half diffuse=.09h+.85h*saturate(dot(n,_CeylonLightDir.xyz))*sun.shadowAttenuation;
                    illumination=_CeylonAmbient.rgb*.91h+_CeylonDirectional.rgb*diffuse+CeylonTorchLight(input.positionWS,n);
                }
                return half4(MixFog(albedo*illumination,input.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            Cull Off
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection;
            float4 ShadowVert(float4 positionOS:POSITION,float3 normalOS:NORMAL):SV_POSITION
            {
                float3 p=TransformObjectToWorld(positionOS.xyz);
                float3 n=TransformObjectToWorldNormal(normalOS);
                float4 clip=TransformWorldToHClip(ApplyShadowBias(p,n,_LightDirection));
                #if UNITY_REVERSED_Z
                clip.z=min(clip.z,clip.w*UNITY_NEAR_CLIP_VALUE);
                #else
                clip.z=max(clip.z,clip.w*UNITY_NEAR_CLIP_VALUE);
                #endif
                return clip;
            }
            half4 ShadowFrag():SV_Target{return 0;}
            ENDHLSL
        }
    }
}
