using System.Collections;
using System.Collections.Generic;
using Ceylon.Core;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    public sealed class FreeKingdomUnitControl : MonoBehaviour
    {
        private Camera view;
        private TerrainCollider ground;
        private FreeKingdomGroundPaths paths;
        private FreeKingdomGameplayHud hud;
        private FreeKingdomPlayerView playerView;
        private Material ringMaterial;
        private FreeKingdomResourceField resourceField;
        private Collider homeCollider;
        private readonly List<FreeKingdomUnitMotor> units=new List<FreeKingdomUnitMotor>();
        private readonly List<FreeKingdomUnitMotor> selected=new List<FreeKingdomUnitMotor>();
        private Vector2 dragStart;
        private bool dragging,playerSelected;
        private FreeKingdomMinimap minimap;
        private float jobClock;
        private Coroutine moveCommand,recruitOrder;
        private FreeKingdomConstructionController construction;
        private FreeKingdomInitialSettlement homeSettlement;
        private FreeKingdomMilitarySystem military;
        private int formation;
        private readonly Dictionary<FreeKingdomConstructionSite,FreeKingdomVillager> monks=new Dictionary<FreeKingdomConstructionSite,FreeKingdomVillager>();
        internal FreeKingdomResourceNode FindNextWood(Vector3 from)
        {
            FreeKingdomResourceNode best=null;float distance=float.MaxValue;
            foreach(var n in resourceField.Nodes)
            {
                if(n==null||n.Depleted||n.Kind!=FreeKingdomResource.Wood)continue;
                float d=(n.transform.position-from).sqrMagnitude;
                if(d<distance){distance=d;best=n;}
            }
            return best;
        }
        private void OpenMonastery(FreeKingdomConstructionSite site)
        {
            monks.TryGetValue(site,out var resident);
            hud.OpenMonastery(site.Kind,resident!=null,()=> {
                if(site==null||!site.Complete){hud.ShowCategories();return;}
                monks.TryGetValue(site,out var existing);
                if(existing!=null)
                {
                    ClearSelection();var motor=existing.GetComponent<FreeKingdomUnitMotor>();
                    if(motor!=null){Add(motor);hud.SetSelected(1);RefreshSelectionMenu();view.GetComponent<FreeKingdomRTSCamera>()?.FocusOn(existing.transform.position);}
                    return;
                }
                var inv=homeSettlement.Inventory;
                if(inv.Population>=inv.HousingCapacity){hud.SetStatus("Build a house for more population");return;}
                for(int i=0;i<12;i++)
                {
                    float a=i*Mathf.PI/6;
                    Vector3 point=site.Approach(new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),1.6f);
                    if(!paths.Walkable(point))continue;
                    bool clear=true;
                    foreach(var u in units)if(u!=null&&(u.transform.position-point).sqrMagnitude<1.2f){clear=false;break;}
                    if(!clear)continue;
                    var monk=homeSettlement.Recruit(paths.Ground(point),FreeKingdomProfession.BuddhistMonk);
                    if(monk==null)break;
                    monks[site]=monk;AttachVillager(monk);
                    monk.gameObject.AddComponent<FreeKingdomMonasticLife>().Initialize(site,monk.GetComponent<FreeKingdomUnitMotor>(),paths);
                    OpenMonastery(site);hud.SetStatus("Buddhist monk resident");return;
                }
                hud.SetStatus("No clear place for a resident");
            });
        }
        private string CycleFormation()
        {
            formation=(formation+1)%3;
            string name=formation==0?"Ranks":formation==1?"Line":"Column";
            hud.SetStatus("Formation: "+name);return name;
        }

        public void Initialize(FreeKingdomInitialSettlement settlement,Terrain terrain,FreeKingdomWaterSystem water,
            Camera camera,FreeKingdomSetup setup)
        {
            view=camera;ground=terrain.GetComponent<TerrainCollider>();
            homeCollider=settlement.Shelter.GetComponent<BoxCollider>();
            paths=new FreeKingdomGroundPaths(terrain,water,homeCollider);
            resourceField=gameObject.AddComponent<FreeKingdomResourceField>();
            resourceField.Initialize(terrain,water,settlement.Site);
            paths.SetResources(resourceField.Nodes);
            Shader shader=Resources.Load<Shader>("FreeKingdom/Settlement/SelectionRing");
            if(shader==null||!shader.isSupported){Debug.LogWarning("[CEYLON] Selection ring shader unavailable.");return;}
            ringMaterial=new Material(shader);
            homeSettlement=settlement;
            hud=new FreeKingdomGameplayHud(transform,setup,settlement.Inventory);
            GetComponent<FreeKingdomDayCycle>()?.BindHud(hud);
            construction=gameObject.AddComponent<FreeKingdomConstructionController>();
            construction.Initialize(paths,resourceField,settlement,ground,view,hud,setup);
            paths.SetBuildings(construction.Sites);
            var progression=gameObject.AddComponent<FreeKingdomProgression>();
            progression.Initialize(settlement.Inventory,construction,hud);
            military=gameObject.AddComponent<FreeKingdomMilitarySystem>();
            paths.SetCombatants(military.Actors);
            military.Initialize(setup,paths,settlement,construction,hud,ringMaterial,unit=>units.Add(unit),progression);
            construction.SetMilitary(military,progression);
            foreach(var villager in settlement.Villagers)AttachVillager(villager);
            hud.AddKingdomCommands(construction.Begin,RequestRecruit,military.Train,
                ()=>view.GetComponent<FreeKingdomRTSCamera>()?.FocusOn(settlement.Site),ScoutCamp,military.RequestAid,progression.Advance,progression.ResearchTools,progression.ResearchArms,CycleFormation);
            playerView=view.gameObject.AddComponent<FreeKingdomPlayerView>();
            playerView.Initialize(settlement,paths,setup,hud,()=>{
                construction.CancelPlacement();
                dragging=false;hud.SetDrag(dragStart,dragStart,false);
                ClearSelection();
            });
            gameObject.AddComponent<FreeKingdomLivingEnvironment>().Initialize(terrain,water,view,view.GetComponent<FreeKingdomRTSCamera>(),playerView,setup,paths);
            gameObject.AddComponent<FreeKingdomWildlife>().Initialize(terrain,water,view,view.GetComponent<FreeKingdomRTSCamera>(),playerView,paths,settlement.Site);
            minimap=gameObject.AddComponent<FreeKingdomMinimap>();
            minimap.Initialize(terrain,water,view.GetComponent<FreeKingdomRTSCamera>(),playerView,hud,settlement.Site,units,
                ()=>playerSelected,point=>TeleportSelected(point,true));
            Debug.Log("[CEYLON] RTS unit controls ready: left click / drag, Shift add, right click move.");
        }

        private void AttachVillager(FreeKingdomVillager villager)
        {
            if(villager==null||!villager.IsHumanControlled)return;
            var motor=villager.gameObject.AddComponent<FreeKingdomUnitMotor>();
            motor.Initialize(paths,ringMaterial);units.Add(motor);
            if(villager.Profession==FreeKingdomProfession.Builder)
                villager.gameObject.AddComponent<FreeKingdomBuilder>().Initialize(motor,paths,villager.UnitId);
            else if(villager.Profession!=FreeKingdomProfession.BuddhistMonk)
            {
                var gatherer=villager.gameObject.AddComponent<FreeKingdomGatherer>();
                gatherer.Initialize(motor,paths,homeSettlement,villager.UnitId);
                gatherer.SetConstruction(construction);
                if(villager.Profession==FreeKingdomProfession.Farmer)construction.AssignNewFarmer(gatherer);
                else if(villager.Profession==FreeKingdomProfession.Fisherman&&resourceField.FishingSpot!=null)
                    gatherer.Assign(resourceField.FishingSpot);
                else if(villager.Profession==FreeKingdomProfession.Woodcutter)
                {var tree=FindNextWood(villager.transform.position);if(tree!=null)gatherer.Assign(tree);}
            }
            military.RegisterVillager(villager);
        }
        private void ScoutCamp()
        {
            if(military.TryNextCamp(out Vector3 point,out string label))
                view.GetComponent<FreeKingdomRTSCamera>()?.FocusOn(point);
            hud.SetStatus(label);
        }
        private void RequestRecruit(FreeKingdomProfession profession)
        {
            if(recruitOrder!=null){hud.SetStatus("A villager is already training");return;}
            var capital=homeSettlement.Shelter.GetComponent<FreeKingdomCombatant>();
            if(capital==null||!capital.Alive)return;
            if(profession==FreeKingdomProfession.Fisherman&&(resourceField.FishingSpot==null||resourceField.FishingSpot.Depleted))
            {hud.SetStatus("No available shoreline fishing spot within 300m");return;}
            var inv=homeSettlement.Inventory;
            if(inv.Population>=inv.HousingCapacity){hud.SetStatus("Build a house first");return;}
            if(inv.Food<50){hud.SetStatus("Not enough food");return;}
            if(GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return;
            recruitOrder=StartCoroutine(RecruitRoutine(profession));
        }
        private IEnumerator RecruitRoutine(FreeKingdomProfession profession)
        {
            hud.SetStatus("Training "+FreeKingdomProfessions.Name(profession)+"...");
            float seconds=5f;
            while(seconds>0)
            {
                if(GameManager.Instance!=null&&GameManager.Instance.CurrentState==GameState.Playing)seconds-=Time.deltaTime;
                yield return null;
            }
            var inv=homeSettlement.Inventory;
            bool recruited=false;
            for(int j=0;j<12;j++)
            {
                float a=j*Mathf.PI*2/12;
                Vector3 p=homeSettlement.Site+new Vector3(Mathf.Cos(a)*5.7f,0,Mathf.Sin(a)*5.7f);
                if(!paths.Walkable(p))continue;
                bool clear=true;
                foreach(var worker in homeSettlement.Villagers)
                {
                    if(worker==null)continue;
                    Vector3 delta=worker.transform.position-p;delta.y=0;
                    if(delta.sqrMagnitude<1.0f){clear=false;break;}
                }
                if(!clear)continue;
                if(inv.Population>=inv.HousingCapacity||!inv.TrySpend(50,0,0,0))break;
                var villager=homeSettlement.Recruit(paths.Ground(p),profession);
                if(villager!=null){AttachVillager(villager);recruited=true;}
                else inv.Add(FreeKingdomResource.Food,50);
                break;
            }
            hud.SetStatus(recruited?FreeKingdomProfessions.Name(profession)+" ready":"Recruitment blocked; no food spent");
            recruitOrder=null;
        }
        private bool OnHud(Vector2 p)=>hud!=null&&hud.IsOverHud(p);
        private void Update()
        {
            if(view==null||hud==null||ground==null||GameManager.Instance==null||
               GameManager.Instance.CurrentState!=GameState.Playing)
            {
                if(dragging&&hud!=null)hud.SetDrag(dragStart,dragStart,false);
                dragging=false;return;
            }
            units.RemoveAll(unit=>unit==null);
            if(selected.RemoveAll(unit=>unit==null)>0)
            {
                hud.SetSelected(selected.Count);
                RefreshSelectionMenu();
            }
            jobClock-=Time.deltaTime;
            if(jobClock<=0)
            {
                jobClock=.5f;
                int workers=0;
                if(homeSettlement!=null)
                    foreach(var villager in homeSettlement.Villagers)
                    {
                        if(villager==null)continue;
                        var identity=villager.GetComponent<FreeKingdomCombatant>();
                        if(identity==null||identity.Alive)workers++;
                    }
                hud.SetVillagerCount(workers);
                if(selected.Count==1&&selected[0]!=null)
                {
                    var u=selected[0];var b=u.GetComponent<FreeKingdomBuilder>();var g=u.GetComponent<FreeKingdomGatherer>();
                    var f=u.GetComponent<FreeKingdomFighter>();
                    string job=b!=null&&b.Busy?b.JobStatus:g!=null&&g.Busy?g.JobStatus:
                        f!=null?f.JobStatus:u.HasRoute?"Moving":"Idle";
                    var worker=u.GetComponent<FreeKingdomVillager>();
                    if(worker!=null)hud.SetProfessionDetails(worker.Profession,worker.Profession==FreeKingdomProfession.BuddhistMonk?(u.HasRoute?"Walking":"Monastic resident"):job);
                    else hud.SetSelectionDetails((f!=null?f.Kind.ToString():"Unit")+" • "+job);
                }
                else if(selected.Count>1)hud.SetSelected(selected.Count);
            }
            if(playerView!=null&&playerView.BlocksStrategyInput)return;
            Vector2 pointer;bool down,up,right,shift,escape,rotate;
#if ENABLE_INPUT_SYSTEM
            var mouse=Mouse.current;var keyboard=Keyboard.current;
            if(mouse==null)return;
            pointer=mouse.position.ReadValue();
            down=mouse.leftButton.wasPressedThisFrame;up=mouse.leftButton.wasReleasedThisFrame;
            right=mouse.rightButton.wasPressedThisFrame;
            shift=keyboard!=null&&(keyboard.leftShiftKey.isPressed||keyboard.rightShiftKey.isPressed);
            escape=keyboard!=null&&keyboard.escapeKey.wasPressedThisFrame;
            rotate=keyboard!=null&&keyboard.rKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            pointer=Input.mousePosition;down=Input.GetMouseButtonDown(0);up=Input.GetMouseButtonUp(0);
            right=Input.GetMouseButtonDown(1);shift=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
            escape=Input.GetKeyDown(KeyCode.Escape);rotate=Input.GetKeyDown(KeyCode.R);
#else
            return;
#endif
            if(construction!=null&&construction.IsPlacing)
            {
                if(escape||right){construction.CancelPlacement();return;}
                if(rotate)construction.Rotate();
                construction.Preview(pointer,OnHud(pointer));
                if(down&&!OnHud(pointer))
                {
                    if(moveCommand!=null){StopCoroutine(moveCommand);moveCommand=null;}
                    construction.Place(selected,shift);
                }
                return;
            }
            if(escape)
            {
                dragging=false;hud.SetDrag(dragStart,pointer,false);ClearSelection();return;
            }
            if(down&&!OnHud(pointer)){dragStart=pointer;dragging=true;}
            if(dragging)
            {
                hud.SetDrag(dragStart,pointer,(pointer-dragStart).sqrMagnitude>36f);
                if(up)
                {
                    SelectFromScreen(dragStart,pointer,shift);
                    dragging=false;hud.SetDrag(dragStart,pointer,false);
                }
            }
            if(right&&!dragging&&!OnHud(pointer))Command(pointer);
        }
        private void ClearSelection()
        {
            foreach(var unit in selected)if(unit!=null)unit.Select(false);
            selected.Clear();playerSelected=false;playerView?.Select(false);hud.SetSelected(0);hud.ShowCategories();
        }
        private void RefreshSelectionMenu()
        {
            if(selected.Count==0){hud.ShowCategories();return;}
            bool builder=selected.Exists(unit=>unit!=null&&unit.GetComponent<FreeKingdomBuilder>()!=null);
            hud.ShowUnitSelection(builder);
        }
        private void Add(FreeKingdomUnitMotor unit)
        {
            if(!selected.Contains(unit)){selected.Add(unit);unit.Select(true);}
        }
        private void SelectFromScreen(Vector2 a,Vector2 b,bool add)
        {
            if(!add)ClearSelection();
            bool box=(a-b).sqrMagnitude>36f;
            if(box)
            {
                if(playerSelected)ClearSelection();
                Rect r=Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),
                    Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
                foreach(var u in units)
                {
                    if(u==null)continue;
                    Vector3 p=view.WorldToScreenPoint(u.transform.position+Vector3.up*.9f);
                    if(p.z>0&&r.Contains(new Vector2(p.x,p.y)))Add(u);
                }
            }
            else
            {
                // A click on the main house opens role recruitment unless it hits a unit in front.
                Ray ray=view.ScreenPointToRay(new Vector3(b.x,b.y,0));
                float playerLimit=ground.Raycast(ray,out RaycastHit pickGround,view.farClipPlane)?pickGround.distance:view.farClipPlane;
                if(playerView!=null&&playerView.Pick(ray,b,playerLimit))
                {
                    ClearSelection();playerSelected=true;playerView.Select(true);
                    hud.SetSelectionDetails("Player • Explorer");
                    hud.SetStatus("Right click dry ground or water to teleport Player");
                    return;
                }
                if(playerSelected)ClearSelection();
                if(homeCollider!=null&&homeCollider.Raycast(ray,out RaycastHit home,view.farClipPlane))
                {
                    bool unitInFront=false;
                    foreach(var u in units)
                    {
                        if(u==null)continue;
                        var pick=u.GetComponent<Collider>();
                        if(pick!=null&&pick.Raycast(ray,out _,home.distance)){unitInFront=true;break;}
                    }
                    if(!unitInFront)
                    {ClearSelection();hud.OpenRecruitment();hud.SetStatus("Main House • Choose a profession");return;}
                }
                Physics.SyncTransforms();
                float max=ground.Raycast(ray,out RaycastHit groundHit,view.farClipPlane)?groundHit.distance:view.farClipPlane;
                var site=construction!=null?construction.Pick(ray,max):null;
                if(site!=null&&site.Pick!=null&&site.Pick.Raycast(ray,out RaycastHit siteHit,max))
                {
                    bool unitInFront=false;
                    foreach(var u in units)
                    {
                        if(u==null)continue;
                        var pick=u.GetComponent<Collider>();
                        if(pick!=null&&pick.Raycast(ray,out _,siteHit.distance)){unitInFront=true;break;}
                    }
                    if(!unitInFront)
                    {
                        ClearSelection();
                        if(site.Complete&&site.Kind==FreeKingdomBuildingKind.Barracks)hud.OpenMilitaryRecruitment();
                        else if(site.Complete&&(site.Kind==FreeKingdomBuildingKind.Temple||site.Kind==FreeKingdomBuildingKind.Vatadageya))OpenMonastery(site);
                        else hud.ShowBuildingDetails(site.Kind);
                        hud.SetStatus(site.Complete?"Construction complete":"Under construction");
                        return;
                    }
                }
                FreeKingdomUnitMotor best=null;
                float distance=18f*18f;
                foreach(var u in units)
                {
                    if(u==null)continue;
                    Vector3 p=view.WorldToScreenPoint(u.transform.position+Vector3.up*.9f);
                    float d=(new Vector2(p.x,p.y)-b).sqrMagnitude;
                    if(p.z>0&&d<distance){distance=d;best=u;}
                }
                if(best!=null)Add(best);
            }
            hud.SetSelected(selected.Count);
            RefreshSelectionMenu();
            hud.SetStatus(selected.Count>0?"Right click resource, hostile target, or ground":"Left click / drag to select");
        }
        private void Command(Vector2 p)
        {
            Physics.SyncTransforms();
            Ray ray=view.ScreenPointToRay(new Vector3(p.x,p.y,0));
            bool hasGround=ground.Raycast(ray,out RaycastHit hit,view.farClipPlane);
            float maxDistance=hasGround?hit.distance:view.farClipPlane;
            if(playerSelected)
            {
                if(!hasGround){hud.SetStatus("Choose a valid point on the map");return;}
                TeleportSelected(hit.point);return;
            }
            if(selected.Count==0)
            {
                var site=construction!=null?construction.Pick(ray,maxDistance):null;
                if(site!=null&&site.Complete&&site.Kind==FreeKingdomBuildingKind.Gate)construction.ToggleGate(site);
                else if(site!=null&&site.FarmResource!=null&&site.FarmResource.Paddy!=null)
                    hud.SetStatus("Rice paddy • "+site.FarmResource.Paddy.State+" • "+site.FarmResource.Remaining+" food ready");
                else if(site!=null&&site.Combat!=null)hud.SetStatus(site.Kind+" HP "+site.Combat.Health+"/"+site.Combat.MaxHealth);
                return;
            }
            var enemy=military!=null?military.PickHostile(ray,maxDistance):null;
            if(enemy!=null)
            {
                if(moveCommand!=null){StopCoroutine(moveCommand);moveCommand=null;}
                construction?.CancelPendingAssignments();
                int issued=0;
                foreach(var unit in selected)
                {
                    if(unit==null)continue;
                    var fighter=unit.GetComponent<FreeKingdomFighter>();
                    if(fighter!=null&&fighter.Attack(enemy))issued++;
                }
                hud.SetStatus(issued>0?"Attacking "+enemy.name+" • HP "+enemy.Health+"/"+enemy.MaxHealth:
                    "Select trained soldiers to attack");
                return;
            }
            RaycastHit home=default;
            bool homeHit=homeCollider!=null&&homeCollider.Raycast(ray,out home,maxDistance);
            if(homeHit)maxDistance=home.distance;
            var target=resourceField!=null?resourceField.Pick(ray,maxDistance):null;
            var building=construction!=null?construction.Pick(ray,maxDistance):null;
            if(building!=null&&!building.Complete)
            {
                if(moveCommand!=null){StopCoroutine(moveCommand);moveCommand=null;}
                construction.AssignBuilders(building,selected);return;
            }
            if(building!=null&&building.Complete&&building.Kind==FreeKingdomBuildingKind.Farm)
            {
                target=building.FarmResource;
                if(target==null){hud.SetStatus("Farm crops unavailable");return;}
            }
            if(building!=null&&building.Complete&&target==null&&building.Kind!=FreeKingdomBuildingKind.Storehouse)
            {hud.SetStatus(building.Kind+" completed");return;}
            bool storehouse=building!=null&&building.Complete&&building.Kind==FreeKingdomBuildingKind.Storehouse;
            construction?.CancelPendingAssignments();
            if(target!=null||homeHit||storehouse)
            {
                if(moveCommand!=null)StopCoroutine(moveCommand);
                moveCommand=StartCoroutine(IssueGather(new List<FreeKingdomUnitMotor>(selected),target));
                return;
            }
            if(!hasGround){hud.SetStatus("No valid ground at this location");return;}
            if(!paths.Walkable(hit.point)){hud.SetStatus("Blocked: water, building or steep terrain");return;}
            if(moveCommand!=null)StopCoroutine(moveCommand);
            moveCommand=StartCoroutine(IssueMove(new List<FreeKingdomUnitMotor>(selected),hit.point));
        }
        private void TeleportSelected(Vector3 point,bool fromMap=false)
        {
            if((!fromMap&&!playerSelected)||playerView==null||!playerView.CanMapTravel||construction!=null&&construction.IsPlacing)return;
            if(playerView.TryTeleport(point))
            {
                if(!playerView.IsExploring)view.GetComponent<FreeKingdomRTSCamera>()?.FocusOn(playerView.PlayerPosition);
                hud.SetStatus("Player teleported • Press V to explore");
            }
            else hud.SetStatus("Player destination blocked: choose open land or water");
        }
        private IEnumerator IssueGather(List<FreeKingdomUnitMotor> targets,FreeKingdomResourceNode node)
        {
            int issued=0;
            yield return null;
            foreach(var unit in targets)
            {
                if(GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)
                {moveCommand=null;yield break;}
                if(unit==null)continue;
                var gatherer=unit.GetComponent<FreeKingdomGatherer>();
                if(gatherer!=null&&(node!=null?gatherer.Assign(node):gatherer.Deliver()))issued++;
                yield return null;
            }
            hud.SetStatus(issued==0?"No suitable profession, or field already assigned":
                node!=null&&node.IsFarm?"Farmer assigned to rice paddy":
                node!=null?"Gathering "+node.Kind+" ("+node.Remaining+" remaining)":"Delivering carried resources");
            moveCommand=null;
        }
        private IEnumerator IssueMove(List<FreeKingdomUnitMotor> targets,Vector3 destination)
        {
            int issued=0,count=targets.Count;
            hud.SetStatus("Finding routes...");
            yield return null;
            Vector3 centroid=Vector3.zero;int alive=0;
            foreach(var unit in targets)if(unit!=null){centroid+=unit.transform.position;alive++;}
            if(alive>0)centroid/=alive;else{moveCommand=null;yield break;}
            Vector3 forward=destination-centroid;forward.y=0;
            if(forward.sqrMagnitude<.01f)forward=Vector3.forward;else forward.Normalize();
            Vector3 side=Vector3.Cross(Vector3.up,forward);
            int columns=formation==0?Mathf.CeilToInt(Mathf.Sqrt(count)):formation==1?count:1;
            int rows=Mathf.CeilToInt(count/(float)columns);
            for(int i=0;i<count;i++)
            {
                if(GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)
                { moveCommand=null;yield break; }
                if(targets[i]==null)continue;
                // Grid slots face the direction of travel; cavalry uses the same generous spacing.
                int row=i/columns,col=i%columns;
                int rowCount=Mathf.Min(columns,count-row*columns);
                Vector3 goal=destination+side*((col-(rowCount-1)*.5f)*2.0f)-forward*((row-(rows-1)*.5f)*2.0f);
                targets[i].GetComponent<FreeKingdomFighter>()?.Cancel();
                targets[i].GetComponent<FreeKingdomBuilder>()?.Cancel();
                targets[i].GetComponent<FreeKingdomGatherer>()?.Cancel();
                targets[i].GetComponent<FreeKingdomMonasticLife>()?.Suspend();
                if(targets[i].MoveTo(goal))issued++;
                else
                {
                    // Nearby alternate slots preserve the order when a formation cell is blocked.
                    for(int k=0;k<4;k++)
                    {
                        float a=(i+k*2)*Mathf.PI*.25f;
                        Vector3 alternate=goal+new Vector3(Mathf.Cos(a)*2f,0,Mathf.Sin(a)*2f);
                        if(paths.Walkable(alternate)&&targets[i].MoveTo(alternate)){issued++;break;}
                    }
                }
                yield return null;
            }
            hud.SetStatus(issued==0?"No reachable route: try a closer point":
                issued==count?"Moving "+issued+" unit(s)":"Moving "+issued+" / "+count+"; some routes blocked");
            moveCommand=null;
        }
        private void OnDestroy()
        {
            GetComponent<FreeKingdomDayCycle>()?.UnbindHud(hud);
            hud?.Dispose();
            if(ringMaterial!=null)Destroy(ringMaterial);
        }
    }
}
