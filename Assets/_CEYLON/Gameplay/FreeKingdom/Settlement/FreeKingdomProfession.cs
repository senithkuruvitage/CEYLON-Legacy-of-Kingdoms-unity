using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    public enum FreeKingdomProfession { Farmer, FruitGatherer, Fisherman, Builder, Woodcutter, Miner, BuddhistMonk }
    internal static class FreeKingdomProfessions
    {
        public static string Name(FreeKingdomProfession p)=>p==FreeKingdomProfession.BuddhistMonk?"Buddhist Monk":p==FreeKingdomProfession.FruitGatherer?"Fruit Gatherer":p.ToString();
        public static bool CanGather(FreeKingdomProfession profession,FreeKingdomResourceNode node)
        {
            if(node==null)return false;
            switch(profession)
            {
                case FreeKingdomProfession.Farmer:return node.IsFarm;
                case FreeKingdomProfession.FruitGatherer:return node.Kind==FreeKingdomResource.Food&&!node.IsFarm&&!node.IsFishingSpot;
                case FreeKingdomProfession.Fisherman:return node.IsFishingSpot;
                case FreeKingdomProfession.Woodcutter:return node.Kind==FreeKingdomResource.Wood;
                case FreeKingdomProfession.Miner:return node.Kind==FreeKingdomResource.Stone||node.Kind==FreeKingdomResource.Gold;
                default:return false;
            }
        }
        public static string Help(FreeKingdomProfession p)
        {
            switch(p)
            {
                case FreeKingdomProfession.Farmer:return "Prepare, sow and harvest rice paddies.";
                case FreeKingdomProfession.FruitGatherer:return "Harvest fruit from wild food sources.";
                case FreeKingdomProfession.Fisherman:return "Fish from a dry shore at mapped water.";
                case FreeKingdomProfession.Builder:return "Construct houses, farms and defenses.";
                case FreeKingdomProfession.Woodcutter:return "Fell trees and deliver timber.";
                case FreeKingdomProfession.BuddhistMonk:return "Resident of a completed temple or Vatadageya.";
                default:return "Mine stone and gold.";
            }
        }
    }
}
