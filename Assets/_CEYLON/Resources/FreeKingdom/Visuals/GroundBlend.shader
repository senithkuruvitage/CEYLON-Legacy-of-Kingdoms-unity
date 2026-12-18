Shader "CEYLON/World/ContinuousGround"
{
 Properties
 {
  _Control("Terrain weights",2D)="red"{}
  _Ground0("Grass",2D)="white"{}
  _Ground1("Earth",2D)="white"{}
  _Ground2("Rock",2D)="white"{}
  _Normal0("Grass normal",2D)="bump"{}
  _Normal1("Earth normal",2D)="bump"{}
  _Normal2("Rock normal",2D)="bump"{}
  _TerrainRect("Terrain rectangle",Vector)=(0,0,1,1)
  _Tile0("Grass tiling",Vector)=(1,1,0,0)
  _Tile1("Earth tiling",Vector)=(1,1,0,0)
  _Tile2("Rock tiling",Vector)=(1,1,0,0)
 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass
  {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _SHADOWS_SOFT
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_Control); SAMPLER(sampler_Control);
   TEXTURE2D(_Ground0); SAMPLER(sampler_Ground0);
   TEXTURE2D(_Ground1); SAMPLER(sampler_Ground1);
   TEXTURE2D(_Ground2); SAMPLER(sampler_Ground2);
   TEXTURE2D(_Normal0); SAMPLER(sampler_Normal0);
   TEXTURE2D(_Normal1); SAMPLER(sampler_Normal1);
   TEXTURE2D(_Normal2); SAMPLER(sampler_Normal2);
   CBUFFER_START(UnityPerMaterial)
   float4 _TerrainRect,_Tile0,_Tile1,_Tile2;
   CBUFFER_END
   struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;};
   struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;float4 shadow:TEXCOORD2;half fog:TEXCOORD3;};
   V Vert(A a)
   {
    V o;VertexPositionInputs p=GetVertexPositionInputs(a.positionOS.xyz);
    o.positionCS=p.positionCS;o.world=p.positionWS;o.normal=TransformObjectToWorldNormal(a.normalOS);
    o.shadow=GetShadowCoord(p);o.fog=ComputeFogFactor(p.positionCS.z);return o;
   }
   half4 Frag(V i):SV_Target
   {
    float2 p=i.world.xz-_TerrainRect.xy;
    half3 w=SAMPLE_TEXTURE2D(_Control,sampler_Control,saturate(p*_TerrainRect.zw)).rgb;
    w/=max(.001h,w.r+w.g+w.b);
    float2 uv0=p*_Tile0.xy+_Tile0.zw,uv1=p*_Tile1.xy+_Tile1.zw,uv2=p*_Tile2.xy+_Tile2.zw;
    half3 albedo=SAMPLE_TEXTURE2D(_Ground0,sampler_Ground0,uv0).rgb*w.r
     +SAMPLE_TEXTURE2D(_Ground1,sampler_Ground1,uv1).rgb*w.g+SAMPLE_TEXTURE2D(_Ground2,sampler_Ground2,uv2).rgb*w.b;
    half3 ts=normalize(UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal0,sampler_Normal0,uv0),.8)*w.r
     +UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal1,sampler_Normal1,uv1),.8)*w.g
     +UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal2,sampler_Normal2,uv2),.8)*w.b);
    half3 n=normalize(i.normal);half3 tangent=normalize(half3(1,0,0)-n*n.x);
    n=normalize(tangent*ts.x+cross(tangent,n)*ts.y+n*ts.z);
    InputData d=(InputData)0;
    d.positionWS=i.world;d.normalWS=n;d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);
    d.shadowCoord=i.shadow;d.bakedGI=SampleSH(n);d.vertexLighting=VertexLighting(i.world,n);
    d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);d.shadowMask=half4(1,1,1,1);
    SurfaceData s=(SurfaceData)0;s.albedo=albedo;s.alpha=1;s.occlusion=1;s.normalTS=half3(0,0,1);s.smoothness=0;
    half4 col=UniversalFragmentPBR(d,s);col.rgb=MixFog(col.rgb,i.fog);return col;
   }
   ENDHLSL
  }
 }
}
