using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    public sealed class FreeKingdomVegetationSystem : MonoBehaviour
    {
        [Serializable] private sealed class Metadata
        {
            public int version,resolution,sizeMeters,cellSizeMeters;
            public string civilization,spawnId,mapSize,rowOrder,columnOrder,landCoverEncoding;
        }
        private static readonly string[] Sizes={"small","medium","large"};
        private const float Grid=14f;
        private const int MaxVisible=1800, Batch=256;
        private readonly Mesh[] meshes=new Mesh[9];
        private readonly List<Matrix4x4>[] instances=new List<Matrix4x4>[9];
        private Material material;
        private FreeKingdomMilitarySystem military;
        private FreeKingdomVegetationContactShadows contactShadows;
        private Camera view;
        private FreeKingdomRTSCamera controller;
        private Terrain terrain;
        private FreeKingdomWaterSystem water;
        private byte[] cover;
        private int cells;
        private Vector3 start,origin,lastFocus;
        private float size,lastViewDistance,nextRefresh;
        private int count;
        public int VisibleInstances=>count;

        public void Initialize(Terrain t,FreeKingdomWaterSystem w,FreeKingdomSetup setup,
            Vector3 startPosition,FreeKingdomRTSCamera cameraController)
        {
            terrain=t;water=w;start=startPosition;controller=cameraController;
            military=GetComponent<FreeKingdomMilitarySystem>();
            view=controller.GetComponent<Camera>();
            origin=terrain.transform.position;size=terrain.terrainData.size.x;
            if(!SystemInfo.supportsInstancing)
            {
                Debug.LogWarning("[CEYLON] GPU instancing unavailable; vegetation disabled.");
                enabled=false;return;
            }
            string prefix="FreeKingdom/Geography/sri_lanka/"+Sizes[setup.mapSize];
            var raw=Resources.Load<TextAsset>(prefix+"_landcover");
            var meta=Resources.Load<TextAsset>(prefix+"_landcover_meta");
            if(raw==null||meta==null)
                throw new InvalidOperationException("Missing geographic land-cover data.");
            try
            {
                var m=JsonUtility.FromJson<Metadata>(meta.text);
                if(m==null||m.version!=1||m.civilization!=setup.civilization||m.spawnId!=setup.spawnId||
                   m.mapSize!=Sizes[setup.mapSize]||m.sizeMeters!=Mathf.RoundToInt(size)||
                   m.resolution!=m.sizeMeters/10||m.resolution<200||m.resolution>800||
                   m.cellSizeMeters!=10||m.rowOrder!="south-to-north"||m.columnOrder!="west-to-east"||
                   m.landCoverEncoding!="uint8-esa-class")
                    throw new InvalidOperationException("Vegetation metadata mismatch.");
                cells=m.resolution;cover=raw.bytes;
                if(cover.Length!=cells*cells)throw new InvalidOperationException("Invalid land-cover byte length.");
            }
            finally { Resources.UnloadAsset(raw);Resources.UnloadAsset(meta); }
            Shader shader=Resources.Load<Shader>("FreeKingdom/Vegetation/TropicalVegetation");
            if(shader==null||!shader.isSupported)
                throw new InvalidOperationException("Vegetation shader unavailable.");
            material=new Material(shader){name="CEYLON Vegetation",enableInstancing=true};
            for(int i=0;i<meshes.Length;i++)
            {
                instances[i]=new List<Matrix4x4>(256);
                meshes[i]=FreeKingdomVegetationMeshes.Create(i==8?4:i%4,i>=4&&i<8);
            }
            contactShadows=new FreeKingdomVegetationContactShadows(transform,terrain,water);
            Refresh();
            Debug.Log($"[CEYLON] Tropical vegetation ready: {count} trees/shrubs, {instances[8].Count} grass tufts; caps {MaxVisible}/340.");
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
        private void Refresh()
        {
            foreach(var list in instances)list.Clear();
            count=0;
            Vector3 focus=controller.FocusPoint;
            float distance=Vector3.Distance(view.transform.position,focus);
            float radius=Mathf.Clamp(310f+distance*.55f,350f,850f);
            float near=distance>350f?0f:Mathf.Clamp(distance*.85f+32f,65f,145f);
            int gx=Mathf.FloorToInt((focus.x-origin.x)/Grid),gz=Mathf.FloorToInt((focus.z-origin.z)/Grid);
            int maxRing=Mathf.CeilToInt(radius/Grid);
            for(int ring=0;ring<=maxRing&&count<MaxVisible;ring++)
            {
                if(ring==0){TryPlant(gx,gz,focus,radius,near);continue;}
                for(int x=-ring;x<=ring&&count<MaxVisible;x++)
                {
                    TryPlant(gx+x,gz-ring,focus,radius,near);
                    if(count<MaxVisible)TryPlant(gx+x,gz+ring,focus,radius,near);
                }
                for(int z=-ring+1;z<ring&&count<MaxVisible;z++)
                {
                    TryPlant(gx-ring,gz+z,focus,radius,near);
                    if(count<MaxVisible)TryPlant(gx+ring,gz+z,focus,radius,near);
                }
            }
            RefreshGrass(focus,distance);
            if(contactShadows!=null)contactShadows.Rebuild(instances);
            lastFocus=focus;lastViewDistance=distance;nextRefresh=Time.unscaledTime+.27f;
        }
        private void TryPlant(int gx,int gz,Vector3 focus,float radius,float near)
        {
            if(count>=MaxVisible)return;
            float lx=(gx+.15f+.7f*Hash(gx,gz,17))*Grid;
            float lz=(gz+.15f+.7f*Hash(gx,gz,29))*Grid;
            if(lx<0||lz<0||lx>=size||lz>=size)return;
            float dx=origin.x+lx-focus.x,dz=origin.z+lz-focus.z;
            float distanceSq=dx*dx+dz*dz;
            if(distanceSq>radius*radius)return;
            bool distant=distanceSq>near*near||near==0;
            if(distant&&Hash(gx,gz,41)>.32f)return;
            int x=Mathf.Min(cells-1,(int)(lx/size*cells)),z=Mathf.Min(cells-1,(int)(lz/size*cells));
            byte land=cover[z*cells+x];
            float roll=Hash(gx,gz,53);
            int type;
            if(land==10)
            {
                if(roll>.88f)return;
                float species=Hash(gx,gz,67);
                type=species<.83f?0:species<.94f?1:2;
            }
            else if(land==20||(land==30&&roll<.045f))
            {
                if(land==20&&roll>.50f)return;
                type=3;
            }
            else return;
            Vector3 pos=origin+new Vector3(lx,0,lz);
            if((new Vector2(pos.x-start.x,pos.z-start.z)).sqrMagnitude<59*59)return;
            if(military!=null&&military.IsCampClearing(pos))return;
            if(water!=null&&water.IsWaterAt(pos))return;
            if(terrain.terrainData.GetSteepness(lx/size,lz/size)>32)return;
            pos.y=origin.y+terrain.terrainData.GetInterpolatedHeight(lx/size,lz/size);
            float scale=.78f+Hash(gx,gz,79)*.52f;
            Quaternion rotation=Quaternion.Euler(0,Hash(gx,gz,97)*360,0);
            instances[type+(distant?4:0)].Add(Matrix4x4.TRS(pos,rotation,Vector3.one*scale));
            count++;
        }
        // Decorative tufts only, refreshed alongside the deterministic tree batches.
        private void RefreshGrass(Vector3 focus,float distance)
        {
            if(distance>135f)return;
            const float step=5.5f;
            const int cap=340;
            int gx=Mathf.FloorToInt((focus.x-origin.x)/step),gz=Mathf.FloorToInt((focus.z-origin.z)/step);
            float radius=Mathf.Clamp(distance*.72f+20f,27f,76f);
            int rings=Mathf.CeilToInt(radius/step);
            for(int ring=0;ring<=rings&&instances[8].Count<cap;ring++)
            {
                for(int dz=-ring;dz<=ring&&instances[8].Count<cap;dz++)
                for(int dx=-ring;dx<=ring&&instances[8].Count<cap;dx++)
                {
                    if(Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dz))!=ring)continue;
                    int px=gx+dx,pz=gz+dz;
                    float lx=(px+.15f+.7f*Hash(px,pz,131))*step;
                    float lz=(pz+.15f+.7f*Hash(px,pz,137))*step;
                    if(lx<0||lz<0||lx>=size||lz>=size)continue;
                    Vector3 pos=origin+new Vector3(lx,0,lz);
                    float x=pos.x-focus.x,z=pos.z-focus.z;
                    if(x*x+z*z>radius*radius)continue;
                    if((new Vector2(pos.x-start.x,pos.z-start.z)).sqrMagnitude<12*12)continue;
                    int cx=Mathf.Min(cells-1,(int)(lx/size*cells)),cz=Mathf.Min(cells-1,(int)(lz/size*cells));
                    byte land=cover[cz*cells+cx];
                    float density=land==10?.55f:land==20?.72f:land==30?.90f:0f;
                    if(military!=null&&military.IsCampClearing(pos))continue;
                    if(Hash(px,pz,149)>=density||water!=null&&water.IsWaterAt(pos))continue;
                    if(terrain.terrainData.GetSteepness(lx/size,lz/size)>25)continue;
                    pos.y=origin.y+terrain.terrainData.GetInterpolatedHeight(lx/size,lz/size);
                    float scale=.7f+Hash(px,pz,157)*.85f;
                    instances[8].Add(Matrix4x4.TRS(pos,Quaternion.Euler(0,Hash(px,pz,169)*360f,0),Vector3.one*scale));
                }
            }
        }

        private void LateUpdate()
        {
            if(material==null||view==null||controller==null)return;
            Vector3 focus=controller.FocusPoint;
            float viewDistance=Vector3.Distance(view.transform.position,focus);
            if(Time.unscaledTime>=nextRefresh&&
               ((focus-lastFocus).sqrMagnitude>Grid*Grid||Mathf.Abs(viewDistance-lastViewDistance)>22))
                Refresh();
            var parameters=new RenderParams(material)
            {
                camera=view,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false
            };
            for(int i=0;i<meshes.Length;i++)
            {
                if(instances[i]==null||meshes[i]==null)continue;
                for(int offset=0;offset<instances[i].Count;offset+=Batch)
                    Graphics.RenderMeshInstanced(parameters,meshes[i],0,instances[i],
                        Mathf.Min(Batch,instances[i].Count-offset),offset);
            }
        }
        private void OnDestroy()
        {
            if(contactShadows!=null)contactShadows.Dispose();
            foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);
            if(material!=null)Destroy(material);
        }
    }
}
