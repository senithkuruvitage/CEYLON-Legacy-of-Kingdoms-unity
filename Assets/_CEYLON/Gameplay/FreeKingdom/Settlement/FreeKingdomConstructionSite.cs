using System.Collections.Generic;
using Ceylon.Core;
using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    internal sealed class FreeKingdomConstructionSite : MonoBehaviour
    {
        private FreeKingdomBuildingSpec spec;
        private Material completeMaterial;
        private MeshRenderer model;
        private LineRenderer bar;
        private Mesh worksiteMesh,foundationMesh;
        private MeshCollider explorationMesh;
        private MeshRenderer worksiteRenderer;
        private FreeKingdomConstructionController owner;
        private readonly List<FreeKingdomBuilder> builders=new List<FreeKingdomBuilder>();
        private float work;
        private float progressY=4.8f;
        public float IndicatorHeight=>progressY;
        public bool Complete {get;private set;}
        public bool GateOpen {get;private set;}
        public FreeKingdomCombatant Combat {get;set;}
        public void ToggleGate(Mesh closed,Mesh open)
        {
            GateOpen=!GateOpen;
            GetComponent<MeshFilter>().sharedMesh=GateOpen?open:closed;
            if(explorationMesh!=null)explorationMesh.sharedMesh=GateOpen?open:closed;
        }
        public FreeKingdomResourceNode FarmResource {get;set;}
        public FreeKingdomBuildingKind Kind=>spec.Kind;
        public float Radius=>spec.Size.magnitude*.5f+.35f;
        public Collider Pick {get;private set;}
        public Vector2 Size=>spec.Size;
        public void Initialize(FreeKingdomBuildingSpec data,FreeKingdomConstructionController system,
            MeshRenderer renderer,Material ready,Material progressMaterial)
        {
            spec=data;owner=system;model=renderer;completeMaterial=ready;
            var worksite=new GameObject("Foundation and Timber Scaffolding");
            worksite.transform.SetParent(transform,false);
            worksiteMesh=FreeKingdomConstructionMeshes.Worksite(Size);
            worksite.AddComponent<MeshFilter>().sharedMesh=worksiteMesh;
            worksiteRenderer=worksite.AddComponent<MeshRenderer>();worksiteRenderer.sharedMaterial=ready;
            model.enabled=false;
            var collider=gameObject.AddComponent<BoxCollider>();
            collider.center=new Vector3(0,Kind==FreeKingdomBuildingKind.Farm?.25f:1.4f,0);
            collider.size=new Vector3(Size.x,Kind==FreeKingdomBuildingKind.Farm?.6f:3.0f,Size.y);
            if(Kind==FreeKingdomBuildingKind.Watchtower){collider.center=Vector3.up*2.8f;collider.size=new Vector3(Size.x,5.6f,Size.y);progressY=6.1f;}
            if(FreeKingdomCultureMeshes.IsCulture(Kind))
            {
                Bounds bounds=GetComponent<MeshFilter>().sharedMesh.bounds;
                collider.center=new Vector3(0,bounds.center.y,0);
                collider.size=new Vector3(Size.x,Mathf.Max(.6f,bounds.size.y),Size.y);
                progressY=bounds.max.y+.65f;
            }
            Pick=collider;
            var indicator=new GameObject("Construction Progress");
            indicator.transform.SetParent(transform,false);
            bar=indicator.AddComponent<LineRenderer>();bar.sharedMaterial=progressMaterial;
            bar.useWorldSpace=false;bar.positionCount=2;bar.startWidth=bar.endWidth=.15f;
            bar.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            bar.SetPosition(0,new Vector3(-1.6f,progressY,0));bar.SetPosition(1,new Vector3(-1.6f,progressY,0));
        }
        public void SetFoundation(float depth,Material material,FreeKingdomGroundPaths paths)
        {
            foundationMesh=FreeKingdomExplorationGeometry.Grade(transform,Size,depth,paths,Kind==FreeKingdomBuildingKind.Vatadageya);
            var obj=new GameObject("Graded ground apron");obj.transform.SetParent(transform,false);
            obj.AddComponent<MeshFilter>().sharedMesh=foundationMesh;
            FreeKingdomGroundBlend.Apply(obj.AddComponent<MeshRenderer>(),material);
            FreeKingdomExplorationGeometry.Attach(obj,foundationMesh);
        }
        public void EnableExploration(FreeKingdomPlayerView player)
        {
            if(player==null)return;
            if(Kind==FreeKingdomBuildingKind.Vatadageya)
            {
                Mesh collision=FreeKingdomCultureMeshes.CreateVatadageCollision();
                explorationMesh=FreeKingdomExplorationGeometry.Attach(gameObject,collision,true);
                explorationMesh.gameObject.AddComponent<FreeKingdomOwnedCollisionMesh>().Initialize(collision);
            }
            else if(Kind!=FreeKingdomBuildingKind.Farm)
                explorationMesh=FreeKingdomExplorationGeometry.Attach(gameObject,GetComponent<MeshFilter>().sharedMesh,FreeKingdomCultureMeshes.IsCulture(Kind));
            player.IgnorePicker(Pick);
            if(FarmResource!=null)player.IgnorePicker(FarmResource.PickCollider);
        }
        public float DistanceTo(Vector3 p)
        {
            Vector3 d=transform.InverseTransformPoint(p);
            float x=Mathf.Max(0,Mathf.Abs(d.x)-Size.x*.5f),z=Mathf.Max(0,Mathf.Abs(d.z)-Size.y*.5f);
            return Mathf.Sqrt(x*x+z*z);
        }
        public Vector3 Approach(Vector3 direction,float offset)
        {
            Vector3 d=transform.InverseTransformDirection(direction);d.y=0;d.Normalize();
            float k=Mathf.Max(Mathf.Abs(d.x)/(Size.x*.5f),Mathf.Abs(d.z)/(Size.y*.5f));
            return transform.TransformPoint(d*(1f/Mathf.Max(.01f,k)+offset));
        }
        public bool Blocks(Vector3 p)
        {
            if(Combat!=null&&!Combat.Alive)return false;
            if(Complete&&Kind==FreeKingdomBuildingKind.Farm)return false;
            Vector3 d=transform.InverseTransformPoint(p);
            if(Kind==FreeKingdomBuildingKind.Gate&&Complete&&GateOpen&&Mathf.Abs(d.x)<1.30f)return false;
            if(Kind==FreeKingdomBuildingKind.Vatadageya)return FreeKingdomCultureMeshes.VatadageFootprint(d,.45f);
            return Mathf.Abs(d.x)<Size.x*.5f+.45f&&Mathf.Abs(d.z)<Size.y*.5f+.45f;
        }
        public void AddBuilder(FreeKingdomBuilder worker)
        { if(!Complete&&!builders.Contains(worker))builders.Add(worker); }
        public void RemoveBuilder(FreeKingdomBuilder worker)=>builders.Remove(worker);
        private void Update()
        {
            if(Complete||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return;
            int active=0;
            foreach(var worker in builders)if(worker!=null&&worker.WorkingOn(this))active++;
            if(active==0)return;
            work+=Time.deltaTime*(1f+.65f*(active-1));
            bar.SetPosition(1,new Vector3(-1.6f+3.2f*Mathf.Clamp01(work/spec.Work),progressY,0));
            if(work>=spec.Work*.6f)model.enabled=true;
            if(work<spec.Work)return;
            Complete=true;model.sharedMaterial=completeMaterial;model.enabled=true;bar.enabled=false;
            if(worksiteRenderer!=null)worksiteRenderer.enabled=false;
            owner.Completed(this);
            builders.Clear();
        }
        private void OnDestroy(){if(worksiteMesh!=null)Destroy(worksiteMesh);if(foundationMesh!=null)Destroy(foundationMesh);}
    }
}
