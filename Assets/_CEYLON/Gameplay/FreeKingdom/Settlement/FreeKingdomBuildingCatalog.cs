using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    public enum FreeKingdomBuildingKind { House, Storehouse, Farm, Barracks, Wall, Gate, Watchtower, Temple, Vatadageya }
    internal sealed class FreeKingdomBuildingSpec
    {
        public readonly FreeKingdomBuildingKind Kind;
        public readonly int Wood,Stone;
        public readonly Vector2 Size;
        public readonly float Work;
        public FreeKingdomBuildingSpec(FreeKingdomBuildingKind kind,int wood,int stone,float x,float z,float work)
        {Kind=kind;Wood=wood;Stone=stone;Size=new Vector2(x,z);Work=work;}
        public static FreeKingdomBuildingSpec Get(FreeKingdomBuildingKind kind)
        {
            switch(kind)
            {
                case FreeKingdomBuildingKind.House:return new FreeKingdomBuildingSpec(kind,50,10,6.8f,5.6f,8);
                case FreeKingdomBuildingKind.Storehouse:return new FreeKingdomBuildingSpec(kind,70,20,5.5f,4.5f,12);
                case FreeKingdomBuildingKind.Farm:return new FreeKingdomBuildingSpec(kind,35,0,6f,6f,7);
                case FreeKingdomBuildingKind.Wall:return new FreeKingdomBuildingSpec(kind,15,20,6f,1.4f,6);
                case FreeKingdomBuildingKind.Gate:return new FreeKingdomBuildingSpec(kind,40,35,6f,2.2f,12);
                case FreeKingdomBuildingKind.Watchtower:return new FreeKingdomBuildingSpec(kind,70,50,3.6f,3.6f,14);
                case FreeKingdomBuildingKind.Temple:return new FreeKingdomBuildingSpec(kind,100,80,24f,29f,32);
                case FreeKingdomBuildingKind.Vatadageya:return new FreeKingdomBuildingSpec(kind,65,50,38.4f,49f,38);
                default:return new FreeKingdomBuildingSpec(kind,100,40,8f,6f,16);
            }
        }
    }
}
