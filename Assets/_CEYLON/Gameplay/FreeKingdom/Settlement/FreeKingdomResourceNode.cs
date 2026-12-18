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
