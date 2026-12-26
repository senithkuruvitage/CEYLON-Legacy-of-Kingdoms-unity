using System;
using System.Collections;
using System.Collections.Generic;
using Ceylon.Core;
using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    internal sealed class FreeKingdomMilitarySystem : MonoBehaviour
    {
        private readonly List<FreeKingdomCombatant> actors=new List<FreeKingdomCombatant>();
        private readonly List<FreeKingdomCombatant> camps=new List<FreeKingdomCombatant>();
        private readonly List<Vector3> clearings=new List<Vector3>();
        private readonly Dictionary<int,Mesh> bodies=new Dictionary<int,Mesh>();
        private readonly Dictionary<int,Mesh> buildings=new Dictionary<int,Mesh>();
        private readonly Dictionary<int,Mesh> equipment=new Dictionary<int,Mesh>();
        private FreeKingdomGroundPaths paths;
        private FreeKingdomConstructionController construction;
        private FreeKingdomInitialSettlement home;
        private FreeKingdomGameplayHud hud;
        private FreeKingdomSlot player;
        private Material material,selectionMaterial,buildingMaterial;
        private Action<FreeKingdomUnitMotor> registerControlled;
        private Coroutine training;
        private sealed class TrainingOrder
        {
            public FreeKingdomMilitaryKind Kind;
            public int Food,Wood,Gold;
        }
        private readonly Queue<TrainingOrder> trainingQueue=new Queue<TrainingOrder>();
        private FreeKingdomWarDirector warDirector;
        private FreeKingdomProgression progression;
        private readonly List<Mesh> realmMeshes=new List<Mesh>();
        private readonly Dictionary<int,Mesh> realmBuildingMeshes=new Dictionary<int,Mesh>();
        private Mesh realmWood,realmFood,realmCrops;
        private readonly Dictionary<int,Mesh> horses=new Dictionary<int,Mesh>();
        internal bool PeacefulAge=>progression==null||progression.Age==0;
        public bool PlayerArms=>progression!=null&&progression.Arms;
        private int realmIndex,difficulty;
        private int campIndex=-1;
        public IReadOnlyList<FreeKingdomCombatant> Actors=>actors;
        public void Initialize(FreeKingdomSetup setup,FreeKingdomGroundPaths nav,FreeKingdomInitialSettlement settlement,
            FreeKingdomConstructionController builds,FreeKingdomGameplayHud panel,Material rings,
            Action<FreeKingdomUnitMotor> register,FreeKingdomProgression advances)
        {
            paths=nav;home=settlement;construction=builds;hud=panel;selectionMaterial=rings;registerControlled=register;
            progression=advances;difficulty=setup.difficulty;
            foreach(var slot in setup.kingdoms)if(slot.human){player=slot;break;}
            Shader shader=Resources.Load<Shader>("FreeKingdom/Settlement/SettlementPrototype");
            if(shader==null||!shader.isSupported||player==null)return;
            material=new Material(shader);buildingMaterial=new Material(shader);FreeKingdomBuildingSurfaces.Apply(buildingMaterial);
            var capital=home.Shelter.AddComponent<FreeKingdomCombatant>();
            capital.Initialize(player.team,600,true,true,4.2f,home.Shelter.GetComponent<Collider>(),null,true);
            capital.AttachHealthBar(selectionMaterial);actors.Add(capital);
            warDirector=gameObject.AddComponent<FreeKingdomWarDirector>();
            warDirector.Initialize(this,hud,player,capital,setup.difficulty);
            int local=0,allies=0,enemies=0;
            foreach(var slot in setup.kingdoms)
            {
                if(slot.human||slot.regionId!=setup.civilization)continue;
                if(!FindCamp(local++,out Vector3 site))continue;
                SpawnCamp(slot,site);
                if(slot.team==player.team)allies++;else enemies++;
            }
            Debug.Log($"[CEYLON] Local military camps: {allies} friendly / {enemies} hostile. Overseas slots deferred.");
        }
        public bool IsCampClearing(Vector3 p)
        {
            foreach(Vector3 center in clearings)
            {
                Vector3 d=p-center;d.y=0;
                if(d.sqrMagnitude<18f*18f)return true;
            }
            return false;
        }
        private bool FindCamp(int index,out Vector3 point)
        {
            for(int i=0;i<120;i++)
            {
                float angle=index*2.39996f+i*.61803f;
                float radius=70f+((i*13+index*17)%49);
                Vector3 p=home.Site+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
                bool clear=true;
                foreach(Vector3 other in clearings)
                {
                    Vector3 d=other-p;d.y=0;if(d.sqrMagnitude<35f*35f){clear=false;break;}
                }
                if(!clear)continue;
                float min=float.MaxValue,max=float.MinValue;
                for(int x=-6;x<=6;x+=3)
                for(int z=-6;z<=6;z+=3)
                {
                    Vector3 q=p+new Vector3(x,0,z);
                    if(!paths.Walkable(q))clear=false;
                    else {float h=paths.Ground(q).y;min=Mathf.Min(min,h);max=Mathf.Max(max,h);}
                }
                if(clear&&max-min<1.1f){point=paths.Ground(p);clearings.Add(point);return true;}
            }
            point=Vector3.zero;return false;
        }
        private static Color TeamColor(FreeKingdomSlot slot)
        {return ColorUtility.TryParseHtmlString(slot.colorHex,out Color color)?color:new Color(.55f,.24f,.15f);}
        private GameObject Model(string label,Mesh mesh,Vector3 pos,Transform parent)
        {
            var obj=new GameObject(label);obj.transform.SetParent(parent,false);obj.transform.position=pos;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=material;return obj;
        }
        private void SpawnCamp(FreeKingdomSlot slot,Vector3 site)
        {
            if(!buildings.TryGetValue(slot.color,out Mesh hut))
            {hut=FreeKingdomConstructionMeshes.Create(FreeKingdomBuildingKind.Barracks,TeamColor(slot));buildings[slot.color]=hut;}
            GameObject obj=Model(slot.name+" • Local Camp",hut,site,transform);
            obj.GetComponent<MeshRenderer>().sharedMaterial=buildingMaterial;
            var collider=obj.AddComponent<BoxCollider>();collider.center=Vector3.up*1.6f;collider.size=new Vector3(8,3.5f,6);
            var camp=obj.AddComponent<FreeKingdomCombatant>();
            camp.Initialize(slot.team,260,false,true,5.3f,collider);camp.AttachHealthBar(selectionMaterial);actors.Add(camp);camps.Add(camp);
            GetComponent<FreeKingdomDayCycle>()?.RegisterBuilding(camp.transform,new Vector2(8,6));
            var realm=warDirector.AddRealm(slot,camp);
            int guards=slot.team==player.team?1:2;
            for(int i=0;i<guards;i++)
            {
                for(int k=0;k<8;k++)
                {
                    float angle=i*2.2f+k*Mathf.PI*.25f;
                    Vector3 p=site+new Vector3(Mathf.Cos(angle)*7.4f,0,Mathf.Sin(angle)*7.4f);
                    if(!paths.Walkable(p))continue;
                    var fighter=SpawnSoldier(slot,i==0?FreeKingdomMilitaryKind.Infantry:FreeKingdomMilitaryKind.Archer,paths.Ground(p),true);
                    realm.Fighters.Add(fighter);
                    break;
                }
            }
            // Coroutine starts after the world enters Playing, with staggered work.
            realm.Economy=gameObject.AddComponent<FreeKingdomRealmEconomy>();
            realm.Economy.Initialize(realm,this,paths,difficulty,realmIndex++);
        }
        internal void EnableCampExploration(FreeKingdomPlayerView avatar)
        {
            foreach(var camp in camps)
            {
                if(camp==null||!camp.Alive)continue;
                FreeKingdomExplorationGeometry.Attach(camp.gameObject,camp.GetComponent<MeshFilter>().sharedMesh);
                avatar.IgnorePicker(camp.Pick);
            }
        }
        public FreeKingdomUnitMotor CreateRealmWorker(FreeKingdomSlot slot,FreeKingdomCombatant camp)
        {
            if(camp==null||!camp.Alive)return null;
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6f;
                Vector3 p=camp.transform.position+new Vector3(Mathf.Cos(a)*6.6f,0,Mathf.Sin(a)*6.6f);
                if(!paths.Walkable(p))continue;
                bool clear=true;
                foreach(var actor in actors)if(actor!=null&&actor.Alive&&(actor.transform.position-p).sqrMagnitude<1.4f*1.4f){clear=false;break;}
                if(!clear)continue;
                if(!bodies.TryGetValue(slot.color,out Mesh body))
                {body=FreeKingdomSettlementMeshes.Villager(TeamColor(slot));bodies[slot.color]=body;}
                var obj=Model(slot.name+" Villager",body,paths.Ground(p),transform);
                var col=obj.AddComponent<CapsuleCollider>();col.center=Vector3.up*.9f;col.radius=.35f;col.height=1.9f;
                var combat=obj.AddComponent<FreeKingdomCombatant>();combat.Initialize(slot.team,40,false,false,0,col);
                combat.AttachHealthBar(selectionMaterial);actors.Add(combat);
                var motor=obj.AddComponent<FreeKingdomUnitMotor>();motor.Initialize(paths,selectionMaterial);return motor;
            }
            return null;
        }
        public FreeKingdomResourceNode CreateRealmResource(FreeKingdomResource kind,Vector3 p,int amount)
        {
            if(realmWood==null){realmWood=FreeKingdomVegetationMeshes.Create(0,false);realmMeshes.Add(realmWood);}
            if(realmFood==null){realmFood=FreeKingdomResourceMeshes.Create(FreeKingdomResource.Food);realmMeshes.Add(realmFood);}
            bool wood=kind==FreeKingdomResource.Wood;
            var obj=Model("Local "+kind+" deposit",wood?realmWood:realmFood,p,transform);
            var node=obj.AddComponent<FreeKingdomResourceNode>();node.Initialize(kind,amount,wood ? .68f : 1.35f,null,false);return node;
        }
        public FreeKingdomCombatant CreateRealmBuilding(FreeKingdomSlot slot,FreeKingdomBuildingKind kind,Vector3 p)
        {
            var spec=FreeKingdomBuildingSpec.Get(kind);
            int key=1000+(int)kind;
            if(!realmBuildingMeshes.TryGetValue(key,out Mesh mesh))
            {mesh=FreeKingdomConstructionMeshes.Worksite(spec.Size);realmBuildingMeshes[key]=mesh;realmMeshes.Add(mesh);}
            var obj=Model(slot.name+" - Worksite",mesh,p,transform);
            obj.GetComponent<MeshRenderer>().sharedMaterial=buildingMaterial;
            var col=obj.AddComponent<BoxCollider>();col.center=Vector3.up;col.size=new Vector3(spec.Size.x,2,spec.Size.y);
            var actor=obj.AddComponent<FreeKingdomCombatant>();
            actor.Initialize(slot.team,160,false,true,spec.Size.magnitude*.5f,col);actor.AttachHealthBar(selectionMaterial);
            actors.Add(actor);return actor;
        }
        public void CompleteRealmBuilding(FreeKingdomSlot slot,FreeKingdomBuildingKind kind,FreeKingdomCombatant actor)
        {
            int key=slot.color*16+(int)kind;
            if(!realmBuildingMeshes.TryGetValue(key,out Mesh mesh))
            {mesh=FreeKingdomConstructionMeshes.Create(kind,TeamColor(slot));realmBuildingMeshes[key]=mesh;realmMeshes.Add(mesh);}
            actor.gameObject.name=slot.name+" - "+kind;
            actor.GetComponent<MeshFilter>().sharedMesh=mesh;
            if(actor.Pick is BoxCollider box)
            {box.center=Vector3.up*(kind==FreeKingdomBuildingKind.Farm ? .5f : 1.6f);box.size=new Vector3(box.size.x,kind==FreeKingdomBuildingKind.Farm?1:3.5f,box.size.z);}
            var explorer=FindAnyObjectByType<FreeKingdomPlayerView>();
            if(explorer!=null&&explorer.HasAvatar)
            {
                if(kind!=FreeKingdomBuildingKind.Farm)FreeKingdomExplorationGeometry.Attach(actor.gameObject,mesh,FreeKingdomCultureMeshes.IsCulture(kind));
                explorer.IgnorePicker(actor.Pick);
            }
            if(kind!=FreeKingdomBuildingKind.Wall)
                GetComponent<FreeKingdomDayCycle>()?.RegisterBuilding(actor.transform,FreeKingdomBuildingSpec.Get(kind).Size,FreeKingdomCultureMeshes.IsCulture(kind),kind==FreeKingdomBuildingKind.Farm);
        }
        public FreeKingdomResourceNode CreateRealmCrops(Transform parent)
        {
            if(realmCrops==null){realmCrops=FreeKingdomFarmCrops.Create();realmMeshes.Add(realmCrops);}
            var obj=Model("Local crops",realmCrops,parent.position,parent);
            var node=obj.AddComponent<FreeKingdomResourceNode>();node.Initialize(FreeKingdomResource.Food,240,4.3f,null,false);return node;
        }
        public void RegisterPlayerBuilding(FreeKingdomConstructionSite site)
        {
            if(player==null||site==null)return;
            int hp=site.Kind==FreeKingdomBuildingKind.Wall?270:site.Kind==FreeKingdomBuildingKind.Gate?350:
                site.Kind==FreeKingdomBuildingKind.Watchtower?320:site.Kind==FreeKingdomBuildingKind.Barracks?400:
                site.Kind==FreeKingdomBuildingKind.Farm?120:site.Kind==FreeKingdomBuildingKind.Temple?850:site.Kind==FreeKingdomBuildingKind.Vatadageya?520:220;
            var actor=site.gameObject.AddComponent<FreeKingdomCombatant>();
            actor.Initialize(player.team,hp,true,true,site.Radius,site.Pick);
            actor.Site=site;site.Combat=actor;
            actor.Destroyed=()=>construction.Destroyed(site);
            actor.AttachHealthBar(selectionMaterial);actors.Add(actor);
        }
        public void ActivateTower(FreeKingdomConstructionSite site)
        {
            if(site.Combat!=null&&site.Combat.Alive)
                site.gameObject.AddComponent<FreeKingdomWatchtower>().Initialize(site.Combat,this);
        }
        public FreeKingdomCombatant FindObstruction(FreeKingdomCombatant actor,FreeKingdomCombatant objective)
        {
            FreeKingdomCombatant best=null;float min=16f;
            foreach(var other in actors)
            {
                if(other==null||!other.Alive||other.Team==actor.Team||!other.Building||other==objective||other.Site==null)continue;
                float d=other.Site.DistanceTo(actor.transform.position);
                if(d<min){min=d;best=other;}
            }
            return best;
        }
        public bool ClearShot(FreeKingdomCombatant source,FreeKingdomCombatant target)
        {
            // Cheap horizontal cover test. Watchtowers fire over walls.
            if(source.Site!=null&&source.Site.Kind==FreeKingdomBuildingKind.Watchtower)return true;
            Vector3 start=source.transform.position,end=target.transform.position;
            int steps=Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(start,end)/.6f),2,40);
            foreach(var cover in actors)
            {
                if(cover==null||!cover.Alive||cover==source||cover==target||cover.Site==null)continue;
                var site=cover.Site;
                if(site.Kind!=FreeKingdomBuildingKind.Wall&&site.Kind!=FreeKingdomBuildingKind.Gate)continue;
                for(int i=1;i<steps;i++)if(site.Blocks(Vector3.Lerp(start,end,i/(float)steps)))return false;
            }
            return true;
        }
        private FreeKingdomFighter SpawnSoldier(FreeKingdomSlot slot,FreeKingdomMilitaryKind kind,Vector3 position,bool guard)
        {
            Color color=TeamColor(slot);
            if(!bodies.TryGetValue(slot.color,out Mesh body))
            {body=FreeKingdomSettlementMeshes.Villager(color);bodies[slot.color]=body;}
            int key=slot.color*3+(int)kind;
            if(!equipment.TryGetValue(key,out Mesh gear))
            {gear=FreeKingdomMilitaryMeshes.Equipment(kind,color);equipment[key]=gear;}
            bool mounted=kind==FreeKingdomMilitaryKind.Cavalry;
            if(mounted&&!horses.ContainsKey(slot.color))horses[slot.color]=FreeKingdomMilitaryMeshes.Horse(color);
            GameObject obj=Model(slot.name+" "+kind,mounted?horses[slot.color]:body,position,transform);
            Vector3 rider=position+Vector3.up*(mounted?1.43f:0);
            if(mounted)Model("Rider",body,rider,obj.transform);
            Model("Equipment",gear,rider,obj.transform);
            var collider=obj.AddComponent<CapsuleCollider>();
            collider.center=Vector3.up*(mounted?1.5f:.9f);collider.radius=mounted ? .65f : .35f;collider.height=mounted?3.4f:1.9f;
            var combat=obj.AddComponent<FreeKingdomCombatant>();
            combat.Initialize(slot.team,mounted?145:kind==FreeKingdomMilitaryKind.Infantry?100:65,
                slot.human,false,0,collider,slot.human?home.Inventory:null);
            combat.AttachHealthBar(selectionMaterial);actors.Add(combat);
            var motor=obj.AddComponent<FreeKingdomUnitMotor>();
            motor.Initialize(paths,selectionMaterial);
            if(mounted){motor.Speed=5.0f;motor.RingRadius=1.1f;combat.HealthBarHeight=3.7f;}
            var fighter=obj.AddComponent<FreeKingdomFighter>();
            fighter.Initialize(combat,motor,paths,this,kind,guard,position);
            if(slot.human)registerControlled(motor);
            return fighter;
        }
        public void RequestAid()=>warDirector?.RequestAid();
        public FreeKingdomFighter SpawnReinforcement(FreeKingdomSlot slot,FreeKingdomCombatant camp,FreeKingdomMilitaryKind kind)
        {
            if(camp==null||!camp.Alive||material==null)return null;
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6f;
                Vector3 p=camp.transform.position+new Vector3(Mathf.Cos(a)*8.2f,0,Mathf.Sin(a)*8.2f);
                if(!paths.Walkable(p))continue;
                bool clear=true;
                foreach(var actor in actors)
                {
                    if(actor==null||!actor.Alive)continue;
                    Vector3 d=p-actor.transform.position;d.y=0;
                    if(d.sqrMagnitude<1.2f*1.2f){clear=false;break;}
                }
                if(clear)return SpawnSoldier(slot,kind,paths.Ground(p),true);
            }
            return null;
        }
        public void RegisterVillager(FreeKingdomVillager villager)
        {
            if(villager==null||villager.GetComponent<FreeKingdomCombatant>()!=null)return;
            var actor=villager.gameObject.AddComponent<FreeKingdomCombatant>();
            actor.Initialize(villager.Team,40,true,false,0,villager.GetComponent<Collider>(),home.Inventory);
            actor.AttachHealthBar(selectionMaterial);actors.Add(actor);
        }
        public FreeKingdomCombatant FindNearbyEnemyUnit(FreeKingdomCombatant actor,float range)
        {
            if(PeacefulAge)return null;
            FreeKingdomCombatant best=null;float min=range*range;
            foreach(var enemy in actors)
            {
                if(enemy==null||!enemy.Alive||enemy.Team==actor.Team||enemy.Building)continue;
                Vector3 d=enemy.transform.position-actor.transform.position;d.y=0;
                if(d.sqrMagnitude<min){min=d.sqrMagnitude;best=enemy;}
            }
            return best;
        }
        public FreeKingdomCombatant FindHostile(FreeKingdomCombatant actor,float range)
        {
            if(PeacefulAge)return null;
            FreeKingdomCombatant best=null;float min=range*range;
            foreach(var enemy in actors)
            {
                if(enemy==null||!enemy.Alive||enemy.Team==actor.Team)continue;
                Vector3 d=enemy.transform.position-actor.transform.position;d.y=0;
                if(d.sqrMagnitude<min){min=d.sqrMagnitude;best=enemy;}
            }
            return best;
        }
        public FreeKingdomCombatant PickHostile(Ray ray,float max)
        {
            FreeKingdomCombatant best=null;
            if(player==null||PeacefulAge)return null;
            foreach(var actor in actors)
            {
                if(actor==null||!actor.Alive||actor.Team==player.team||actor.Pick==null)continue;
                if(actor.Pick.Raycast(ray,out RaycastHit hit,max)&&hit.distance<max){max=hit.distance;best=actor;}
            }
            return best;
        }
        public bool TryNextCamp(out Vector3 position,out string label)
        {
            for(int i=0;i<camps.Count;i++)
            {
                campIndex=(campIndex+1)%camps.Count;
                var c=camps[campIndex];
                if(c==null||!c.Alive)continue;
                position=c.transform.position;label=c.name+(c.Team==player.team?" (friendly)":" (hostile)")+" • "+warDirector.RealmSummary(c);return true;
            }
            position=Vector3.zero;label="No remaining local camps";return false;
        }
        private FreeKingdomConstructionSite Barracks()
        {
            foreach(var site in construction.Sites)
                if(site!=null&&site.Complete&&site.Kind==FreeKingdomBuildingKind.Barracks&&
                    (site.Combat==null||site.Combat.Alive))return site;
            return null;
        }
        public void Train(FreeKingdomMilitaryKind kind)
        {
            if(material==null||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return;
            if(kind==FreeKingdomMilitaryKind.Cavalry&&(progression==null||progression.Age<2))
            {hud.SetStatus("Cavalry requires Kingdom Age");return;}
            if(Barracks()==null){hud.SetStatus("Complete a Barracks first");return;}
            if(trainingQueue.Count>=5){hud.SetStatus("Military queue full (5)");return;}
            var inv=home.Inventory;
            if(inv.Population+trainingQueue.Count>=inv.HousingCapacity)
            {hud.SetStatus("Housing full — build another House");return;}
            var order=new TrainingOrder{Kind=kind,
                Food=kind==FreeKingdomMilitaryKind.Cavalry?80:kind==FreeKingdomMilitaryKind.Infantry?45:35,
                Wood=kind==FreeKingdomMilitaryKind.Archer?25:0,
                Gold=kind==FreeKingdomMilitaryKind.Cavalry?40:kind==FreeKingdomMilitaryKind.Infantry?15:0};
            if(!inv.TrySpend(order.Food,order.Wood,0,order.Gold))
            {hud.SetStatus("Need "+order.Food+"F "+order.Wood+"W "+order.Gold+"G");return;}
            trainingQueue.Enqueue(order);hud.SetStatus("Queued "+kind+" ("+trainingQueue.Count+"/5)");
            if(training==null)training=StartCoroutine(TrainingRoutine());
        }
        private bool TrySpawn(TrainingOrder order)
        {
            var inv=home.Inventory;
            if(inv.Population>=inv.HousingCapacity)return false;
            var barracks=Barracks();if(barracks==null)return false;
            for(int ring=0;ring<3;ring++)for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                Vector3 p=barracks.Approach(new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),1.5f+ring*2f);
                if(!paths.Walkable(p))continue;
                bool clear=true;
                foreach(var actor in actors)
                {
                    if(actor==null||!actor.Alive||actor.Building)continue;
                    Vector3 d=actor.transform.position-p;d.y=0;
                    if(d.sqrMagnitude<1.4f*1.4f){clear=false;break;}
                }
                if(!clear)continue;
                if(inv.TryIncreasePopulation(1))
                {SpawnSoldier(player,order.Kind,paths.Ground(p),false);return true;}
                return false;
            }
            return false;
        }
        private IEnumerator TrainingRoutine()
        {
            while(trainingQueue.Count>0)
            {
                var order=trainingQueue.Peek();
                bool ready=false;
                float remaining=order.Kind==FreeKingdomMilitaryKind.Cavalry?12f:order.Kind==FreeKingdomMilitaryKind.Infantry?6f:8f;
                hud.SetStatus("Training "+order.Kind+" ("+trainingQueue.Count+" queued)");
                while(remaining>0&&Barracks()!=null)
                {
                    if(GameManager.Instance!=null&&GameManager.Instance.CurrentState==GameState.Playing)remaining-=Time.deltaTime;
                    yield return null;
                }
                float wait=12f;
                while(Barracks()!=null&&wait>0)
                {
                    if(GameManager.Instance!=null&&GameManager.Instance.CurrentState==GameState.Playing)
                    {
                        if(TrySpawn(order)){ready=true;break;}
                        hud.SetStatus("Training exit or housing blocked — retrying");
                    }
                    float retry=1f;
                    while(retry>0)
                    {
                        if(GameManager.Instance!=null&&GameManager.Instance.CurrentState==GameState.Playing)
                        {retry-=Time.deltaTime;wait-=Time.deltaTime;}
                        yield return null;
                    }
                }
                trainingQueue.Dequeue();
                if(!ready)
                {
                    var inv=home.Inventory;
                    inv.Add(FreeKingdomResource.Food,order.Food);inv.Add(FreeKingdomResource.Wood,order.Wood);
                    inv.Add(FreeKingdomResource.Gold,order.Gold);
                }
                hud.SetStatus(ready?order.Kind+" ready":"Training blocked — resources refunded");
                yield return null;
            }
            training=null;
        }
        private void OnDestroy()
        {
            foreach(var m in horses.Values)if(m!=null)Destroy(m);
            foreach(var m in realmMeshes)if(m!=null)Destroy(m);
            foreach(var m in bodies.Values)if(m!=null)Destroy(m);
            foreach(var m in buildings.Values)if(m!=null)Destroy(m);
            foreach(var m in equipment.Values)if(m!=null)Destroy(m);
            if(material!=null)Destroy(material);
            if(buildingMaterial!=null)Destroy(buildingMaterial);
        }
    }
}
