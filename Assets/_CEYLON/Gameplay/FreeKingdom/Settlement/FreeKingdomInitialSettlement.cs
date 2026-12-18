using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    public sealed class FreeKingdomInitialSettlement : MonoBehaviour
    {
        private Material material,buildingMaterial;
        private FreeKingdomSlot playerOwner;
        private Transform settlementRoot;
        private Mesh shelterMesh,villagerMesh;
        private Color playerColor;
        private readonly List<FreeKingdomVillager> villagers=new List<FreeKingdomVillager>(4);
        public IReadOnlyList<FreeKingdomVillager> Villagers=>villagers;
        public FreeKingdomInventory Inventory { get; private set; }
        public GameObject Shelter { get; private set; }
        public Vector3 Site { get; private set; }

        private static float Ground(Terrain terrain,Vector3 p)
        {
            return terrain.transform.position.y+terrain.SampleHeight(p);
        }

        public static bool TryResolveStartingPosition(Terrain terrain,FreeKingdomWaterSystem water,
            Vector3 wanted,out Vector3 site)
        {
            // Search locally around the fixed scenario start, not anywhere on the map.
            // A safe site clears the building, banner and initial villagers.
            const float step=4f;
            const int maxRing=24;
            Vector3 origin=terrain.transform.position,size=terrain.terrainData.size;
            site=wanted;
            for(int ring=0;ring<=maxRing;ring++)
            {
                float best=float.MaxValue;
                bool found=false;
                for(int z=-ring;z<=ring;z++)
                for(int x=-ring;x<=ring;x++)
                {
                    if(Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))!=ring)continue;
                    Vector3 p=wanted+new Vector3(x*step,0,z*step);
                    float localX=p.x-origin.x,localZ=p.z-origin.z;
                    if(localX<9||localZ<9||localX>size.x-9||localZ>size.z-9)continue;
                    if(!SafeFootprint(terrain,water,p))continue;
                    float distance=x*x+z*z;
                    if(distance>=best)continue;
                    best=distance;p.y=Ground(terrain,p);site=p;found=true;
                }
                if(found)return true;
            }
            return false;
        }
        private static bool SafeFootprint(Terrain terrain,FreeKingdomWaterSystem water,Vector3 center)
        {
            float min=float.MaxValue,max=float.MinValue;
            for(int z=-8;z<=8;z+=4)
            for(int x=-8;x<=8;x+=4)
            {
                Vector3 p=center+new Vector3(x,0,z);
                if(water!=null&&water.IsWaterAt(p))return false;
                if(Mathf.Abs(x)<=4&&Mathf.Abs(z)<=4)
                {
                    float y=Ground(terrain,p);
                    min=Mathf.Min(min,y);max=Mathf.Max(max,y);
                }
            }
            // Foundation tolerates less than 0.75 world units of local relief.
            return max-min<=.75f;
        }
        private GameObject Model(string name,Mesh mesh,Transform parent,Vector3 position)
        {
            var obj=new GameObject(name);
            obj.transform.SetParent(parent,false);
            obj.transform.position=position;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=material;
            return obj;
        }

        public void Initialize(Terrain terrain,Vector3 site,FreeKingdomSetup setup)
        {
            // Seat the home at the highest point of its small footprint; feet and
            // floors will then meet the graded earth rather than intersecting terrain.
            float pad=site.y;
            for(int z=-3;z<=3;z++)for(int x=-4;x<=4;x++)
                pad=Mathf.Max(pad,Ground(terrain,site+new Vector3(x*.85f,0,z*.90f)));
            site.y=pad;Site=site;
            FreeKingdomSlot owner=null;
            foreach(var slot in setup.kingdoms)
                if(slot.human){owner=slot;break;}
            if(owner==null)throw new InvalidOperationException("Human kingdom missing.");
            Color team=new Color(.07f,.25f,.85f);
            if(ColorUtility.TryParseHtmlString(owner.colorHex,out Color selected))team=selected;
            Shader shader=Resources.Load<Shader>("FreeKingdom/Settlement/SettlementPrototype");
            if(shader==null||!shader.isSupported)
                throw new InvalidOperationException("Settlement shader is unavailable.");
            material=new Material(shader){name="CEYLON Starting Settlement"};
            buildingMaterial=new Material(shader){name="CEYLON Architectural Surfaces"};FreeKingdomBuildingSurfaces.Apply(buildingMaterial);
            shelterMesh=FreeKingdomSettlementMeshes.Shelter(team);
            villagerMesh=FreeKingdomSettlementMeshes.Villager(team);
            playerOwner=owner;playerColor=team;
            var container=new GameObject("Player Settlement");
            settlementRoot=container.transform;
            container.transform.SetParent(transform,false);
            Shelter=Model("Starting House",shelterMesh,container.transform,site);
            Shelter.GetComponent<MeshRenderer>().sharedMaterial=buildingMaterial;
            var collider=Shelter.AddComponent<BoxCollider>();
            collider.center=new Vector3(0,1.2f,0);
            collider.size=new Vector3(6.5f,2.4f,5.1f);
            Vector3[] offsets={new Vector3(-3.9f,0,-5.5f),new Vector3(-1.3f,0,-5.5f),
                new Vector3(1.3f,0,-5.5f),new Vector3(3.9f,0,-5.5f)};
            var starterRoles=new[]{FreeKingdomProfession.Farmer,FreeKingdomProfession.FruitGatherer,
                FreeKingdomProfession.Builder,FreeKingdomProfession.Woodcutter};
            for(int i=0;i<offsets.Length;i++)
            {
                Vector3 p=site+offsets[i];p.y=Ground(terrain,p);
                GameObject unit=Model("Villager "+(i+1),villagerMesh,container.transform,p);
                unit.transform.rotation=Quaternion.Euler(0,180+(i-1.5f)*12f,0);
                var identity=unit.AddComponent<FreeKingdomVillager>();
                identity.Initialize(i+1,owner,starterRoles[i]);
                unit.name=FreeKingdomProfessions.Name(starterRoles[i])+" "+(i+1);
                unit.AddComponent<FreeKingdomVillagerVisual>().Initialize(identity,playerColor);
                var caps=unit.AddComponent<CapsuleCollider>();
                caps.center=Vector3.up*.9f;caps.radius=.3f;caps.height=1.8f;
                villagers.Add(identity);
            }
            Inventory=new FreeKingdomInventory(setup.resources,setup.populationLimit,villagers.Count);
            Debug.Log($"[CEYLON] Player settlement: {owner.name}, {villagers.Count} villagers, starting resources Food {Inventory.Food} / Wood {Inventory.Wood} / Stone {Inventory.Stone} / Gold {Inventory.Gold}, Population {Inventory.Population}/{Inventory.PopulationLimit}.");
        }
        public FreeKingdomVillager Recruit(Vector3 position,FreeKingdomProfession profession)
        {
            if(playerOwner==null||settlementRoot==null||!Inventory.TryIncreasePopulation(1))return null;
            int id=villagers.Count+1;
            GameObject unit=Model("Villager "+id,villagerMesh,settlementRoot,position);
            var identity=unit.AddComponent<FreeKingdomVillager>();
            identity.Initialize(id,playerOwner,profession);
            unit.name=FreeKingdomProfessions.Name(profession)+" "+id;
            unit.AddComponent<FreeKingdomVillagerVisual>().Initialize(identity,playerColor);
            var capsule=unit.AddComponent<CapsuleCollider>();
            capsule.center=Vector3.up*.9f;capsule.radius=.3f;capsule.height=1.8f;
            villagers.Add(identity);return identity;
        }
        private void OnDestroy()
        {
            if(material!=null)Destroy(material);
            if(buildingMaterial!=null)Destroy(buildingMaterial);
            if(shelterMesh!=null)Destroy(shelterMesh);
            if(villagerMesh!=null)Destroy(villagerMesh);
        }
    }
}
