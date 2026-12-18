using System;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    public enum FreeKingdomResource { Food, Wood, Stone, Gold }

    [Serializable]
    public sealed class FreeKingdomInventory
    {
        [SerializeField] private int food, wood, stone, gold;
        public int Food=>food;
        public int Wood=>wood;
        public int Stone=>stone;
        public int Gold=>gold;
        public int Population { get; private set; }
        public int PopulationLimit { get; private set; }
        private int housingSlots;
        public int HousingCapacity=>Mathf.Min(PopulationLimit,housingSlots);
        public void AddHousing(int amount)
        {
            if(amount<=0)return;
            housingSlots+=amount;
            Changed?.Invoke();
        }
        public void RemoveHousing(int amount)
        {
            if(amount<=0)return;
            housingSlots=Mathf.Max(0,housingSlots-amount);Changed?.Invoke();
        }
        public event Action Changed;

        public FreeKingdomInventory(int preset,int limit,int initialPopulation)
        {
            // Provisional balancing values; enum order matches Create Kingdom.
            switch(preset)
            {
                case 0: food=100; wood=80; stone=40; gold=0; break;
                case 2: food=500; wood=400; stone=250; gold=150; break;
                default: food=250; wood=200; stone=100; gold=50; break;
            }
            PopulationLimit=Mathf.Max(initialPopulation,limit);
            Population=initialPopulation;
            housingSlots=Mathf.Max(6,initialPopulation);
        }

        public bool TrySpend(int foodCost,int woodCost,int stoneCost,int goldCost)
        {
            if(foodCost<0||woodCost<0||stoneCost<0||goldCost<0||
               food<foodCost||wood<woodCost||stone<stoneCost||gold<goldCost)return false;
            food-=foodCost;wood-=woodCost;stone-=stoneCost;gold-=goldCost;
            Changed?.Invoke();
            return true;
        }
        public void Add(FreeKingdomResource type,int amount)
        {
            if(amount<=0)return;
            switch(type)
            {
                case FreeKingdomResource.Food: food=Increase(food,amount);break;
                case FreeKingdomResource.Wood: wood=Increase(wood,amount);break;
                case FreeKingdomResource.Stone: stone=Increase(stone,amount);break;
                case FreeKingdomResource.Gold: gold=Increase(gold,amount);break;
                default:return;
            }
            Changed?.Invoke();
        }
        private static int Increase(int value,int amount)=>(int)Math.Min(int.MaxValue,(long)value+amount);
        public bool TryIncreasePopulation(int amount)
        {
            if(amount<=0||amount>HousingCapacity-Population)return false;
            Population+=amount;Changed?.Invoke();return true;
        }
        public void DecreasePopulation(int amount)
        {
            if(amount<=0)return;
            Population=Mathf.Max(0,Population-amount);Changed?.Invoke();
        }
    }
}
