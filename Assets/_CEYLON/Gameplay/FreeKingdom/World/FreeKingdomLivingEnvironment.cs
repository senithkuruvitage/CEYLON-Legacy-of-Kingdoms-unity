using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Ceylon.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Ceylon.Gameplay.FreeKingdom
{
    // Scene-local weather, rain, puddles and procedural environmental sound.
    // No downloaded sound recordings or music; all clips are synthesized effects.
    internal sealed class FreeKingdomLivingEnvironment : MonoBehaviour
    {
        private Camera view;
        private FreeKingdomRTSCamera rts;
        private FreeKingdomPlayerView player;
        private FreeKingdomWaterSystem water;
        private Terrain terrain;
        private FreeKingdomDayCycle dayCycle;
        private FreeKingdomGroundPaths paths;
        private ParticleSystem rain;
        private Material rainMaterial,puddleMaterial;
        private Mesh puddleMesh;
        private readonly List<Matrix4x4> puddles=new List<Matrix4x4>(18);
        private bool natural;
        private int stage;
        private float nextWeather=78,thunderClock=11,refresh,stepClock,birdClock=7,wetness;
        private Vector3 lastFocus,lastPlayer;
        private AudioSource rainSound,riverSound,thunderSound,birdSound,footSound;
        private AudioClip thunder,bird,step,splash;
        private AudioSource windSound,nightSound;
        private readonly List<AudioClip> clips=new List<AudioClip>();
        private readonly System.Random random=new System.Random(63841);
        internal float Coverage {get;private set;}
        internal float RainStrength {get;private set;}
        internal float Flash {get;private set;}
        internal float FogStrength {get;private set;}
        internal string WeatherName=>stage==0?"Clear":stage==1?"Cloudy":stage==2?"Rain":stage==3?"Thunderstorm":"Fog";
        internal void Initialize(Terrain ground,FreeKingdomWaterSystem wet,Camera camera,FreeKingdomRTSCamera controller,
            FreeKingdomPlayerView avatar,FreeKingdomSetup setup,FreeKingdomGroundPaths navigation)
        {
            terrain=ground;water=wet;view=camera;rts=controller;player=avatar;natural=setup.naturalEvents;paths=navigation;
            dayCycle=GetComponent<FreeKingdomDayCycle>();lastFocus=controller.FocusPoint;
            lastPlayer=player!=null?player.PlayerPosition:lastFocus;
            BuildRain();BuildPuddles();BuildSound();
            Shader.SetGlobalFloat("_CeylonWeather",0);Shader.SetGlobalFloat("_CeylonWetness",0);Shader.SetGlobalFloat("_CeylonWind",.2f);
        }
        private void BuildRain()
        {
            Shader shader=Resources.Load<Shader>("FreeKingdom/Sky/WeatherRain");
            if(shader==null||!shader.isSupported)return;
            rainMaterial=new Material(shader){name="Rain streaks"};
            var obj=new GameObject("Camera local rain");obj.transform.SetParent(transform,false);
            rain=obj.AddComponent<ParticleSystem>();rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=rain.main;main.loop=true;main.playOnAwake=false;main.startLifetime=1.45f;
            main.startSpeed=0;main.startSize=.055f;main.startColor=new Color(.65f,.79f,.88f,.42f);
            main.maxParticles=1250;main.simulationSpace=ParticleSystemSimulationSpace.World;
            var shape=rain.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(34,3,34);
            var velocity=rain.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
            velocity.x=new ParticleSystem.MinMaxCurve(1.2f);velocity.y=new ParticleSystem.MinMaxCurve(-20f);velocity.z=new ParticleSystem.MinMaxCurve(.7f);
            var emission=rain.emission;emission.rateOverTime=0;
            var render=obj.GetComponent<ParticleSystemRenderer>();
            render.sharedMaterial=rainMaterial;render.renderMode=ParticleSystemRenderMode.Stretch;
            render.velocityScale=.075f;render.lengthScale=5;render.shadowCastingMode=ShadowCastingMode.Off;
            rain.Play();
        }
        private void BuildPuddles()
        {
            var shader=Resources.Load<Shader>("FreeKingdom/Water/LandscapeFlow");
            if(shader==null||!shader.isSupported||!SystemInfo.supportsInstancing)return;
            // Puddles use a separate simple material; disabled in low quality.
            var simple=Resources.Load<Shader>("FreeKingdom/Sky/WeatherPuddle");
            if(simple==null||!simple.isSupported)return;
            puddleMaterial=new Material(simple){name="Rain puddles",enableInstancing=true};
            var v=new List<Vector3>{Vector3.zero};var t=new List<int>();var uv=new List<Vector2>{new Vector2(.5f,.5f)};
            for(int i=0;i<=24;i++)
            {
                float a=i*Mathf.PI*2/24;Vector3 p=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)*(1+.10f*Mathf.Sin(a*5)));
                v.Add(p);uv.Add(new Vector2(p.x*.5f+.5f,p.z*.5f+.5f));if(i>0)t.AddRange(new[]{0,i+1,i});
            }
            puddleMesh=new Mesh{name="Irregular puddle"};puddleMesh.SetVertices(v);puddleMesh.SetTriangles(t,0);
            puddleMesh.SetUVs(0,uv);puddleMesh.RecalculateNormals();puddleMesh.RecalculateBounds();
        }
        private void RefreshPuddles(Vector3 focus)
        {
            puddles.Clear();if(puddleMesh==null||wetness<.4f||Quality()==0)return;
            int gx=Mathf.RoundToInt(focus.x/5),gz=Mathf.RoundToInt(focus.z/5);
            Vector3 origin=terrain.transform.position,size=terrain.terrainData.size;
            for(int z=-7;z<=7&&puddles.Count<18;z++)for(int x=-7;x<=7&&puddles.Count<18;x++)
            {
                float px=(gx+x)*5,pz=(gz+z)*5;
                float hash=Mathf.Repeat(Mathf.Sin(px*12.9898f+pz*78.233f)*43758.54f,1);
                if(hash>.18f)continue;
                Vector3 p=new Vector3(px,0,pz);
                if(paths!=null&&!paths.Walkable(p))continue;
                float u=(px-origin.x)/size.x,v=(pz-origin.z)/size.z;
                if(u<0||v<0||u>1||v>1||terrain.terrainData.GetSteepness(u,v)>3.2f||water!=null&&water.IsWaterAt(p))continue;
                p.y=origin.y+terrain.SampleHeight(p)+.055f;
                Vector3 normal=terrain.terrainData.GetInterpolatedNormal(u,v);
                puddles.Add(Matrix4x4.TRS(p,Quaternion.FromToRotation(Vector3.up,normal),new Vector3(1.7f+hash*3,1,.85f+hash*5)));
            }
        }
        private static int Quality()=>SettingsManager.Instance==null?0:(int)SettingsManager.Instance.Settings.graphicsPreset;
        private static float Ambience()=>SettingsManager.Instance==null?.7f:SettingsManager.Instance.Settings.ambienceVolume;
        private static float Effects()=>SettingsManager.Instance==null?.8f:SettingsManager.Instance.Settings.effectsVolume;
        private AudioSource Source(string label,bool loop,bool spatial)
        {
            var go=new GameObject(label);go.transform.SetParent(transform,false);
            var s=go.AddComponent<AudioSource>();s.playOnAwake=false;s.loop=loop;s.spatialBlend=spatial?1:0;
            s.rolloffMode=AudioRolloffMode.Linear;s.minDistance=4;s.maxDistance=85;s.dopplerLevel=0;s.volume=0;return s;
        }
        private AudioClip Clip(string name,float seconds,int kind)
        {
            const int rate=22050;int n=Mathf.CeilToInt(seconds*rate);
            float[] a=new float[n];float low=0,slow=0;var rng=new System.Random(1427+kind*113);
            for(int i=0;i<n;i++)
            {
                float t=i/(float)rate,f=(float)(rng.NextDouble()*2-1);
                low+=.12f*(f-low);slow+=.009f*(f-slow);
                float env=Mathf.Clamp01(Mathf.Min(t,seconds-t)*18);
                float sample=0;
                if(kind==0)sample=(f*.48f+low*.52f)*(.75f+.25f*Mathf.Sin(t*3.1f));
                else if(kind==1)sample=(low*.85f+slow*.8f)*(1+.16f*Mathf.Sin(t*4.3f));
                else if(kind==2)sample=(slow*1.7f+low*.38f)*Mathf.Exp(-t*1.55f)*(1+.25f*Mathf.Sin(t*22));
                else if(kind==3)
                {
                    float phase=t*2*Mathf.PI*(1600f+500f*Mathf.Sin(t*12));
                    sample=Mathf.Sin(phase)*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*25)),2)*.22f;
                }
                else if(kind==4)sample=(low*.73f+f*.18f)*Mathf.Exp(-t*18);
                else if(kind==5)sample=(f*.25f+low*.7f)*Mathf.Exp(-t*10);
                else if(kind==6)sample=(slow*1.8f+low*.32f)*(.65f+.35f*Mathf.Sin(t*1.7f));
                else sample=Mathf.Sin(t*2*Mathf.PI*3100f)*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*17f)),8)*(.12f+.08f*Mathf.Sin(t*2.1f));
                a[i]=Mathf.Clamp(sample*env*.67f,-.92f,.92f);
            }
            AudioClip clip=AudioClip.Create(name,n,1,rate,false);clip.SetData(a,0);clips.Add(clip);return clip;
        }
        private void BuildSound()
        {
            rainSound=Source("Rain ambience",true,false);rainSound.clip=Clip("Rain noise loop",5,0);rainSound.Play();
            riverSound=Source("Water and current ambience",true,true);riverSound.clip=Clip("Flowing water noise loop",5,1);riverSound.Play();
            thunderSound=Source("Distant thunder",false,false);thunder=Clip("Thunder rumble",3.7f,2);
            birdSound=Source("Forest birds",false,true);bird=Clip("Synthesized forest call",.75f,3);
            windSound=Source("Forest wind",true,false);windSound.clip=Clip("Wind ambience",8,6);windSound.Play();
            nightSound=Source("Night insects",true,false);nightSound.clip=Clip("Night insects ambience",7,7);nightSound.Play();
            footSound=Source("Foot and swimming splashes",false,false);step=Clip("Ground footstep",.26f,4);splash=Clip("Swimming splash",.43f,5);
        }
        private void Update()
        {
            if(view==null||rts==null||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)
            {
                if(rain!=null&&rain.isPlaying)rain.Pause();
                if(rainSound!=null){rainSound.volume=0;riverSound.volume=0;}
                if(windSound!=null)windSound.volume=0;
                if(nightSound!=null)nightSound.volume=0;
                if(birdSound!=null)birdSound.Stop();
                if(thunderSound!=null)thunderSound.Stop();
                if(footSound!=null)footSound.Stop();
                return;
            }
            if(rain!=null&&rain.isPaused)rain.Play();
            float dt=Mathf.Min(Time.deltaTime,.10f);
            if(natural)
            {
                nextWeather-=dt;
                bool cycle=false;
#if ENABLE_INPUT_SYSTEM
                cycle=Keyboard.current!=null&&Keyboard.current.f9Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                cycle=Input.GetKeyDown(KeyCode.F9);
#endif
                if(nextWeather<=0||cycle){stage=(stage+1)%5;nextWeather=stage==0?110:stage==1?58:stage==2?94:stage==3?48:65;dayCycle?.RefreshLighting();}
            }
            else stage=0;
            float blend=1-Mathf.Exp(-dt*.22f);
            Coverage=Mathf.Lerp(Coverage,stage==0?.06f:stage==1?.53f:stage==2?.81f:stage==3?.98f:.65f,blend);
            RainStrength=Mathf.Lerp(RainStrength,stage<2||stage==4?0:stage==2?.66f:1,blend);
            FogStrength=Mathf.Lerp(FogStrength,stage==4?1f:0f,blend);
            wetness=Mathf.MoveTowards(wetness,RainStrength,dt*(RainStrength>wetness?.045f:.012f));
            Flash=Mathf.MoveTowards(Flash,0,dt*4);
            thunderClock-=dt;
            if(stage==3&&thunderClock<=0)
            {
                thunderClock=8+(float)random.NextDouble()*15;Flash=1;
                thunderSound.volume=Ambience()*.43f;thunderSound.PlayOneShot(thunder);dayCycle?.RefreshLighting();
            }
            Shader.SetGlobalFloat("_CeylonWeather",RainStrength);
            Shader.SetGlobalFloat("_CeylonWetness",wetness);
            Shader.SetGlobalFloat("_CeylonWind",.24f+.8f*Coverage);
            Shader.SetGlobalFloat("_CeylonCloudCover",Coverage);
            Shader.SetGlobalFloat("_CeylonSkyFlash",Flash);
            bool below=player!=null&&player.IsUnderwater;
            Vector3 focus=player!=null&&player.IsExploring?player.PlayerPosition:rts.FocusPoint;
            if(rain!=null)
            {
                rain.transform.position=view.transform.position+view.transform.forward*5+Vector3.up*16;
                var emission=rain.emission;emission.rateOverTime=below?0:RainStrength*(Quality()==0?320:720);
                var velocity=rain.velocityOverLifetime;
                velocity.x=new ParticleSystem.MinMaxCurve(1.2f+Coverage*2.8f);
                velocity.z=new ParticleSystem.MinMaxCurve(.7f+Coverage*1.4f);
            }
            rainSound.volume=(below?.05f:.38f)*RainStrength*Ambience();
            float daylight=Mathf.Clamp01(Shader.GetGlobalFloat("_CeylonDaylight"));
            float audioBlend=1-Mathf.Exp(-dt*2f);
            if(windSound!=null)windSound.volume=Mathf.Lerp(windSound.volume,Ambience()*(below?.015f:.08f+.18f*Coverage),audioBlend);
            if(nightSound!=null)nightSound.volume=Mathf.Lerp(nightSound.volume,below?0:Ambience()*.22f*(1-daylight)*(1-RainStrength),audioBlend);
            refresh-=dt;
            if(refresh<=0)
            {
                refresh=1.2f;
                if(water!=null&&water.NearestWater(view.transform.position,out Vector3 place))
                {
                    riverSound.transform.position=place;riverSound.volume=(below?.55f:.65f)*Ambience();
                }
                else riverSound.volume=0;
                RefreshPuddles(focus);lastFocus=focus;
            }
            birdClock-=dt;
            if(birdClock<=0)
            {
                birdClock=4+(float)random.NextDouble()*9;
                if(RainStrength<.35f&&!below&&Shader.GetGlobalFloat("_CeylonDaylight")>.25f)
                {
                    birdSound.transform.position=focus+new Vector3(12,7,11);
                    birdSound.volume=Ambience()*.27f;birdSound.pitch=.8f+(float)random.NextDouble()*.33f;birdSound.PlayOneShot(bird);
                }
            }
            if(player!=null&&player.HasAvatar)
            {
                Vector3 p=player.PlayerPosition,delta=p-lastPlayer;delta.y=0;lastPlayer=p;
                if(player.IsExploring&&delta.magnitude>.025f&&delta.magnitude<.9f)
                {
                    stepClock-=dt;
                    if(stepClock<=0)
                    {
                        stepClock=player.IsSwimming?.65f:delta.magnitude/Mathf.Max(dt,.0001f)>3.6f?.31f:.49f;
                        footSound.volume=Effects()*(below?.14f:.34f);footSound.pitch=.9f+(float)random.NextDouble()*.18f;
                        footSound.PlayOneShot(player.IsSwimming?splash:step);
                    }
                }
            }
        }
        private void LateUpdate()
        {
            if(puddleMesh==null||puddleMaterial==null||puddles.Count==0||wetness<.4f)return;
            var rp=new RenderParams(puddleMaterial){camera=view,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
            Graphics.RenderMeshInstanced(rp,puddleMesh,0,puddles,puddles.Count,0);
        }
        private void OnDestroy()
        {
            Shader.SetGlobalFloat("_CeylonWeather",0);Shader.SetGlobalFloat("_CeylonWetness",0);
            Shader.SetGlobalFloat("_CeylonWind",0);Shader.SetGlobalFloat("_CeylonCloudCover",0);
            Shader.SetGlobalFloat("_CeylonSkyFlash",0);
            foreach(var clip in clips)if(clip!=null)Destroy(clip);
            if(rainMaterial!=null)Destroy(rainMaterial);if(puddleMesh!=null)Destroy(puddleMesh);if(puddleMaterial!=null)Destroy(puddleMaterial);
        }
    }
}
