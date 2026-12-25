using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    public sealed class FreeKingdomResourceNode : MonoBehaviour
    {
        public FreeKingdomResource Kind { get; private set; }
        public int Remaining { get; private set; }
        public float FootprintRadius { get; private set; }
        public Collider PickCollider { get; private set; }
        public bool Depleted=>Remaining<=0;
        public bool IsFarm {get;private set;}
        public bool IsFishingSpot {get;private set;}
        public Vector3 FishingDirection {get;private set;}
        public void MarkFishingSpot(Vector3 direction){IsFishingSpot=true;FishingDirection=direction;}
        public FreeKingdomRicePaddy Paddy {get;private set;}
        public void AttachPaddy(FreeKingdomRicePaddy paddy){IsFarm=true;Paddy=paddy;Remaining=0;}
        public void SetRipeYield(int amount){if(IsFarm)Remaining=Mathf.Max(0,amount);}
        private Transform fallingTree;
        private GameObject logPile;
        private Mesh logMesh,fallingMesh,stumpMesh;
        private Material timberMaterial;
        private Quaternion fallRotation;
        private float fallTime;
        public bool TreeFelled {get;private set;}
        public bool TreeFalling=>fallingTree!=null;
        public void ConfigureTimber(Material material){timberMaterial=material;}
        public bool BeginFelling(Vector3 worker)
        {
            if(Kind!=FreeKingdomResource.Wood||Depleted||TreeFelled)return false;
            TreeFelled=true;
            var mesh=GetComponent<MeshFilter>();var renderer=GetComponent<MeshRenderer>();
            if(mesh==null||renderer==null||timberMaterial==null)return true;
            var tree=new GameObject("Falling trunk and canopy");
            fallingTree=tree.transform;fallingTree.SetParent(transform,false);
            const float cut=.72f;
            fallingTree.localPosition=Vector3.up*cut;
            fallingMesh=FreeKingdomTimberMesh.SplitTree(mesh.sharedMesh,cut,true);
            stumpMesh=FreeKingdomTimberMesh.SplitTree(mesh.sharedMesh,cut,false);
            tree.AddComponent<MeshFilter>().sharedMesh=fallingMesh;
            var stump=new GameObject("Freshly cut stump");stump.transform.SetParent(transform,false);
            stump.AddComponent<MeshFilter>().sharedMesh=stumpMesh;
            stump.AddComponent<MeshRenderer>().sharedMaterial=renderer.sharedMaterial;
            tree.AddComponent<MeshRenderer>().sharedMaterial=renderer.sharedMaterial;
            renderer.enabled=false;
            Vector3 away=transform.position-worker;away.y=0;
            if(away.sqrMagnitude<.01f)away=Vector3.forward;
            fallRotation=Quaternion.AngleAxis(88f,Vector3.Cross(Vector3.up,away.normalized));
            fallTime=0;return true;
        }
        private void Update()
        {
            if(fallingTree==null||Ceylon.Core.GameManager.Instance==null||
               Ceylon.Core.GameManager.Instance.CurrentState!=Ceylon.Core.GameState.Playing)return;
            fallTime+=Time.deltaTime;
            float t=Mathf.Clamp01(fallTime/1.12f);
            fallingTree.localRotation=Quaternion.Slerp(Quaternion.identity,fallRotation,t*t);
            fallingTree.localPosition=Vector3.up*Mathf.Lerp(.72f,.30f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,t)));
            if(fallTime<1.4f)return;
            Destroy(fallingTree.gameObject);fallingTree=null;
            if(fallingMesh!=null){Destroy(fallingMesh);fallingMesh=null;}
            if(Depleted)return;
            logPile=new GameObject("Cut timber awaiting pickup");
            logPile.transform.SetParent(transform,false);
            logMesh=FreeKingdomTimberMesh.CreatePile();
            logPile.AddComponent<MeshFilter>().sharedMesh=logMesh;
            logPile.AddComponent<MeshRenderer>().sharedMaterial=timberMaterial;
            if(PickCollider is BoxCollider box)
            {box.center=Vector3.up*.29f;box.size=new Vector3(1.6f,.8f,1.65f);}
        }
        private void OnDestroy(){if(logMesh!=null)Destroy(logMesh);if(fallingMesh!=null)Destroy(fallingMesh);if(stumpMesh!=null)Destroy(stumpMesh);}
        public bool BlocksNavigation { get; private set; }=true;
        public void Initialize(FreeKingdomResource kind,int amount,float radius,Collider pick,bool blocksNavigation=true)
        {
            Kind=kind;Remaining=Mathf.Max(0,amount);FootprintRadius=radius;PickCollider=pick;BlocksNavigation=blocksNavigation;
        }
        public int Take(int capacity)
        {
            if(Depleted||capacity<=0||(Paddy!=null&&!Paddy.Ripe))return 0;
            int taken=Mathf.Min(Remaining,capacity);
            Remaining-=taken;
            if(logPile!=null&&Remaining>0)
                logPile.transform.localScale=new Vector3(1,Mathf.Lerp(.55f,1,Remaining/120f),1);
            if(Depleted)
            {
                if(Paddy!=null)Paddy.Harvested();
                else
                {
                    if(PickCollider!=null)PickCollider.enabled=false;
                    foreach(var renderer in GetComponentsInChildren<Renderer>())renderer.enabled=false;
                }
            }
            return taken;
        }
        public bool Blocks(Vector3 p)
        {
            if(Depleted||!BlocksNavigation)return false;
            Vector3 d=p-transform.position;d.y=0;
            float r=FootprintRadius+.45f;
            return d.sqrMagnitude<r*r;
        }
    }
}
