using System.Collections.Generic;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    public sealed class FreeKingdomResourceField : MonoBehaviour
    {
        private readonly List<FreeKingdomResourceNode> nodes=new List<FreeKingdomResourceNode>();
        private readonly Dictionary<FreeKingdomResource,Mesh> meshes=new Dictionary<FreeKingdomResource,Mesh>();
        private Material treeMaterial,rockMaterial;
        private Mesh farmCropMesh,ripeCropMesh,mudMesh;
        public FreeKingdomResourceNode FishingSpot {get;private set;}
        public IReadOnlyList<FreeKingdomResourceNode> Nodes=>nodes;
        public void Initialize(Terrain terrain,FreeKingdomWaterSystem water,Vector3 site)
        {
            Shader treeShader=Resources.Load<Shader>("FreeKingdom/Vegetation/TropicalVegetation");
            Shader rockShader=Resources.Load<Shader>("FreeKingdom/Settlement/SettlementPrototype");
            if(treeShader==null||rockShader==null||!treeShader.isSupported||!rockShader.isSupported)
            { Debug.LogWarning("[CEYLON] Starter resource shader unavailable.");return; }
            treeMaterial=new Material(treeShader);
            rockMaterial=new Material(rockShader);
            meshes[FreeKingdomResource.Wood]=FreeKingdomVegetationMeshes.Create(0,false);
            meshes[FreeKingdomResource.Stone]=FreeKingdomResourceMeshes.Create(FreeKingdomResource.Stone);
            meshes[FreeKingdomResource.Food]=FreeKingdomResourceMeshes.Create(FreeKingdomResource.Food);
            meshes[FreeKingdomResource.Gold]=FreeKingdomResourceMeshes.Create(FreeKingdomResource.Gold);
            var parent=new GameObject("Starter Resource Sites").transform;
            parent.SetParent(transform,false);
            var kinds=new[]{FreeKingdomResource.Wood,FreeKingdomResource.Food,FreeKingdomResource.Stone,
                FreeKingdomResource.Gold,FreeKingdomResource.Wood,FreeKingdomResource.Food,FreeKingdomResource.Stone,
                FreeKingdomResource.Gold,FreeKingdomResource.Wood,FreeKingdomResource.Food,FreeKingdomResource.Wood};
            for(int i=0;i<kinds.Length;i++)
            {
                if(!FindSite(terrain,water,site,i,out Vector3 p))continue;
                FreeKingdomResource kind=kinds[i];
                var obj=new GameObject(kind+" Resource "+(i+1)); obj.transform.SetParent(parent,false);
                obj.transform.position=p;
                obj.AddComponent<MeshFilter>().sharedMesh=meshes[kind];
                obj.AddComponent<MeshRenderer>().sharedMaterial=kind==FreeKingdomResource.Wood?treeMaterial:rockMaterial;
                var collider=obj.AddComponent<BoxCollider>();
                bool tree=kind==FreeKingdomResource.Wood;
                collider.center=new Vector3(0,tree?3.6f:.5f,0);
                collider.size=tree?new Vector3(7f,7.6f,7f):new Vector3(2.8f,1.3f,2.6f);
                var node=obj.AddComponent<FreeKingdomResourceNode>();
                int amount=kind==FreeKingdomResource.Wood?120:kind==FreeKingdomResource.Food?100:
                    kind==FreeKingdomResource.Stone?160:100;
                node.Initialize(kind,amount,tree?.68f:1.35f,collider);
                if(tree)node.ConfigureTimber(rockMaterial);
                nodes.Add(node);
            }
            RegisterFishingSpot(terrain,water,site,parent);
            Debug.Log($"[CEYLON] Starter resources ready: {nodes.Count} / {kinds.Length} dry sites.");
        }
        // Shore fishing is possible only near actual mapped water, never on dry ground.
        private void RegisterFishingSpot(Terrain terrain,FreeKingdomWaterSystem water,Vector3 start,Transform parent)
        {
            if(water==null||water.WaterCells==0)return;
            Vector3 origin=terrain.transform.position,size=terrain.terrainData.size;
            Vector3 best=Vector3.zero,face=Vector3.zero;float distance=300f*300f;
            for(int z=-300;z<=300;z+=10)
            for(int x=-300;x<=300;x+=10)
            {
                Vector3 q=start+new Vector3(x,0,z);
                if(!water.IsWaterAt(q))continue;
                foreach(Vector3 dir in new[]{Vector3.right,-Vector3.right,Vector3.forward,-Vector3.forward})
                for(int offset=2;offset<=12;offset+=2)
                {
                    Vector3 p=q+dir*offset;
                    float lx=p.x-origin.x,lz=p.z-origin.z;
                    if(lx<3||lz<3||lx>size.x-3||lz>size.z-3||water.IsWaterAt(p)||
                       water.IsWaterAt(p+dir*.7f)||water.IsWaterAt(p-dir*.7f))continue;
                    if(terrain.terrainData.GetSteepness(lx/size.x,lz/size.z)>18f)continue;
                    if(!water.IsWaterAt(p-dir*4f))continue;
                    float d=x*x+z*z;if(d>=distance||d<100)continue;
                    bool blocked=false;
                    foreach(var n in nodes)if(n!=null&&(n.transform.position-p).sqrMagnitude<16f){blocked=true;break;}
                    if(blocked)continue;
                    distance=d;best=p;face=-dir;break;
                }
            }
            if(face==Vector3.zero)return;
            best.y=origin.y+terrain.SampleHeight(best);
            var obj=new GameObject("Shore Fishing Spot");obj.transform.SetParent(parent,false);obj.transform.position=best;
            // A visible blue fish marker above the shore, not a fabricated water tile.
            var filter=obj.AddComponent<MeshFilter>();filter.sharedMesh=FishingMarker();
            obj.AddComponent<MeshRenderer>().sharedMaterial=rockMaterial;
            var hit=obj.AddComponent<BoxCollider>();hit.center=Vector3.up*.45f;hit.size=new Vector3(2.2f,1.1f,1.3f);
            FishingSpot=obj.AddComponent<FreeKingdomResourceNode>();
            FishingSpot.Initialize(FreeKingdomResource.Food,400,.35f,hit,false);
            FishingSpot.MarkFishingSpot(face);nodes.Add(FishingSpot);
        }
        private Mesh fishMarker;
        private Mesh FishingMarker()
        {
            fishMarker=new Mesh{name="Shore fish sign"};
            fishMarker.vertices=new[]{new Vector3(-.65f,.10f,0),new Vector3(.25f,.65f,0),new Vector3(.65f,.45f,0),
                new Vector3(.25f,.22f,0),new Vector3(-.65f,.45f,0),new Vector3(-1f,.72f,0),new Vector3(-1f,.18f,0)};
            fishMarker.triangles=new[]{0,1,2,0,2,3,0,4,1,0,5,4,0,6,5};
            var colors=new Color[7];for(int i=0;i<7;i++)colors[i]=new Color(.25f,.65f,.73f);
            fishMarker.colors=colors;fishMarker.RecalculateNormals();fishMarker.RecalculateBounds();return fishMarker;
        }
        private bool FindSite(Terrain terrain,FreeKingdomWaterSystem water,Vector3 site,int index,out Vector3 result)
        {
            Vector3 origin=terrain.transform.position,size=terrain.terrainData.size;
            for(int attempt=0;attempt<120;attempt++)
            {
                float angle=index*2.39996f+attempt*.61803f;
                float radius=18f+((index*7+attempt*11)%15);
                Vector3 p=site+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
                float x=p.x-origin.x,z=p.z-origin.z;
                if(x<4||z<4||x>size.x-4||z>size.z-4)continue;
                bool clear=true;
                for(int dz=-3;dz<=3;dz+=3)
                for(int dx=-3;dx<=3;dx+=3)
                    if(water!=null&&water.IsWaterAt(p+new Vector3(dx,0,dz)))clear=false;
                if(!clear||terrain.terrainData.GetSteepness(x/size.x,z/size.z)>18f)continue;
                foreach(var node in nodes)
                {
                    Vector3 d=p-node.transform.position;d.y=0;
                    if(d.sqrMagnitude<7f*7f){clear=false;break;}
                }
                if(!clear)continue;
                p.y=origin.y+terrain.SampleHeight(p);result=p;return true;
            }
            result=Vector3.zero;return false;
        }
        public FreeKingdomResourceNode Pick(Ray ray,float maximum)
        {
            FreeKingdomResourceNode found=null;
            float closest=maximum;
            foreach(var node in nodes)
            {
                if(node==null||(node.Depleted&&!node.IsFarm)||node.PickCollider==null)continue;
                if(node.PickCollider.Raycast(ray,out RaycastHit hit,closest)&&hit.distance<closest)
                { closest=hit.distance;found=node; }
            }
            return found;
        }
        public FreeKingdomResourceNode RegisterFarm(Transform parent,float radius)
        {
            var obj=new GameObject("Farm Crop Resource");
            obj.transform.SetParent(parent,false);obj.transform.localPosition=Vector3.up*.055f;
            if(farmCropMesh==null)farmCropMesh=FreeKingdomFarmCrops.Create();
            obj.AddComponent<MeshFilter>().sharedMesh=farmCropMesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=rockMaterial;
            var collider=obj.AddComponent<BoxCollider>();
            collider.center=Vector3.up*.48f;collider.size=new Vector3(6f,1.2f,6f);
            var node=obj.AddComponent<FreeKingdomResourceNode>();
            if(ripeCropMesh==null)ripeCropMesh=FreeKingdomFarmCrops.Create(true);
            if(mudMesh==null)mudMesh=FreeKingdomFarmCrops.Mud();
            node.Initialize(FreeKingdomResource.Food,0,radius,collider,false);
            obj.AddComponent<FreeKingdomRicePaddy>().Initialize(node,farmCropMesh,ripeCropMesh,mudMesh);
            nodes.Add(node);return node;
        }
        private void OnDestroy()
        {
            foreach(var mesh in meshes.Values)if(mesh!=null)Destroy(mesh);
            if(farmCropMesh!=null)Destroy(farmCropMesh);
            if(ripeCropMesh!=null)Destroy(ripeCropMesh);
            if(mudMesh!=null)Destroy(mudMesh);
            if(fishMarker!=null)Destroy(fishMarker);
            if(treeMaterial!=null)Destroy(treeMaterial);
            if(rockMaterial!=null)Destroy(rockMaterial);
        }
    }
}
