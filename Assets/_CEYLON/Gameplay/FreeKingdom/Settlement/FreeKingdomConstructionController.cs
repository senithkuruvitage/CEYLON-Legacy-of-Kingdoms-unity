using System.Collections;
using System.Collections.Generic;
using Ceylon.Core;
using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    internal sealed class FreeKingdomConstructionController : MonoBehaviour
    {
        private readonly List<FreeKingdomConstructionSite> sites=new List<FreeKingdomConstructionSite>();
        private readonly Dictionary<FreeKingdomBuildingKind,Mesh> meshes=new Dictionary<FreeKingdomBuildingKind,Mesh>();
        private FreeKingdomGroundPaths paths;
        private FreeKingdomResourceField resources;
        private FreeKingdomInitialSettlement settlement;
        private FreeKingdomGameplayHud hud;
        private TerrainCollider ground;
        private Camera view;
        private Material ghostMaterial,siteMaterial,completeMaterial,progressMaterial;
        private GameObject ghost;
        private MeshFilter ghostMesh;
        private FreeKingdomBuildingSpec pending;
        private bool valid;
        private string reason;
        private Vector3 target;
        private const float BuildRadius=120f;
        private float highest,foundationDepth;
        private string lastPlacementMessage;
        private readonly List<FreeKingdomUnitMotor> chainWorkers=new List<FreeKingdomUnitMotor>();
        private FreeKingdomMilitarySystem military;
        private Mesh openGate;
        private Quaternion rotation=Quaternion.identity;
        private Vector2 Footprint=>Mathf.Abs(rotation.eulerAngles.y%180f-90f)<1f?
            new Vector2(pending.Size.y,pending.Size.x):pending.Size;
        public void SetMilitary(FreeKingdomMilitarySystem system,FreeKingdomProgression age){military=system;}
        public void Rotate()
        {
            if(pending==null)return;
            rotation=Quaternion.Euler(0,rotation.eulerAngles.y+90f,0);
            ghost.transform.rotation=rotation;valid=false;
        }
        private Vector3 SnapFortification(Vector3 point)
        {
            if(pending.Kind!=FreeKingdomBuildingKind.Wall&&pending.Kind!=FreeKingdomBuildingKind.Gate)return point;
            Vector3 best=point;float closest=1.5f*1.5f;
            foreach(var s in sites)
            {
                if(s==null||(s.Kind!=FreeKingdomBuildingKind.Wall&&s.Kind!=FreeKingdomBuildingKind.Gate))continue;
                if(Mathf.Abs(Vector3.Dot(rotation*Vector3.right,s.transform.right))<.99f)continue;
                foreach(int sign in new[]{-1,1})
                {
                    Vector3 candidate=s.transform.position+s.transform.right*sign*6.82f;
                    Vector3 d=candidate-point;d.y=0;
                    if(d.sqrMagnitude<closest){closest=d.sqrMagnitude;best=candidate;}
                }
            }
            return paths.Ground(best);
        }
        public void Destroyed(FreeKingdomConstructionSite site)
        {
            sites.Remove(site);
            if(site.Complete&&site.Kind==FreeKingdomBuildingKind.House)settlement.Inventory.RemoveHousing(5);
            hud.SetStatus(site.Kind+" destroyed");
        }
        public void ToggleGate(FreeKingdomConstructionSite site)
        {
            if(site==null||!site.Complete||site.Kind!=FreeKingdomBuildingKind.Gate)return;
            if(site.GateOpen&&military!=null)
                foreach(var actor in military.Actors)
                {
                    if(actor==null||!actor.Alive||actor.Building)continue;
                    if(site.DistanceTo(actor.transform.position)<.8f){hud.SetStatus("Gate blocked by a unit");return;}
                }
            site.ToggleGate(meshes[FreeKingdomBuildingKind.Gate],openGate);
            hud.SetStatus(site.GateOpen?"Gate opened — all units may pass":"Gate closed");
        }
        public bool IsPlacing=>pending!=null;
        public IReadOnlyList<FreeKingdomConstructionSite> Sites=>sites;
        public void Initialize(FreeKingdomGroundPaths nav,FreeKingdomResourceField field,FreeKingdomInitialSettlement home,
            TerrainCollider collider,Camera camera,FreeKingdomGameplayHud panel,FreeKingdomSetup setup)
        {
            paths=nav;resources=field;settlement=home;ground=collider;view=camera;hud=panel;
            Shader preview=Resources.Load<Shader>("FreeKingdom/Settlement/BuildingPreview");
            Shader solid=Resources.Load<Shader>("FreeKingdom/Settlement/SettlementPrototype");
            Shader progress=Resources.Load<Shader>("FreeKingdom/Settlement/SelectionRing");
            if(preview==null||solid==null||progress==null||!preview.isSupported||!solid.isSupported||!progress.isSupported)
            {Debug.LogWarning("[CEYLON] Building shaders unavailable.");return;}
            ghostMaterial=new Material(preview);siteMaterial=new Material(preview);
            siteMaterial.SetColor("_Tint",new Color(.82f,.56f,.21f,.72f));
            completeMaterial=new Material(solid);
            FreeKingdomBuildingSurfaces.Apply(completeMaterial);progressMaterial=new Material(progress);
            Color team=new Color(.07f,.25f,.85f);
            foreach(var slot in setup.kingdoms)if(slot.human&&ColorUtility.TryParseHtmlString(slot.colorHex,out Color selected))team=selected;
            foreach(FreeKingdomBuildingKind kind in System.Enum.GetValues(typeof(FreeKingdomBuildingKind)))
                meshes[kind]=FreeKingdomConstructionMeshes.Create(kind,team);
            openGate=FreeKingdomConstructionMeshes.OpenGate(team);
            ghost=new GameObject("Placement Preview");
            ghost.transform.SetParent(transform,false);
            ghostMesh=ghost.AddComponent<MeshFilter>();
            ghost.AddComponent<MeshRenderer>().sharedMaterial=ghostMaterial;
            ghost.SetActive(false);
        }
        public void Begin(FreeKingdomBuildingKind kind)
        {
            if(ghost==null||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return;
            lastPlacementMessage=null;chainWorkers.Clear();pending=FreeKingdomBuildingSpec.Get(kind);valid=false;rotation=Quaternion.identity;ghost.transform.rotation=rotation;
            ghostMesh.sharedMesh=meshes[kind];ghost.SetActive(false);
            hud.SetStatus("Place "+kind+" within the starter area • Right click to cancel");
        }
        public void CancelPlacement()
        {
            if(pending==null)return;
            pending=null;valid=false;ghost.SetActive(false);
            hud.SetStatus("Placement cancelled");
        }
        private bool CanAfford()=>settlement.Inventory.Wood>=pending.Wood&&settlement.Inventory.Stone>=pending.Stone;
        private bool Check(Vector3 center)
        {
            sites.RemoveAll(s=>s==null);
            if(sites.Count>=90){reason="Settlement construction limit reached (90)";return false;}
            Vector3 fromHome=center-settlement.Site;fromHome.y=0;
            float buildRadius=pending.Kind==FreeKingdomBuildingKind.Vatadageya?160f:BuildRadius;
            if(fromHome.magnitude+pending.Size.magnitude*.5f>buildRadius)
            {reason="Outside "+buildRadius+"m settlement construction area";return false;}
            var player=view.GetComponent<FreeKingdomPlayerView>();
            if(player!=null&&player.HasAvatar)
            {
                Vector3 d=player.PlayerPosition-center;
                if(pending.Kind==FreeKingdomBuildingKind.Vatadageya?FreeKingdomCultureMeshes.VatadageFootprint(Quaternion.Inverse(rotation)*d,.6f):Mathf.Abs(d.x)<Footprint.x*.5f+.6f&&Mathf.Abs(d.z)<Footprint.y*.5f+.6f)
                {reason="Player is in the footprint";return false;}
            }
            Vector3 door=paths.HomeEntrance;
            Vector3 doorway=door-center;
            if(Mathf.Abs(doorway.x)<Footprint.x*.5f+1.4f&&Mathf.Abs(doorway.z)<Footprint.y*.5f+1.4f)
            {reason="Keep the Main House entrance clear";return false;}
            if(!CanAfford()){reason="Need "+pending.Wood+"W "+pending.Stone+"S (have "+settlement.Inventory.Wood+"W "+settlement.Inventory.Stone+"S)";return false;}
            float min=float.MaxValue,max=float.MinValue;
            Vector2 footprint=Footprint;
            int nx=Mathf.CeilToInt(footprint.x/1.0f),nz=Mathf.CeilToInt(footprint.y/1.0f);
            for(int z=0;z<=nz;z++)
            for(int x=0;x<=nx;x++)
            {
                Vector3 p=center+new Vector3(Mathf.Lerp(-footprint.x*.5f-.3f,footprint.x*.5f+.3f,x/(float)nx),0,
                    Mathf.Lerp(-footprint.y*.5f-.3f,footprint.y*.5f+.3f,z/(float)nz));
                if(pending.Kind==FreeKingdomBuildingKind.Vatadageya&&!FreeKingdomCultureMeshes.VatadageFootprint(Quaternion.Inverse(rotation)*(p-center),.8f))continue;
                if(!paths.Walkable(p)){reason="Blocked by water, slope or occupied terrain";return false;}
                float y=paths.Ground(p).y;min=Mathf.Min(min,y);max=Mathf.Max(max,y);
            }
            if(max-min>1.65f){reason="Terrain too uneven (choose flatter ground)";return false;}
            highest=max;foundationDepth=Mathf.Max(.25f,max-min+.20f);
            if(military!=null)foreach(var unit in military.Actors)
            {
                if(unit==null||!unit.Alive)continue;
                if(unit.Building)
                {
                    var other=unit.GetComponent<FreeKingdomConstructionSite>();
                    if(other!=null&&Mathf.Abs(other.transform.position.x-center.x)<footprint.x*.5f+other.Pick.bounds.extents.x+.1f&&
                        Mathf.Abs(other.transform.position.z-center.z)<footprint.y*.5f+other.Pick.bounds.extents.z+.1f)
                    {reason="Overlapping building";return false;}
                    continue;
                }
                Vector3 d=unit.transform.position-center;
                if(Mathf.Abs(d.x)<footprint.x*.5f+.85f&&Mathf.Abs(d.z)<footprint.y*.5f+.85f)
                {reason="A unit is in the footprint";return false;}
            }
            reason="Left click to build "+pending.Kind+" • R rotate • Right click cancel";return true;
        }
        public void Preview(Vector2 pointer,bool overHud)
        {
            if(pending==null)return;
            Ray ray=view.ScreenPointToRay(new Vector3(pointer.x,pointer.y,0));
            if(overHud||!ground.Raycast(ray,out RaycastHit hit,view.farClipPlane))
            {valid=false;ghost.SetActive(false);return;}
            target=paths.Ground(new Vector3(Mathf.Round(hit.point.x),0,Mathf.Round(hit.point.z)));
            target=SnapFortification(target);
            valid=Check(target);
            if(valid)target.y=highest;
            ghost.transform.position=target;ghost.SetActive(true);
            ghostMaterial.SetColor("_Tint",valid?new Color(.17f,.82f,.29f,.5f):new Color(.9f,.18f,.13f,.54f));
            if(lastPlacementMessage!=reason){lastPlacementMessage=reason;hud.SetStatus(reason);}
        }
        public void Place(List<FreeKingdomUnitMotor> selected,bool chain=false)
        {
            if(pending==null)return;
            Physics.SyncTransforms();
            if(!valid||!Check(target)){hud.SetStatus(reason??"Choose valid ground");return;}
            // Explicitly selected builders get queued work. Otherwise use the nearest idle worker.
            var workers=new List<FreeKingdomUnitMotor>();
            foreach(var unit in selected)if(unit!=null&&unit.GetComponent<FreeKingdomBuilder>()!=null)workers.Add(unit);
            if(workers.Count==0&&chainWorkers.Count>0)
                foreach(var unit in chainWorkers)if(unit!=null&&unit.GetComponent<FreeKingdomBuilder>()!=null)workers.Add(unit);
            if(workers.Count==0)
            {
                FreeKingdomUnitMotor nearest=null;float distance=float.MaxValue;
                foreach(var villager in settlement.Villagers)
                {
                    if(villager==null)continue;
                    var builder=villager.GetComponent<FreeKingdomBuilder>();
                    var gatherer=villager.GetComponent<FreeKingdomGatherer>();
                    var motor=villager.GetComponent<FreeKingdomUnitMotor>();
                    if(builder==null||builder.Busy||(gatherer!=null&&gatherer.Busy)||motor==null||motor.HasRoute)continue;
                    float d=(villager.transform.position-target).sqrMagnitude;
                    if(d<distance){distance=d;nearest=motor;}
                }
                if(nearest!=null)workers.Add(nearest);
            }
            if(workers.Count==0){hud.SetStatus("Select a Builder or recruit one at the Main House");return;}
            if(!settlement.Inventory.TrySpend(0,pending.Wood,pending.Stone,0)){hud.SetStatus("Not enough resources");return;}
            target.y=highest;
            var obj=new GameObject("Building Site - "+pending.Kind);
            obj.transform.SetParent(transform,false);obj.transform.position=target;obj.transform.rotation=rotation;
            obj.AddComponent<MeshFilter>().sharedMesh=meshes[pending.Kind];
            var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=siteMaterial;
            var site=obj.AddComponent<FreeKingdomConstructionSite>();
            site.Initialize(pending,this,renderer,completeMaterial,progressMaterial);
            site.SetFoundation(foundationDepth,completeMaterial,paths);
            sites.Add(site);
            military?.RegisterPlayerBuilding(site);
            if(!chain||pending.Kind!=FreeKingdomBuildingKind.Wall)pending=null;
            valid=false;ghost.SetActive(false);
            chainWorkers.Clear();if(pending!=null)chainWorkers.AddRange(workers);
            AssignBuilders(site,workers,true);
        }
        public FreeKingdomConstructionSite Pick(Ray ray,float max)
        {
            FreeKingdomConstructionSite found=null;
            foreach(var site in sites)
                if(site!=null&&(site.Combat==null||site.Combat.Alive)&&site.Pick!=null&&site.Pick.Raycast(ray,out RaycastHit hit,max)&&hit.distance<max)
                {max=hit.distance;found=site;}
            return found;
        }
        public void AssignBuilders(FreeKingdomConstructionSite site,List<FreeKingdomUnitMotor> workers,bool append=false)
        {
            if(site==null||site.Complete)return;
            int sent=0;
            foreach(var unit in workers)
                if(unit!=null&&unit.GetComponent<FreeKingdomBuilder>()?.Assign(site,append)==true)sent++;
            hud.SetStatus(sent>0?(append?"Queued ":"Building ")+site.Kind+" • "+sent+" assigned worker(s)":
                "Select Builders to construct "+site.Kind);
        }
        // Assignments now register synchronously; workers calculate routes gradually themselves.
        public void CancelPendingAssignments(){}
        public void Completed(FreeKingdomConstructionSite site)
        {
            if(site.Kind==FreeKingdomBuildingKind.House)settlement.Inventory.AddHousing(5);
            else if(site.Kind==FreeKingdomBuildingKind.Farm)
            {
                site.FarmResource=resources.RegisterFarm(site.transform,site.Radius);
                AssignIdleFarmer(site.FarmResource);
            }
            site.EnableExploration(view.GetComponent<FreeKingdomPlayerView>());
            // Completed structures acquire a pair of night fixtures; walls remain unlit.
            if(site.Kind!=FreeKingdomBuildingKind.Wall)
                GetComponent<FreeKingdomDayCycle>()?.RegisterBuilding(site.transform,site.Size,FreeKingdomCultureMeshes.IsCulture(site.Kind),site.Kind==FreeKingdomBuildingKind.Farm);
            if(site.Kind==FreeKingdomBuildingKind.Watchtower)military?.ActivateTower(site);
            hud.SetStatus(site.Kind==FreeKingdomBuildingKind.Farm?
                "Paddy completed — select a Farmer to prepare the field":site.Kind+" completed");
            Debug.Log("[CEYLON] Completed "+site.Kind);
        }
        private void AssignIdleFarmer(FreeKingdomResourceNode farm)
        {
            FreeKingdomGatherer nearest=null;float best=float.MaxValue;
            foreach(var v in settlement.Villagers)
            {
                if(v==null||v.Profession!=FreeKingdomProfession.Farmer)continue;
                var actor=v.GetComponent<FreeKingdomCombatant>();if(actor!=null&&!actor.Alive)continue;
                var gather=v.GetComponent<FreeKingdomGatherer>();var motor=v.GetComponent<FreeKingdomUnitMotor>();
                if(gather==null||gather.Busy||motor==null||motor.HasRoute)continue;
                float d=(v.transform.position-farm.transform.position).sqrMagnitude;
                if(d<best){nearest=gather;best=d;}
            }
            nearest?.Assign(farm);
        }
        public void AssignNewFarmer(FreeKingdomGatherer farmer)
        {
            foreach(var site in sites)
                if(site!=null&&site.Complete&&site.Kind==FreeKingdomBuildingKind.Farm&&site.FarmResource!=null&&
                    site.FarmResource.Paddy!=null&&site.FarmResource.Paddy.Available&&farmer.Assign(site.FarmResource))return;
        }
        public bool TryNearestStorehouse(FreeKingdomUnitMotor motor,float angle,out Vector3 destination)
        {
            destination=Vector3.zero;
            FreeKingdomConstructionSite nearest=null;
            float best=(motor.transform.position-settlement.Site).sqrMagnitude;
            foreach(var site in sites)
            {
                if(site==null||!site.Complete||site.Kind!=FreeKingdomBuildingKind.Storehouse)continue;
                float distance=(motor.transform.position-site.transform.position).sqrMagnitude;
                if(distance<best){best=distance;nearest=site;}
            }
            if(nearest==null)return false;
            for(int i=0;i<8;i++)
            {
                float a=angle+i*Mathf.PI*.25f;
                Vector3 p=nearest.Approach(new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),1.25f);
                if(paths.Walkable(p)&&motor.MoveTo(p)){destination=p;return true;}
            }
            return false;
        }
        private void OnDestroy()
        {
            if(openGate!=null)Destroy(openGate);
            foreach(var mesh in meshes.Values)if(mesh!=null)Destroy(mesh);
            if(ghostMaterial!=null)Destroy(ghostMaterial);
            if(siteMaterial!=null)Destroy(siteMaterial);
            if(completeMaterial!=null)Destroy(completeMaterial);
            if(progressMaterial!=null)Destroy(progressMaterial);
        }
    }
}
