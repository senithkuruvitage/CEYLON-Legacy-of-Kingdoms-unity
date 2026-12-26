using System;
using System.Collections.Generic;
using Ceylon.Core;
using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Ceylon.Gameplay.FreeKingdom
{
    // One world-owned clock, shared by RTS and first-person camera modes.
    [DisallowMultipleComponent]
    internal sealed class FreeKingdomDayCycle : MonoBehaviour
    {
        private const float RealSecondsPerDay=720f; // 12 real minutes per simulated day
        private const int LightBudget=6;
        private const float TorchRange=7.5f;
        private Terrain terrain;
        private FreeKingdomWaterSystem water;
        private Light directional;
        private Camera worldCamera;
        private FreeKingdomRTSCamera rts;
        private FreeKingdomTropicalSky sky;
        private FreeKingdomGameplayHud hud;
        private float hour=6f, refresh,lightingRefresh,torchBlend;
        private int day=1,previousMinute=-1;
        private Color oldAmbient;
        private AmbientMode oldAmbientMode;
        private Light oldSun;
        private bool oldFog;
        private FogMode oldFogMode;
        private Color oldFogColor;
        private float oldFogDensity,oldFogStart,oldFogEnd;
        private bool initialized,immersive;
        private FreeKingdomLivingEnvironment weather;
        private Material fixtureMaterial, flameMaterial;
        private Mesh fixtureMesh,flameMesh;
        private readonly Light[] lightPool=new Light[LightBudget];
        private readonly Vector4[] torchPositions=new Vector4[LightBudget];
        private readonly Torch[] nearest=new Torch[LightBudget];
        private readonly float[] nearestDistances=new float[LightBudget];
        private readonly List<Torch> torches=new List<Torch>();
        private sealed class Torch
        {
            public GameObject Root,Flame;
            public Transform Owner;
            public Vector3 FlamePoint;
            public float Phase;
        }
        internal void Initialize(Terrain ground,FreeKingdomWaterSystem waterSystem,Light sun,Camera camera,
            FreeKingdomRTSCamera controller,FreeKingdomTropicalSky tropicalSky,Color previousAmbient,AmbientMode previousMode,Light previousSun)
        {
            terrain=ground;water=waterSystem;immersive=GetComponent<FreeKingdomSriLankanLandscape>()!=null;directional=sun;worldCamera=camera;rts=controller;sky=tropicalSky;
            oldAmbient=previousAmbient;oldAmbientMode=previousMode;oldSun=previousSun;
            oldFog=RenderSettings.fog;oldFogMode=RenderSettings.fogMode;oldFogColor=RenderSettings.fogColor;
            oldFogDensity=RenderSettings.fogDensity;oldFogStart=RenderSettings.fogStartDistance;oldFogEnd=RenderSettings.fogEndDistance;
            var fixtureShader=Resources.Load<Shader>("FreeKingdom/Settlement/SettlementPrototype");
            var flameShader=Resources.Load<Shader>("FreeKingdom/Sky/TorchFlame");
            if(fixtureShader!=null&&flameShader!=null&&fixtureShader.isSupported&&flameShader.isSupported)
            {
                fixtureMaterial=new Material(fixtureShader){name="CEYLON hand-built torch"};
                flameMaterial=new Material(flameShader){name="CEYLON firelight"};
                fixtureMesh=FreeKingdomTorchMeshes.Fixture();
                flameMesh=FreeKingdomTorchMeshes.Flame();
            }
            for(int i=0;i<LightBudget;i++)
            {
                var go=new GameObject("Night torch light "+(i+1));go.transform.SetParent(transform,false);
                var lamp=go.AddComponent<Light>();lamp.type=LightType.Point;
                lamp.color=new Color(1f,.48f,.16f);lamp.range=TorchRange;
                lamp.shadows=LightShadows.None;lamp.enabled=false;lightPool[i]=lamp;
            }
            initialized=true;ApplyLighting();
            Shader.SetGlobalVectorArray("_CeylonTorchPositions",torchPositions);
        }
        internal void BindHud(FreeKingdomGameplayHud value){hud=value;previousMinute=-1;UpdateClock();}
        internal void UnbindHud(FreeKingdomGameplayHud value){if(hud==value)hud=null;}
        internal void RegisterBuilding(Transform building,Vector2 size,bool monument=false,bool field=false)
        {
            if(!initialized||building==null||fixtureMesh==null)return;
            foreach(Torch item in torches)if(item.Owner==building)return;
            // Avoid placing a pole across the actual doorway/steps. Monument torches
            // frame the avenue; smaller huts use two sides of the entrance.
            float x=Mathf.Max(.65f,size.x*(monument?.30f:field?.45f:.39f));
            float z=-size.y*.5f-.50f;
            for(int sign=-1;sign<=1;sign+=2)
                AddTorch(building,new Vector3(sign*x,0,z),monument?1.14f:1f);
            if(monument)
                for(int sign=-1;sign<=1;sign+=2)
                    AddTorch(building,new Vector3(sign*(size.x*.5f+.40f),0,size.y*.20f),1.14f);
        }
        private void AddTorch(Transform owner,Vector3 offset,float scale)
        {
            Vector3 point=owner.TransformPoint(offset);
            Vector3 origin=terrain.transform.position,size=terrain.terrainData.size;
            if(point.x<origin.x+.5f||point.z<origin.z+.5f||point.x>origin.x+size.x-.5f||point.z>origin.z+size.z-.5f)return;
            if(water!=null&&water.IsWaterAt(point))return;
            point.y=origin.y+terrain.SampleHeight(point);
            // Snap to the graded foundation, without accidentally mounting the torch on a roof.
            Physics.SyncTransforms();
            var hits=Physics.RaycastAll(new Vector3(point.x,Mathf.Max(point.y,owner.position.y)+3f,point.z),Vector3.down,8f);
            foreach(var hit in hits)
                if(hit.collider!=null&&hit.collider is MeshCollider&&
                    hit.collider.transform.IsChildOf(owner)&&hit.point.y<=owner.position.y+.18f)
                    point.y=Mathf.Max(point.y,hit.point.y);
            var fixture=new GameObject("Timber oil torch");fixture.transform.SetParent(owner,true);
            fixture.transform.SetPositionAndRotation(point,Quaternion.identity);
            fixture.transform.localScale=Vector3.one*scale;
            fixture.AddComponent<MeshFilter>().sharedMesh=fixtureMesh;
            var renderer=fixture.AddComponent<MeshRenderer>();renderer.sharedMaterial=fixtureMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            var flame=new GameObject("Flame");flame.transform.SetParent(fixture.transform,false);
            flame.transform.localPosition=Vector3.up*1.47f;
            flame.AddComponent<MeshFilter>().sharedMesh=flameMesh;
            var fireRenderer=flame.AddComponent<MeshRenderer>();fireRenderer.sharedMaterial=flameMaterial;
            fireRenderer.shadowCastingMode=ShadowCastingMode.Off;fireRenderer.receiveShadows=false;
            flame.SetActive(false);
            torches.Add(new Torch{Root=fixture,Flame=flame,Owner=owner,
                FlamePoint=flame.transform.position+Vector3.up*.20f,Phase=Mathf.Repeat(point.x*.77f+point.z*.37f,6.28f)});
            refresh=0;
        }
        private void Update()
        {
            if(!initialized||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return;
            float dt=Time.deltaTime;
            hour+=dt*24f/RealSecondsPerDay;
#if UNITY_EDITOR
            // Simple Play-mode verification shortcut, not available in shipped builds.
#if ENABLE_INPUT_SYSTEM
            if(Keyboard.current!=null&&Keyboard.current.f8Key.wasPressedThisFrame){hour+=3f;lightingRefresh=0;refresh=0;}
#elif ENABLE_LEGACY_INPUT_MANAGER
            if(Input.GetKeyDown(KeyCode.F8)){hour+=3f;lightingRefresh=0;refresh=0;}
#endif
#endif
            while(hour>=24){hour-=24;day++;}
            lightingRefresh-=dt;if(lightingRefresh<=0){lightingRefresh=.10f;ApplyLighting();}
            UpdateClock();
            refresh-=dt;if(refresh<=0){refresh=.22f;ChooseLights();}
            UpdateFlameLights();
        }
        private static Vector3 Working(Color authored)
        {
            if(QualitySettings.activeColorSpace==ColorSpace.Linear)authored=authored.linear;
            return new Vector3(authored.r,authored.g,authored.b);
        }
        internal void RefreshLighting(){if(initialized)ApplyLighting();}
        private void ApplyLighting()
        {
            float orbit=(hour-6f)*Mathf.PI/12f;
            Vector3 sunDir=new Vector3(Mathf.Cos(orbit),Mathf.Sin(orbit),-.20f).normalized;
            Vector3 moonDir=-sunDir;
            float altitude=sunDir.y;
            float daylight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.10f,.24f,altitude));
            float twilight=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.025f,.47f,Mathf.Abs(altitude))));
            float night=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.21f,.035f,altitude));
            torchBlend=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.11f,.065f,altitude));
            float sunPower=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.025f,.55f,altitude))*1.08f;
            float moonPower=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.015f,.50f,-altitude))*.15f;
            bool useSun=altitude>=0;
            Vector3 lightDir=useSun?sunDir:moonDir;
            Color direct=useSun?Color.Lerp(new Color(1f,.48f,.22f),new Color(1f,.96f,.86f),Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.65f,altitude))):new Color(.51f,.68f,1f);
            float intensity=useSun?sunPower:moonPower;
            if(weather==null)weather=GetComponent<FreeKingdomLivingEnvironment>();
            float clouds=weather!=null?weather.Coverage:0;
            float storm=weather!=null?weather.RainStrength:0;
            float flash=weather!=null?weather.Flash:0;
            intensity=intensity*(1-clouds*.52f)+flash*1.65f;
            if(immersive&&useSun)intensity*=1.12f;
            directional.transform.rotation=Quaternion.LookRotation(-lightDir,Vector3.up);
            directional.color=direct;directional.intensity=intensity;
            directional.shadows=useSun&&altitude>.055f&&QualitySettings.shadows!=ShadowQuality.Disable?LightShadows.Hard:LightShadows.None;
            directional.shadowStrength=Mathf.Lerp(.36f,.76f,daylight);
            // Keep Low cheap; the pipeline's own graphics preset controls shadow distance.
            if(directional.shadows!=LightShadows.None&&SettingsManager.Instance!=null&&
               (int)SettingsManager.Instance.Settings.graphicsPreset>=2)directional.shadows=LightShadows.Soft;
            Color ambient=Color.Lerp(new Color(.11f,.15f,.24f),new Color(.52f,.56f,.57f),daylight);
            ambient=Color.Lerp(ambient,new Color(.43f,.30f,.23f),twilight*.35f);
            if(immersive)ambient=Color.Lerp(ambient,new Color(.46f,.54f,.58f),daylight*.40f);
            ambient=Color.Lerp(ambient,new Color(.29f,.35f,.37f),clouds*daylight*.46f);
            ambient+=new Color(.30f,.35f,.39f)*flash;
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=ambient;
            RenderSettings.sun=directional;
            // Match the day/night sky horizon. Exponential-squared haze leaves the village
            // crisp at close range while separating the distant landscape into layers.
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            Color horizon=Color.Lerp(new Color(.095f,.13f,.23f),new Color(.76f,.86f,.91f),daylight);
            RenderSettings.fogColor=Color.Lerp(horizon,new Color(.72f,.48f,.30f),twilight*.28f);
            RenderSettings.fogDensity=immersive?Mathf.Lerp(.00165f,.00070f,daylight)+twilight*.00055f:
                Mathf.Lerp(.0018f,.00135f,daylight)+twilight*.0011f;
            RenderSettings.fogDensity+=storm*.0028f+clouds*.00032f+(weather!=null?weather.FogStrength*.012f:0f);
            RenderSettings.fogColor=Color.Lerp(RenderSettings.fogColor,new Color(.40f,.47f,.50f),storm*daylight*.58f);
            Vector3 av=Working(ambient),dc=Working(direct)*intensity;
            Shader.SetGlobalFloat("_CeylonCycleEnabled",1);
            Shader.SetGlobalVector("_CeylonAmbient",new Vector4(av.x,av.y,av.z,1));
            Shader.SetGlobalVector("_CeylonDirectional",new Vector4(dc.x,dc.y,dc.z,1));
            Shader.SetGlobalVector("_CeylonLightDir",new Vector4(lightDir.x,lightDir.y,lightDir.z,0));
            Shader.SetGlobalFloat("_CeylonDaylight",daylight);
            Shader.SetGlobalFloat("_CeylonTorchStrength",torchBlend);
            sky?.SetCycle(sunDir,moonDir,daylight,twilight,night,hour/24f);
            if(worldCamera!=null)worldCamera.backgroundColor=Color.Lerp(new Color(.05f,.08f,.16f),new Color(.56f,.70f,.76f),daylight);
        }
        private void UpdateClock()
        {
            int minute=Mathf.FloorToInt(hour*60);
            if(minute==previousMinute)return;
            previousMinute=minute;
            int phase=hour<5||hour>=19?3:hour<11?0:hour<16?1:2;
            hud?.SetWorldTime(day,minute,phase);
            if(weather!=null)hud?.SetWeather(weather.WeatherName);
        }
        private void ChooseLights()
        {
            Vector3 focus=rts!=null?rts.FocusPoint:worldCamera.transform.position;
            for(int i=0;i<LightBudget;i++){nearest[i]=null;nearestDistances[i]=float.MaxValue;}
            for(int i=torches.Count-1;i>=0;i--)
            {
                var t=torches[i];
                if(t.Root==null||t.Owner==null){torches.RemoveAt(i);continue;}
                float distance=(t.FlamePoint-focus).sqrMagnitude;
                // Keep distant visible flame effects cheap; only the nearest six can emit local light.
                bool visible=torchBlend>.025f&&distance<210f*210f;
                if(t.Flame.activeSelf!=visible)t.Flame.SetActive(visible);
                if(!visible)continue;
                for(int n=0;n<LightBudget;n++)
                {
                    if(distance>=nearestDistances[n])continue;
                    for(int k=LightBudget-1;k>n;k--){nearest[k]=nearest[k-1];nearestDistances[k]=nearestDistances[k-1];}
                    nearest[n]=t;nearestDistances[n]=distance;break;
                }
            }
        }
        private void UpdateFlameLights()
        {
            for(int i=0;i<LightBudget;i++)
            {
                var t=nearest[i];var lamp=lightPool[i];
                if(t==null||t.Root==null||torchBlend<.025f)
                {
                    lamp.enabled=false;torchPositions[i]=Vector4.zero;continue;
                }
                float flicker=.85f+.12f*Mathf.Sin(Time.time*9.7f+t.Phase)+.055f*Mathf.Sin(Time.time*19.3f+t.Phase*1.8f);
                float strength=Mathf.Max(0,torchBlend*flicker);
                lamp.enabled=true;lamp.transform.position=t.FlamePoint;lamp.intensity=2.6f*strength;
                torchPositions[i]=new Vector4(t.FlamePoint.x,t.FlamePoint.y,t.FlamePoint.z,strength);
            }
            Shader.SetGlobalVectorArray("_CeylonTorchPositions",torchPositions);
        }
        private void OnDestroy()
        {
            if(!initialized)return;
            Shader.SetGlobalFloat("_CeylonCycleEnabled",0);
            Shader.SetGlobalFloat("_CeylonTorchStrength",0);
            for(int i=0;i<LightBudget;i++)torchPositions[i]=Vector4.zero;
            Shader.SetGlobalVectorArray("_CeylonTorchPositions",torchPositions);
            RenderSettings.ambientMode=oldAmbientMode;RenderSettings.ambientLight=oldAmbient;RenderSettings.sun=oldSun;
            RenderSettings.fog=oldFog;RenderSettings.fogMode=oldFogMode;RenderSettings.fogColor=oldFogColor;
            RenderSettings.fogDensity=oldFogDensity;RenderSettings.fogStartDistance=oldFogStart;RenderSettings.fogEndDistance=oldFogEnd;
            if(fixtureMaterial!=null)Destroy(fixtureMaterial);if(flameMaterial!=null)Destroy(flameMaterial);
            if(fixtureMesh!=null)Destroy(fixtureMesh);if(flameMesh!=null)Destroy(flameMesh);
        }
    }
}
