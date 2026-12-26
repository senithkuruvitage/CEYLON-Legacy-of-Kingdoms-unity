Shader "CEYLON/Sky/TropicalDay"
{
    Properties
    {
        _SunDirection ("Sun direction",Vector)=(.6,.7,-.2,0)
        _MoonDirection ("Moon direction",Vector)=(-.6,-.7,.2,0)
        _Daylight ("Daylight",Range(0,1))=1
        _Twilight ("Twilight",Range(0,1))=0
        _Night ("Night",Range(0,1))=0
        _Clock ("Sky rotation",Float)=.25
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _CeylonCloudCover,_CeylonWeather,_CeylonWind,_CeylonSkyFlash;
            CBUFFER_START(UnityPerMaterial)
            float4 _SunDirection,_MoonDirection;
            float _Daylight,_Twilight,_Night,_Clock;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings o;o.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                o.direction=input.positionOS.xyz;return o;
            }
            float Hash(float2 p)
            {
                p=frac(p*float2(.1031,.11369));p+=dot(p,p.yx+19.19);return frac(p.x*p.y);
            }
            float Noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }
            half3 Working(half3 c)
            {
                #if !defined(UNITY_COLORSPACE_GAMMA)
                return c*(c*(c*.305306011h+.682171111h)+.012522878h);
                #else
                return c;
                #endif
            }
            float Stars(float2 uv,float2 grid,float seed)
            {
                float2 g=uv*grid,cell=floor(g);
                // wrap longitude so no visible star seam
                cell.x=fmod(cell.x+grid.x,grid.x);
                float id=Hash(cell+seed);
                float2 center=.15+.7*float2(Hash(cell+seed+21),Hash(cell+seed+48));
                float rad=.045+.095*Hash(cell+seed+91);
                float aa=clamp(length(fwidth(g))*.4,.018,.13);
                float star=(1-smoothstep(rad,rad+aa,length(frac(g)-center)));
                return star*step(.88,id)*(.28+.72*pow(Hash(cell+seed+29),2));
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 d=normalize(input.direction);
                float h=saturate(d.y);
                float sunFacing=saturate(dot(d,normalize(_SunDirection.xyz)));
                float moonFacing=saturate(dot(d,normalize(_MoonDirection.xyz)));
                half3 daySky=Working(lerp(half3(.76,.86,.91),half3(.24,.51,.82),pow(h,.50)));
                half3 nightSky=Working(lerp(half3(.095,.13,.23),half3(.028,.045,.11),pow(h,.44)));
                half3 warm=Working(lerp(half3(.78,.39,.20),half3(.20,.27,.49),smoothstep(.01,.55,h)));
                float dusk=_Twilight*(.30+.70*pow(sunFacing,4));
                half3 color=lerp(nightSky,daySky,_Daylight);
                color=lerp(color,warm,dusk*.62);
                if(d.y>0)
                {
                    float2 drift=float2(_Time.y*.003,-_Time.y*.001);
                    float2 p=d.xz/max(d.y,.23)*3.0+drift;
                    float clouds=Noise(p)*.58+Noise(p*2.3)*.28+Noise(p*5.1)*.14;
                    float coverage=smoothstep(.46-.24*_CeylonCloudCover,.76-.20*_CeylonCloudCover,clouds)*smoothstep(.09,.28,h);
                    float highCloud=Noise(d.xz/max(d.y,.35)*8.0+drift*.45);
                    float veil=smoothstep(.60,.86,highCloud)*smoothstep(.12,.45,h)*(.12+.28*_CeylonCloudCover);
                    coverage=saturate(coverage+veil*(1-coverage));
                    // Sky gradient, faint stars and full-moon disc use the same worlds' directions.
                    float2 sphereUV=float2(frac(atan2(d.z,d.x)/6.2831853+.5+_Clock),
                        asin(clamp(d.y,-1,1))/3.14159265+.5);
                    float stars=Stars(sphereUV,float2(280,140),18)+.43*Stars(sphereUV,float2(420,210),93);
                    color+=stars*_Night*(1-coverage)*smoothstep(.04,.20,h)*half3(.52,.66,.95)*.75;
                    float moonDisc=smoothstep(.99994,.999975,moonFacing);
                    float3 m=normalize(_MoonDirection.xyz);
                    float3 right=normalize(cross(m,abs(m.y)>.98?float3(0,0,1):float3(0,1,0)));
                    float3 up=cross(right,m);
                    float2 localMoon=float2(dot(d,right),dot(d,up))/.0105;
                    float crater=Noise(localMoon*5.3)*.25+Noise(localMoon*12.1)*.10;
                    half3 moonColor=Working(half3(.90,.92,.97))*(1-crater);
                    color+=pow(moonFacing,230)*_Night*half3(.024,.036,.065);
                    color=lerp(color,moonColor,moonDisc*_Night*smoothstep(0,.06,m.y));
                    float sunDisc=smoothstep(.99988,.99996,sunFacing)*smoothstep(-.02,.05,_SunDirection.y);
                    color+=pow(sunFacing,80)*half3(.19,.10,.04)*(_Daylight+_Twilight*.35);
                    color=lerp(color,half3(1,.84,.59),sunDisc);
                    half3 cloudDay=Working(lerp(half3(.69,.75,.80),half3(.99,.98,.94),smoothstep(.54,.77,clouds)));
                    half3 cloudNight=Working(half3(.12,.16,.25))*(.70+.55*pow(moonFacing,10));
                    half3 cloudColor=lerp(cloudNight,cloudDay,_Daylight);
                    cloudColor=lerp(cloudColor,Working(half3(.75,.47,.34)),dusk*.46);
                    cloudColor=lerp(cloudColor,Working(half3(.27,.32,.37)),_CeylonWeather*.78);
                    color=lerp(color,cloudColor,coverage*.88);
                    color+=_CeylonSkyFlash*coverage*half3(.24,.29,.40);
                }
                else color=lerp(color,lerp(Working(half3(.06,.08,.13)),Working(half3(.44,.56,.59)),_Daylight),saturate(-d.y)*.8);
                return half4(saturate(color),1);
            }
            ENDHLSL
        }
    }
}
