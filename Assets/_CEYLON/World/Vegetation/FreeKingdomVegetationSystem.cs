using System;
using System.Collections.Generic;
using Ceylon.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Deterministic, camera-local landscape dressing. No per-plant GameObjects or colliders.
    [DisallowMultipleComponent]
    public sealed class FreeKingdomVegetationSystem : MonoBehaviour
    {
        [Serializable] private sealed class Metadata
        {
            public int version,resolution,sizeMeters,cellSizeMeters;
            public string civilization,spawnId,mapSize,rowOrder,columnOrder,landCoverEncoding;
        }
        private const float Grid=11.5f;
        private const int Batch=256;
        private const int Grass=8,Fern=9,Rock=10,Reed=11;
        private readonly Mesh[] meshes=new Mesh[12];
        private readonly List<Matrix4x4>[] instances=new List<Matrix4x4>[12];
        private Material material;
        private FreeKingdomMilitarySystem military;
        private FreeKingdomConstructionController construction;
        private FreeKingdomResourceField resources;
        private FreeKingdomVegetationContactShadows contactShadows;
        private Camera view;
        private FreeKingdomRTSCamera controller;
        private Terrain terrain;
        private FreeKingdomSriLankanLandscape landscape;
        private FreeKingdomWaterSystem water;
        private byte[] cover;
        private int cells, count, treeCap, detailCap, lastSites=-1,lastResources=-1;
        private int quality=-1;
        private Vector3 start,origin,lastFocus,lastShadowDirection;
        private float size,lastViewDistance,nextRefresh,nextShadow;
        public int VisibleInstances=>count;

        public void Initialize(Terrain t,FreeKingdomWaterSystem w,FreeKingdomSetup setup,
            Vector3 startPosition,FreeKingdomRTSCamera cameraController,bool geographic=true)
        {
            terrain=t;water=w;start=startPosition;controller=cameraController;
            landscape=GetComponent<FreeKingdomSriLankanLandscape>();
            military=GetComponent<FreeKingdomMilitarySystem>();
            construction=GetComponent<FreeKingdomConstructionController>();
            resources=GetComponent<FreeKingdomResourceField>();
            view=controller.GetComponent<Camera>();
            origin=terrain.transform.position;size=terrain.terrainData.size.x;
            if(!SystemInfo.supportsInstancing)
            {
                Debug.LogWarning("[CEYLON] GPU instancing unavailable; landscape decoration disabled.");
                enabled=false;return;
            }
            if(geographic)
            {
                string map=setup.mapSize==0?"small":setup.mapSize==1?"medium":"large";
                string prefix="FreeKingdom/Geography/sri_lanka/"+map;
                var raw=Resources.Load<TextAsset>(prefix+"_landcover");
                var meta=Resources.Load<TextAsset>(prefix+"_landcover_meta");
                if(raw==null||meta==null)
                    throw new InvalidOperationException("Missing geographic land-cover data.");
                try
                {
                    var m=JsonUtility.FromJson<Metadata>(meta.text);
                    if(m==null||m.version!=1||m.civilization!=setup.civilization||m.spawnId!=setup.spawnId||
                       m.mapSize!=map||m.sizeMeters!=Mathf.RoundToInt(size)||
                       m.resolution!=m.sizeMeters/10||m.resolution<200||m.resolution>800||
                       m.cellSizeMeters!=10||m.rowOrder!="south-to-north"||m.columnOrder!="west-to-east"||
                       m.landCoverEncoding!="uint8-esa-class")
                        throw new InvalidOperationException("Vegetation metadata mismatch.");
                    cells=m.resolution;cover=raw.bytes;
                    if(cover.Length!=cells*cells)throw new InvalidOperationException("Invalid land-cover byte length.");
                }
                finally {Resources.UnloadAsset(raw);Resources.UnloadAsset(meta);}
            }
            Shader shader=Resources.Load<Shader>("FreeKingdom/Vegetation/TropicalVegetation");
            if(shader==null||!shader.isSupported)
            {
                Debug.LogWarning("[CEYLON] Landscape shader unavailable; decoration disabled.");
                enabled=false;return;
            }
            material=new Material(shader){name="CEYLON Natural Landscape",enableInstancing=true};
            for(int i=0;i<meshes.Length;i++)
            {
                instances[i]=new List<Matrix4x4>(256);
                meshes[i]=FreeKingdomVegetationMeshes.Create(i>=8?i-4:i%4,i>=4&&i<8);
            }
            contactShadows=new FreeKingdomVegetationContactShadows(transform,terrain,water);
            Refresh();
            Debug.Log($"[CEYLON] Natural landscape ready: trees {count}, grass {instances[Grass].Count}, ferns {instances[Fern].Count}, stones {instances[Rock].Count}, reeds {instances[Reed].Count}.");
        }

        private static int CurrentQuality()
        {
            var settings=SettingsManager.Instance;
            return settings==null?0:Mathf.Clamp((int)settings.Settings.graphicsPreset,0,3);
        }
        private static float Hash(int x,int z,uint salt)
        {
            unchecked
            {
                uint h=(uint)x*374761393u+(uint)z*668265263u+salt;
                h=(h^(h>>13))*1274126177u;
                return (h^(h>>16))/4294967295f;
            }
        }
        private byte Land(float x,float z)
        {
            if(landscape!=null)return landscape.LandCover(x+origin.x,z+origin.z);
            if(cover==null)
                return Mathf.PerlinNoise(x*.013f+13.4f,z*.013f+2.7f)>.52f?(byte)10:(byte)30;
            int cx=Mathf.Clamp((int)(x/size*cells),0,cells-1),cz=Mathf.Clamp((int)(z/size*cells),0,cells-1);
            return cover[cz*cells+cx];
        }
        private bool Occupied(Vector3 p,float pad)
        {
            if(landscape!=null&&landscape.CaveReserve(p))return true;
            Vector3 fromHome=p-start;fromHome.y=0;
            if(fromHome.sqrMagnitude<(8f+pad)*(8f+pad))return true;
            if(military!=null&&military.IsCampClearing(p))return true;
            if(construction!=null)
                foreach(var site in construction.Sites)
                {
                    if(site==null)continue;
                    Vector3 d=site.transform.InverseTransformPoint(p);
                    if(Mathf.Abs(d.x)<site.Size.x*.5f+pad&&Mathf.Abs(d.z)<site.Size.y*.5f+pad)return true;
                }
            if(resources!=null)
                foreach(var n in resources.Nodes)
                {
                    if(n==null)continue;
                    Vector3 d=p-n.transform.position;d.y=0;
                    float radius=n.FootprintRadius+pad+(n.Kind==FreeKingdomResource.Wood?1.5f:.3f);
                    if(d.sqrMagnitude<radius*radius)return true;
                }
            return false;
        }
        private void Refresh()
        {
            foreach(var list in instances)list.Clear();
            count=0;
            quality=CurrentQuality();
            treeCap=quality==0?700:quality==1?1100:quality==2?1600:2000;
            detailCap=quality==0?460:quality==1?900:quality==2?1500:2100;
            Vector3 focus=controller.FocusPoint;
            float distance=Vector3.Distance(view.transform.position,focus);
            float radius=Mathf.Clamp(190f+distance*.52f,quality==0?240f:300f,quality==0?520f:820f);
            float near=distance>280f?0:Mathf.Clamp(45f+distance*.40f,45f,quality==0?65f:110f);
            int gx=Mathf.FloorToInt((focus.x-origin.x)/Grid),gz=Mathf.FloorToInt((focus.z-origin.z)/Grid);
            int maxRing=Mathf.CeilToInt(radius/Grid);
            for(int ring=0;ring<=maxRing&&count<treeCap;ring++)
            {
                if(ring==0){TryPlant(gx,gz,focus,radius,near);continue;}
                for(int x=-ring;x<=ring&&count<treeCap;x++)
                {
                    TryPlant(gx+x,gz-ring,focus,radius,near);
                    if(count<treeCap)TryPlant(gx+x,gz+ring,focus,radius,near);
                }
                for(int z=-ring+1;z<ring&&count<treeCap;z++)
                {
                    TryPlant(gx-ring,gz+z,focus,radius,near);
                    if(count<treeCap)TryPlant(gx+ring,gz+z,focus,radius,near);
                }
            }
            RefreshUnderstory(focus,distance);
            contactShadows?.Rebuild(instances);
            lastFocus=focus;lastViewDistance=distance;nextRefresh=Time.unscaledTime+.45f;
            lastSites=construction==null?0:construction.Sites.Count;
            lastResources=resources==null?0:resources.Nodes.Count;
            lastShadowDirection=RenderSettings.sun!=null?RenderSettings.sun.transform.forward:Vector3.zero;
            nextShadow=Time.unscaledTime+2f;
        }
        private void TryPlant(int gx,int gz,Vector3 focus,float radius,float near)
        {
            float lx=(gx+.15f+.7f*Hash(gx,gz,17))*Grid;
            float lz=(gz+.15f+.7f*Hash(gx,gz,29))*Grid;
            if(lx<0||lz<0||lx>=size||lz>=size)return;
            float dx=origin.x+lx-focus.x,dz=origin.z+lz-focus.z;
            float distanceSq=dx*dx+dz*dz;
            if(distanceSq>radius*radius)return;
            bool distant=distanceSq>near*near||near==0;
            // Stable positions across both LODs; no tree disappears merely on crossing the near radius.
            float roll=Hash(gx,gz,53);
            float grove=Mathf.PerlinNoise(lx*.018f+41f,lz*.018f+73f);
            byte land=Land(lx,lz);
            int type;
            if(land==10)
            {
                if(roll>Mathf.Lerp(.35f,landscape!=null?.88f:.65f,grove))return;
                float species=Hash(gx,gz,67);
                type=species<Mathf.Lerp(.58f,.88f,grove)?0:species<.94f?1:2;
            }
            else if(land==20||(land==30&&roll<.035f))
            {
                if(land==20&&roll>.26f)return;
                type=3;
            }
            else return;
            Vector3 pos=origin+new Vector3(lx,0,lz);
            Vector3 d=pos-start;d.y=0;
            // Keep the existing starter resource clearing; undergrowth dresses its edges.
            if(d.sqrMagnitude<59f*59f||Occupied(pos,type==3?1.6f:4.2f))return;
            if(water!=null&&water.IsWaterAt(pos))return;
            if(terrain.terrainData.GetSteepness(lx/size,lz/size)>32)return;
            pos.y=origin.y+terrain.terrainData.GetInterpolatedHeight(lx/size,lz/size);
            float scale=.68f+Hash(gx,gz,79)*.85f;
            float width=scale*Mathf.Lerp(.82f,1.18f,Hash(gx,gz,83));
            float height=scale*Mathf.Lerp(.85f,1.20f,Hash(gx,gz,89));
            instances[type+(distant?4:0)].Add(Matrix4x4.TRS(pos,Quaternion.Euler(0,Hash(gx,gz,97)*360,0),new Vector3(width,height,width)));
            count++;
        }
        private bool Shore(Vector3 p)
        {
            if(water==null)return false;
            const float margin=4.5f;
            return water.IsWaterAt(p+Vector3.right*margin)||water.IsWaterAt(p-Vector3.right*margin)||
                   water.IsWaterAt(p+Vector3.forward*margin)||water.IsWaterAt(p-Vector3.forward*margin);
        }
        private void RefreshUnderstory(Vector3 focus,float distance)
        {
            if(distance>190f)return;
            float radius=Mathf.Clamp((quality==0?27f:39f)+distance*.35f,27f,quality==0?48f:quality==1?65f:92f);
            const float step=2.5f;
            int gx=Mathf.FloorToInt((focus.x-origin.x)/step),gz=Mathf.FloorToInt((focus.z-origin.z)/step);
            int rings=Mathf.CeilToInt(radius/step),total=0;
            for(int ring=0;ring<=rings&&total<detailCap;ring++)
            for(int dz=-ring;dz<=ring&&total<detailCap;dz++)
            for(int dx=-ring;dx<=ring&&total<detailCap;dx++)
            {
                if(Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dz))!=ring)continue;
                int px=gx+dx,pz=gz+dz;
                float lx=(px+.13f+.74f*Hash(px,pz,131))*step;
                float lz=(pz+.13f+.74f*Hash(px,pz,137))*step;
                if(lx<0||lz<0||lx>=size||lz>=size)continue;
                Vector3 pos=origin+new Vector3(lx,0,lz);
                float x=pos.x-focus.x,z=pos.z-focus.z;
                if(x*x+z*z>radius*radius||water!=null&&water.IsWaterAt(pos))continue;
                byte land=Land(lx,lz);
                // Retain mapped built-up areas, wetlands and bare ground except rocky ground dressing.
                if(land!=10&&land!=20&&land!=30&&land!=40&&land!=60&&land!=90)continue;
                float slope=terrain.terrainData.GetSteepness(lx/size,lz/size);
                if(slope>48)continue;
                float roll=Hash(px,pz,149);
                bool shore=Shore(pos);
                float patch=Mathf.PerlinNoise(lx*.075f+17f,lz*.075f+31f);
                int type;
                if(shore&&slope<22&&roll<Mathf.Lerp(.45f,.85f,patch))type=Reed;
                else if(((land==60||slope>23)&&roll<.48f)||roll<.065f)type=Rock;
                else if(slope<30&&((land==10&&roll<Mathf.Lerp(.12f,.48f,patch))||(land==20&&roll<.15f)))type=Fern;
                else if((land==10||land==20||land==30)&&slope<25&&roll<Mathf.Lerp(.25f,.88f,patch))type=Grass;
                else continue;
                if(Occupied(pos,type==Rock?1.25f:type==Reed?.85f:.60f))continue;
                pos.y=origin.y+terrain.terrainData.GetInterpolatedHeight(lx/size,lz/size)-.035f;
                float scale=.55f+Hash(px,pz,157)*.85f;
                instances[type].Add(Matrix4x4.TRS(pos,Quaternion.Euler(0,Hash(px,pz,169)*360f,0),Vector3.one*scale));
                total++;
            }
        }
        private void LateUpdate()
        {
            if(material==null||view==null||controller==null)return;
            Vector3 focus=controller.FocusPoint;
            float viewDistance=Vector3.Distance(view.transform.position,focus);
            int sites=construction==null?0:construction.Sites.Count;
            int nodes=resources==null?0:resources.Nodes.Count;
            if(Time.unscaledTime>=nextRefresh&&
               ((focus-lastFocus).sqrMagnitude>36f||Mathf.Abs(viewDistance-lastViewDistance)>15f||
                sites!=lastSites||nodes!=lastResources||quality!=CurrentQuality()))
                Refresh();
            if(Time.unscaledTime>=nextShadow)
            {
                nextShadow=Time.unscaledTime+2f;
                Vector3 direction=RenderSettings.sun!=null?RenderSettings.sun.transform.forward:Vector3.zero;
                if((direction-lastShadowDirection).sqrMagnitude>.04f)
                {contactShadows?.Rebuild(instances);lastShadowDirection=direction;}
            }
            var parameters=new RenderParams(material){camera=view,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
            for(int i=0;i<meshes.Length;i++)
            {
                if(instances[i]==null||meshes[i]==null)continue;
                for(int offset=0;offset<instances[i].Count;offset+=Batch)
                    Graphics.RenderMeshInstanced(parameters,meshes[i],0,instances[i],Mathf.Min(Batch,instances[i].Count-offset),offset);
            }
        }
        private void OnDestroy()
        {
            contactShadows?.Dispose();
            foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);
            if(material!=null)Destroy(material);
        }
    }
}
