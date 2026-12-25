#ifndef CEYLON_DAY_CYCLE_LIGHTING_INCLUDED
#define CEYLON_DAY_CYCLE_LIGHTING_INCLUDED
float _CeylonCycleEnabled;
float _CeylonWeather,_CeylonWetness,_CeylonWind,_CeylonUnderwater;
float _CeylonDaylight;
float _CeylonTorchStrength;
float4 _CeylonAmbient;
float4 _CeylonDirectional;
float4 _CeylonLightDir;
float4 _CeylonTorchPositions[6];

half3 CeylonAuthoredColor(half3 c)
{
    #if !defined(UNITY_COLORSPACE_GAMMA)
    return c*(c*(c*.305306011h+.682171111h)+.012522878h);
    #else
    return c;
    #endif
}
half3 CeylonTorchLight(float3 positionWS,half3 normalWS)
{
    half3 output=0;
    if(_CeylonCycleEnabled<.5||_CeylonTorchStrength<.025)return output;
    [unroll] for(int i=0;i<6;i++)
    {
        float4 lamp=_CeylonTorchPositions[i];
        float3 delta=lamp.xyz-positionWS;
        float d2=dot(delta,delta);
        float fade=saturate(1-d2/(7.5*7.5));
        float atten=fade*fade/(1+d2*.13);
        half ndl=max(.18h,saturate(dot(normalWS,delta*rsqrt(max(d2,.0001)))));
        output+=half3(1.0,.37,.095)*(lamp.w*2.1*atten*ndl);
    }
    return output;
}
half3 CeylonVegetationLight(float3 normal,float3 positionWS)
{
    if(_CeylonCycleEnabled<.5)
        {half fallback=.48+.47*abs(dot(normal,normalize(float3(.38,.74,-.55))));return half3(fallback,fallback,fallback);}
    half lambert=.22h+.78h*abs(dot(normal,_CeylonLightDir.xyz));
    return _CeylonAmbient.rgb*1.08h+_CeylonDirectional.rgb*lambert*.85h+
        CeylonTorchLight(positionWS,normal)*.65h;
}
half3 CeylonWaterLight(half3 baseColor,float3 view,half ripple)
{
    if(_CeylonCycleEnabled<.5)return baseColor;
    half3 tint=lerp(half3(.085,.11,.19),half3(.93,.98,1.02),_CeylonDaylight);
    tint+=_CeylonDirectional.rgb*.10h;
    float3 n=normalize(float3(ripple*.09,1,ripple*.06));
    float glint=pow(saturate(dot(reflect(-view,n),_CeylonLightDir.xyz)),96);
    return baseColor*tint+_CeylonDirectional.rgb*glint*.24h;
}
#endif
