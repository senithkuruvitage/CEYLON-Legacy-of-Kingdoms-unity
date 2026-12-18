using Ceylon.Core;
using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    public enum FreeKingdomRiceStage { Fallow, Ploughing, Hoeing, Sowing, Seedling, Growing, Ripe }
    [DisallowMultipleComponent]
    public sealed class FreeKingdomRicePaddy : MonoBehaviour
    {
        private FreeKingdomResourceNode node;
        private MeshFilter cropMesh;
        private MeshRenderer cropRenderer;
        private Mesh green,gold,mud;
        private FreeKingdomGatherer worker;
        private float elapsed;
        private bool firstCrop=true;
        public FreeKingdomRiceStage State {get;private set;}
        public bool Ripe=>State==FreeKingdomRiceStage.Ripe;
        public bool Growing=>State==FreeKingdomRiceStage.Seedling||State==FreeKingdomRiceStage.Growing;
        internal bool Available=>worker==null;
        internal bool Reserve(FreeKingdomGatherer g)
        {if(worker!=null&&worker!=g)return false;worker=g;return true;}
        internal void Release(FreeKingdomGatherer g){if(worker==g)worker=null;}
        public void Initialize(FreeKingdomResourceNode resource,Mesh greenCrop,Mesh ripeCrop,Mesh mudMesh)
        {
            node=resource;green=greenCrop;gold=ripeCrop;mud=mudMesh;
            cropMesh=GetComponent<MeshFilter>();cropRenderer=GetComponent<MeshRenderer>();
            node.AttachPaddy(this);SetState(FreeKingdomRiceStage.Fallow);
        }
        private void SetState(FreeKingdomRiceStage state)
        {
            State=state;elapsed=0;
            cropRenderer.enabled=state!=FreeKingdomRiceStage.Fallow;
            cropMesh.sharedMesh=state==FreeKingdomRiceStage.Ripe?gold:
                (state==FreeKingdomRiceStage.Seedling||state==FreeKingdomRiceStage.Growing?green:mud);
            transform.localScale=Vector3.one;
            if(state==FreeKingdomRiceStage.Seedling)transform.localScale=new Vector3(1,.32f,1);
            if(state==FreeKingdomRiceStage.Ripe)node.SetRipeYield(200);
        }
        internal void Work(FreeKingdomGatherer g,FreeKingdomInventory inventory,float delta)
        {
            if(worker!=g||Ripe||Growing)return;
            if(State==FreeKingdomRiceStage.Fallow)
            {
                if(!firstCrop&&!inventory.TrySpend(0,15,0,0))return;
                firstCrop=false;SetState(FreeKingdomRiceStage.Ploughing);
            }
            elapsed+=delta;
            if(State==FreeKingdomRiceStage.Ploughing&&elapsed>=7f)SetState(FreeKingdomRiceStage.Hoeing);
            else if(State==FreeKingdomRiceStage.Hoeing&&elapsed>=5f)SetState(FreeKingdomRiceStage.Sowing);
            else if(State==FreeKingdomRiceStage.Sowing&&elapsed>=4f)SetState(FreeKingdomRiceStage.Seedling);
        }
        private void Update()
        {
            if(!Growing||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return;
            elapsed+=Time.deltaTime;
            if(State==FreeKingdomRiceStage.Seedling)
            {
                transform.localScale=new Vector3(1,Mathf.Lerp(.32f,.60f,Mathf.Clamp01(elapsed/12f)),1);
                if(elapsed>=12f)SetState(FreeKingdomRiceStage.Growing);
            }
            else
            {
                transform.localScale=new Vector3(1,Mathf.Lerp(.60f,1,Mathf.Clamp01(elapsed/20f)),1);
                if(elapsed>=20f)SetState(FreeKingdomRiceStage.Ripe);
            }
        }
        public void Harvested(){if(Ripe)SetState(FreeKingdomRiceStage.Fallow);}
    }
}
