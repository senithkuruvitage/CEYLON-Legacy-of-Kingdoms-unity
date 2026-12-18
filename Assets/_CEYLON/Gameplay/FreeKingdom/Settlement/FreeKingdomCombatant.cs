using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    public enum FreeKingdomMilitaryKind { Infantry, Archer, Cavalry }
    [DisallowMultipleComponent]
    internal sealed class FreeKingdomCombatant : MonoBehaviour
    {
        public int Team {get;private set;}
        public int Health {get;private set;}
        public int MaxHealth {get;private set;}
        public bool Alive=>Health>0;
        public bool Building {get;private set;}
        public float BlockRadius {get;private set;}
        public bool Controlled {get;private set;}
        public Collider Pick {get;private set;}
        private FreeKingdomInventory inventory;
        private bool capital;
        public FreeKingdomConstructionSite Site {get;set;}
        public System.Action Destroyed;
        public float HealthBarHeight {get;set;}=2.15f;
        private LineRenderer healthBar;
        public void Initialize(int team,int hp,bool human,bool building,float radius,Collider collider,FreeKingdomInventory population=null,bool isCapital=false)
        {Team=team;Health=MaxHealth=hp;Controlled=human;Building=building;BlockRadius=radius;Pick=collider;inventory=population;capital=isCapital;}
        public void AttachHealthBar(Material material)
        {
            if(material==null)return;
            var obj=new GameObject("Health");obj.transform.SetParent(transform,false);
            healthBar=obj.AddComponent<LineRenderer>();healthBar.sharedMaterial=material;
            healthBar.useWorldSpace=false;healthBar.positionCount=2;healthBar.startWidth=healthBar.endWidth=.12f;
            healthBar.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            healthBar.enabled=false;
        }
        private void UpdateHealthBar()
        {
            if(healthBar==null)return;
            float width=Building?2f:.75f,y=Building?(Site!=null&&FreeKingdomCultureMeshes.IsCulture(Site.Kind)?Site.IndicatorHeight+.25f:Site!=null&&Site.Kind==FreeKingdomBuildingKind.Watchtower?5.6f:4.75f):HealthBarHeight;
            healthBar.enabled=Alive&&Health<MaxHealth;
            healthBar.SetPosition(0,new Vector3(-width*.5f,y,0));
            healthBar.SetPosition(1,new Vector3(-width*.5f+width*Health/(float)MaxHealth,y,0));
        }
        public void Hurt(int damage,int attackerTeam)
        {
            if(!Alive||attackerTeam==Team||damage<=0)return;
            Health=Mathf.Max(0,Health-damage);
            UpdateHealthBar();
            if(Alive)return;
            if(inventory!=null)inventory.DecreasePopulation(1);
            if(capital)return;
            Destroyed?.Invoke();
            if(Pick!=null)Pick.enabled=false;
            foreach(var renderer in GetComponentsInChildren<Renderer>())renderer.enabled=false;
            Destroy(gameObject);
        }
        public bool Blocks(Vector3 p)
        {
            if(!Alive||!Building||capital||Site!=null)return false;
            Vector3 d=p-transform.position;d.y=0;
            return d.sqrMagnitude<(BlockRadius+.45f)*(BlockRadius+.45f);
        }
    }
}
