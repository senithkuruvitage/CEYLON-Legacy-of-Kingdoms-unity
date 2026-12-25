using Ceylon.Core;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    internal sealed class FreeKingdomGatherer : MonoBehaviour
    {
        private enum Stage { Idle, RetryNode, ToNode, Gathering, RetryHome, ToHome, EnterHome, ExitHome, WaitingCrop }
        private Stage stage;
        private FreeKingdomUnitMotor motor;
        private FreeKingdomGroundPaths paths;
        private FreeKingdomInitialSettlement settlement;
        private FreeKingdomResourceNode node;
        private FreeKingdomConstructionController construction;
        private FreeKingdomProgression progression;
        private Vector3 destination;
        private float timer,angle;
        private int approach;
        private FreeKingdomResource carriedKind;
        private int carried;
        private FreeKingdomVillager villager;
        private bool waitAtHome;
        private float rowWork;
        private int farmRow;
        public bool CanGather(FreeKingdomResourceNode target)=>villager!=null&&FreeKingdomProfessions.CanGather(villager.Profession,target);
        public FreeKingdomResourceNode Target=>node;
        public bool Working=>stage==Stage.Gathering&&!motor.HasRoute;
        public FreeKingdomRiceStage RiceStage=>Farm&&node.Paddy!=null?node.Paddy.State:FreeKingdomRiceStage.Fallow;
        public bool Carrying=>carried>0;
        public bool CarryingWood=>carried>0&&carriedKind==FreeKingdomResource.Wood;
        public bool Chopping=>Working&&node!=null&&node.Kind==FreeKingdomResource.Wood&&!node.TreeFelled;
        public bool PickingLogs=>Working&&node!=null&&node.Kind==FreeKingdomResource.Wood&&node.TreeFelled&&!node.TreeFalling;
        private const int Capacity=10;
        private const float GatherSeconds=2.5f;
        public int Carried=>carried;
        public bool Busy=>stage!=Stage.Idle;
        public string JobStatus=>stage==Stage.RetryHome?"Finding storage route":stage==Stage.ToHome&&waitAtHome?"Returning while rice grows":(stage==Stage.ToHome||stage==Stage.EnterHome)?
            "Delivering "+carried+" "+carriedKind:stage==Stage.RetryNode?"Finding resource route":stage==Stage.ToNode?
            "Going to "+(node!=null?node.Kind.ToString():"resource"):stage==Stage.Gathering?
            (Farm&&node.Paddy!=null?node.Paddy.State.ToString()+(node.Paddy.Ripe?" rice":node.Paddy.State==FreeKingdomRiceStage.Fallow?" • prepare field":""):
            Chopping?"Chopping tree":node!=null&&node.TreeFalling?"Tree falling":PickingLogs?"Collecting logs":node!=null&&node.IsFishingSpot?"Fishing":"Gathering "+(node!=null?node.Kind.ToString():"resource")):
            stage==Stage.ExitHome?"Returning to work":stage==Stage.WaitingCrop?"Waiting for rice to ripen":"Idle";
        public void SetConstruction(FreeKingdomConstructionController system)
        {construction=system;progression=system.GetComponent<FreeKingdomProgression>();}
        public void Initialize(FreeKingdomUnitMotor movement,FreeKingdomGroundPaths navigation,
            FreeKingdomInitialSettlement home,int unitId)
        {motor=movement;paths=navigation;settlement=home;angle=unitId*2.39996f;villager=GetComponent<FreeKingdomVillager>();}
        public void Cancel()
        {
            if(node!=null&&node.Paddy!=null)node.Paddy.Release(this);
            stage=Stage.Idle;node=null;approach=0;waitAtHome=false;rowWork=0;farmRow=0;
            if(motor!=null)motor.StopRoute();
        }
        private bool Farm=>node!=null&&node.IsFarm;
        public bool Assign(FreeKingdomResourceNode target)
        {
            if(!CanGather(target)||(target.Depleted&&!target.IsFarm))return false;
            if(target==node&&Busy)return true;
            if(target.Paddy!=null&&!target.Paddy.Reserve(this))return false;
            Cancel();node=target;
            if(node.Paddy!=null&&!node.Paddy.Reserve(this)){node=null;return false;}
            Retry(carried>0);return true;
        }
        public bool Deliver()
        {
            if(carried<=0)return false;
            Cancel();Retry(true);return true;
        }
        private void Retry(bool home)
        {
            stage=home?Stage.RetryHome:Stage.RetryNode;
            timer=.12f+Mathf.Repeat(angle,.25f);
        }
        private bool GoNode()
        {
            if(node==null)return false;
            float a=angle+(approach++%8)*Mathf.PI*.25f;
            var direction=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var farm=Farm?node.GetComponentInParent<FreeKingdomConstructionSite>():null;
            Vector3 p=farm!=null?farm.transform.TransformPoint(new Vector3(farmRow%2==0?-1.7f:1.7f,0,
                    -1.65f+(farmRow%3)*1.55f)):
                node.IsFishingSpot?node.transform.position:node.transform.position+direction*(node.FootprintRadius+(node.Kind==FreeKingdomResource.Wood?.68f:1.15f));
            if(farm!=null&&(!paths.Walkable(p)||Mathf.Abs(paths.Ground(p).y-farm.transform.position.y)>.45f))
                p=farm.Approach(direction,1.0f);
            if(!paths.Walkable(p)||!motor.MoveTo(p))
            {
                if(farm==null)return false;
                p=farm.Approach(direction,1.25f);
                if(!paths.Walkable(p)||!motor.MoveTo(p))return false;
            }
            destination=p;stage=Stage.ToNode;return true;
        }
        private bool GoHome()
        {
            if(CarryingWood)
            {
                Vector3 door=paths.HomeEntrance;
                if(!motor.MoveTo(door))return false;
                destination=door;stage=Stage.ToHome;return true;
            }
            if(approach%8==0&&construction!=null&&construction.TryNearestStorehouse(motor,angle,out destination))
            {stage=Stage.ToHome;approach++;return true;}
            float a=angle+(approach++%8)*Mathf.PI*.25f;
            Vector3 p=settlement.Shelter.transform.position+new Vector3(Mathf.Cos(a)*5.5f,0,Mathf.Sin(a)*5.5f);
            if(!paths.Walkable(p)||!motor.MoveTo(p))return false;
            destination=p;stage=Stage.ToHome;return true;
        }
        private bool Reached()
        {
            Vector3 d=transform.position-destination;d.y=0;
            return d.sqrMagnitude<.32f*.32f&&paths.Walkable(transform.position);
        }
        private void ContinueNode()
        {
            approach=0;
            if(node!=null&&!Farm&&node.Depleted&&node.Kind==FreeKingdomResource.Wood)node=construction?.GetComponent<FreeKingdomUnitControl>()?.FindNextWood(transform.position);
            if(node==null||(!Farm&&node.Depleted)){stage=Stage.Idle;return;}
            Retry(false);
        }
        private void OnDestroy(){if(node!=null&&node.Paddy!=null)node.Paddy.Release(this);}
        private void Update()
        {
            if(motor==null||stage==Stage.Idle||GameManager.Instance==null||
                GameManager.Instance.CurrentState!=GameState.Playing)return;
            if(stage==Stage.WaitingCrop)
            {
                if(node==null||node.Paddy==null){Cancel();return;}
                if(node.Paddy.Ripe){waitAtHome=false;Retry(false);}
                return;
            }
            if(stage==Stage.RetryNode||stage==Stage.RetryHome)
            {
                timer-=Time.deltaTime;if(timer>0)return;
                if(stage==Stage.RetryNode)
                {
                    if(node==null||(!Farm&&node.Depleted)){ContinueNode();return;}
                    // A worker waits at an exhausted farm; it pays for a new crop only at the farm.
                    if(!GoNode())timer=approach%8==0?2.0f:.4f;
                }
                else if(!GoHome())timer=approach%8==0?2.0f:.4f;
                return;
            }
            if(stage==Stage.ToNode)
            {
                if(node==null||(!Farm&&node.Depleted)){motor.StopRoute();ContinueNode();return;}
                if(motor.HasRoute)return;
                if(!Reached()){Retry(false);return;}
                stage=Stage.Gathering;timer=(node.Kind==FreeKingdomResource.Wood&&!node.TreeFelled?4.8f:GatherSeconds)*(progression!=null&&progression.Tools ? .8f : 1f);
                Vector3 facing=node.IsFishingSpot?node.FishingDirection:node.transform.position-transform.position;
                facing.y=0;if(facing.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(facing);
            }
            if(stage==Stage.Gathering)
            {
                if(node==null||(!Farm&&node.Depleted)){ContinueNode();return;}
                if(!Reached()){Retry(false);return;}
                if(Farm&&node.Paddy!=null&&!node.Paddy.Ripe)
                {
                    var phase=node.Paddy.State;
                    if(!node.Paddy.Growing)node.Paddy.Work(this,settlement.Inventory,Time.deltaTime);
                    if(node.Paddy.Growing){waitAtHome=true;approach=0;Retry(true);return;}
                    // Real movement between tillage/sowing rows. Crop work only accrues while arrived.
                    if(node.Paddy.State!=FreeKingdomRiceStage.Fallow)
                    {
                        rowWork+=Time.deltaTime;
                        if((phase!=node.Paddy.State||rowWork>=2.8f)&&node.Paddy.State!=FreeKingdomRiceStage.Fallow)
                        {rowWork=0;farmRow++;approach=0;Retry(false);}
                    }
                    return;
                }
                timer-=Time.deltaTime;if(timer>0)return;
                if(node.Kind==FreeKingdomResource.Wood&&!node.TreeFelled)
                {
                    if(node.BeginFelling(transform.position)){timer=2.5f;return;}
                    timer=.3f;return;
                }
                if(node.Kind==FreeKingdomResource.Wood&&node.TreeFalling){timer=.3f;return;}
                carriedKind=node.Kind;carried=node.Take(Farm?20:Capacity);
                if(carried>0){approach=0;Retry(true);}else ContinueNode();
                return;
            }
            if(stage==Stage.ToHome)
            {
                if(motor.HasRoute)return;
                if(!Reached()){Retry(true);return;}
                if(CarryingWood)
                {
                    if(motor.MoveTo(paths.HomeInterior)){destination=paths.HomeInterior;stage=Stage.EnterHome;}
                    else Retry(true);
                    return;
                }
                if(carried>0){settlement.Inventory.Add(carriedKind,carried);carried=0;}
                if(waitAtHome&&node!=null&&node.Paddy!=null&&!node.Paddy.Ripe){stage=Stage.WaitingCrop;return;}
                waitAtHome=false;ContinueNode();
            }
            if(stage==Stage.EnterHome)
            {
                if(motor.HasRoute)return;
                if(!Reached()){Retry(true);return;}
                settlement.Inventory.Add(carriedKind,carried);carried=0;
                destination=paths.HomeEntrance;stage=Stage.ExitHome;motor.MoveTo(destination);
            }
            else if(stage==Stage.ExitHome&&!motor.HasRoute)
            {
                if(Reached())ContinueNode();else motor.MoveTo(destination);
            }
        }
    }
}
