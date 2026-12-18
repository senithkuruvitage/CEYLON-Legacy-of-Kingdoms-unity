using System.Collections;
using System.Collections.Generic;
using Ceylon.Core;
using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    // One physical worker per camp. No income is credited until a carried load returns.
    internal sealed class FreeKingdomRealmEconomy : MonoBehaviour
    {
        private FreeKingdomLocalRealm realm;
        private FreeKingdomMilitarySystem world;
        private FreeKingdomGroundPaths paths;
        private FreeKingdomUnitMotor worker;
        private FreeKingdomResourceNode food,wood;
        private readonly List<GameObject> assets=new List<GameObject>();
        private readonly List<FreeKingdomCombatant> buildings=new List<FreeKingdomCombatant>();
        private readonly List<Vector3> reserved=new List<Vector3>();
        private FreeKingdomInventory stock;
        private int deliveries,extraReserves;
        private bool arrived,closed;
        private string stage="Settlement";
        private int maxReserve,extraLimit;
        public string Summary=>stage+" | F "+stock.Food+" W "+stock.Wood+" | reserves "+realm.Reserve;
        public void Initialize(FreeKingdomLocalRealm entry,FreeKingdomMilitarySystem system,FreeKingdomGroundPaths nav,int difficulty,int index)
        {
            realm=entry;world=system;paths=nav;
            stock=new FreeKingdomInventory(1,12,1);
            // AI has its own inventory. Start with enough stone but little stored wood.
            stock.TrySpend(160,175,60,20);
            extraLimit=Mathf.Clamp(difficulty+1,1,3);
            maxReserve=realm.Reserve+extraLimit;
            StartCoroutine(Run(index));
        }
        private bool Alive=>!closed&&realm!=null&&realm.Camp!=null&&realm.Camp.Alive;
        private bool Playing=>GameManager.Instance!=null&&GameManager.Instance.CurrentState==GameState.Playing;
        private bool WorkerAlive=>Alive&&worker!=null;
        private static float Distance(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}
        private void Update()
        {
            if(closed||realm==null||Alive)return;
            closed=true;StopAllCoroutines();
            if(worker!=null)Destroy(worker.gameObject);
            foreach(var obj in assets)if(obj!=null)Destroy(obj);
            realm.Reserve=0;
        }
        private bool FindSite(float radius,float footprint,out Vector3 pos)
        {
            for(int i=0;i<24;i++)
            {
                float a=i*2.39996f;
                Vector3 p=realm.Camp.transform.position+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);
                bool valid=true;
                foreach(Vector3 q in reserved)if(Distance(p,q)<footprint+4.5f){valid=false;break;}
                if(!valid)continue;
                if(!paths.Walkable(p))continue;
                float h=paths.Ground(p).y;
                for(int j=0;j<8;j++)
                {
                    float b=j*Mathf.PI*.25f;
                    Vector3 q=p+new Vector3(Mathf.Cos(b)*footprint,0,Mathf.Sin(b)*footprint);
                    if(!paths.Walkable(q)||Mathf.Abs(paths.Ground(q).y-h)>.8f){valid=false;break;}
                }
                foreach(var actor in world.Actors)
                    if(actor!=null&&actor.Alive&&Distance(actor.transform.position,p)<footprint+(actor.Building?actor.BlockRadius:1f))
                    {valid=false;break;}
                if(valid){pos=paths.Ground(p);return true;}
            }
            pos=Vector3.zero;return false;
        }
        private IEnumerator WaitPlaying(float seconds)
        {
            while(Alive&&seconds>0){if(Playing)seconds-=Time.deltaTime;yield return null;}
        }
        private IEnumerator Travel(Vector3 center,float radius)
        {
            arrived=false;
            if(!WorkerAlive)yield break;
            Vector3 goal=Vector3.zero;bool routed=false;
            // At most four path requests, spread over frames.
            for(int i=0;i<4;i++)
            {
                while(WorkerAlive&&!Playing)yield return null;
                if(!WorkerAlive)yield break;
                float a=i*Mathf.PI*.5f;
                goal=center+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);
                if(paths.Walkable(goal)&&worker.MoveTo(goal)){routed=true;break;}
                yield return null;
            }
            if(!routed)yield break;
            float timeout=35f;
            while(WorkerAlive&&worker.HasRoute&&timeout>0)
            {if(Playing)timeout-=Time.deltaTime;yield return null;}
            if(WorkerAlive){arrived=Distance(worker.transform.position,goal)<.4f;worker.StopRoute();}
        }
        private IEnumerator Gather(FreeKingdomResourceNode node)
        {
            if(node==null||node.Depleted)yield break;
            yield return Travel(node.transform.position,node.FootprintRadius+1f);
            if(!arrived||!WorkerAlive)yield break;
            yield return WaitPlaying(3f);
            if(!WorkerAlive||node==null||node.Depleted)yield break;
            int cargo=node.Take(15);var kind=node.Kind;
            if(cargo<=0)yield break;
            // Retry delivery rather than generate resources remotely.
            for(int tries=0;tries<4&&WorkerAlive;tries++)
            {
                yield return Travel(realm.Camp.transform.position,6.5f);
                if(arrived&&WorkerAlive)
                {stock.Add(kind,cargo);deliveries++;yield break;}
                yield return WaitPlaying(3f);
            }
        }
        private IEnumerator Build(FreeKingdomBuildingKind kind)
        {
            var spec=FreeKingdomBuildingSpec.Get(kind);
            if(stock.Wood<spec.Wood||stock.Stone<spec.Stone||
                !FindSite(12.5f,spec.Size.magnitude*.5f+.45f,out Vector3 p))yield break;
            yield return Travel(p,spec.Size.magnitude*.5f+1f);
            if(!arrived||!WorkerAlive)yield break;
            // The worker must remain outside the footprint; recheck after arrival.
            foreach(var a in world.Actors)if(a!=null&&a.Alive&&Distance(a.transform.position,p)<
                spec.Size.magnitude*.5f+(a.Building?a.BlockRadius:.6f))yield break;
            if(!stock.TrySpend(0,spec.Wood,spec.Stone,0))yield break;
            reserved.Add(p);
            var site=world.CreateRealmBuilding(realm.Slot,kind,p);
            assets.Add(site.gameObject);buildings.Add(site);
            yield return WaitPlaying(spec.Work);
            if(!WorkerAlive||site==null||!site.Alive)yield break;
            world.CompleteRealmBuilding(realm.Slot,kind,site);
            if(kind==FreeKingdomBuildingKind.House){stage="Village";stock.AddHousing(5);}
            if(kind==FreeKingdomBuildingKind.Farm)
            {
                food=world.CreateRealmCrops(site.transform);
                stage="Farming village";
            }
            if(kind==FreeKingdomBuildingKind.Storehouse)stage="Developed village";
            Debug.Log("[CEYLON] "+realm.Slot.name+" completed "+kind);
        }
        private bool Has(FreeKingdomBuildingKind kind)
        {
            foreach(var a in buildings)if(a!=null&&a.Alive&&a.name.EndsWith(" - "+kind))return true;
            return false;
        }
        private IEnumerator Run(int index)
        {
            yield return WaitPlaying(3f+index*2f);
            if(!Alive)yield break;
            if(FindSite(9f,1.6f,out Vector3 p))
            {
                reserved.Add(p);food=world.CreateRealmResource(FreeKingdomResource.Food,p,180);assets.Add(food.gameObject);
            }
            if(FindSite(10.5f,.9f,out p))
            {
                reserved.Add(p);wood=world.CreateRealmResource(FreeKingdomResource.Wood,p,240);assets.Add(wood.gameObject);
            }
            worker=world.CreateRealmWorker(realm.Slot,realm.Camp);
            if(worker==null)yield break;
            while(WorkerAlive)
            {
                // Bounded development; a worker gathers only finite local deposits.
                if(!Has(FreeKingdomBuildingKind.House)&&deliveries>=2)
                    yield return Build(FreeKingdomBuildingKind.House);
                else if(Has(FreeKingdomBuildingKind.House)&&!Has(FreeKingdomBuildingKind.Farm))
                    yield return Build(FreeKingdomBuildingKind.Farm);
                else if(Has(FreeKingdomBuildingKind.Farm)&&!Has(FreeKingdomBuildingKind.Storehouse))
                    yield return Build(FreeKingdomBuildingKind.Storehouse);
                if(!WorkerAlive)yield break;
                if(Has(FreeKingdomBuildingKind.Farm)&&realm.Reserve<maxReserve&&extraReserves<extraLimit&&
                    stock.TrySpend(45,20,0,0))
                {realm.Reserve++;extraReserves++;Debug.Log("[CEYLON] "+realm.Slot.name+" funded a reinforcement reserve.");}
                var node=stock.Wood<80&&wood!=null&&!wood.Depleted?wood:food;
                if(node==null||node.Depleted)node=wood;
                yield return Gather(node);
                yield return WaitPlaying(2f);
            }
        }
    }
}
