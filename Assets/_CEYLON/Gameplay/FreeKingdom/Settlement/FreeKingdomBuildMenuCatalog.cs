namespace Ceylon.Gameplay.FreeKingdom
{
    // User-defined Level I order. Unavailable entries are design previews, not buildable objects.
    internal static class FreeKingdomBuildMenuCatalog
    {
        internal sealed class Item
        {
            public readonly string Icon,Name; public readonly FreeKingdomBuildingKind? Kind;
            public Item(string icon,string name,FreeKingdomBuildingKind? kind){Icon=icon;Name=name;Kind=kind;}
        }
        internal sealed class Category
        {
            public readonly string Icon,Name; public readonly Item[] Items;
            public Category(string icon,string name,params Item[] items){Icon=icon;Name=name;Items=items;}
        }
        public static Category[] CreateCategories() => new Category[]{
            new Category("Residential","Residential",
                new Item("TemporaryShelter","Temporary Shelter",null),
                new Item("SmallVillageHouse","Small Village House",FreeKingdomBuildingKind.House),
                new Item("FamilyHouse","Family House",null),
                new Item("LargeHouse","Large House",null),
                new Item("WealthyCitizenHouse","Wealthy Citizen House",null),
                new Item("NobleResidence","Noble Residence",null)),
            new Category("Agriculture","Agriculture & Food",
                new Item("PaddyField","Paddy Field",FreeKingdomBuildingKind.Farm),
                new Item("VegetableFarm","Vegetable Farm",null),
                new Item("FruitPlantation","Fruit Plantation",null),
                new Item("FishingHut","Fishing Hut",null),
                new Item("HuntingCamp","Hunting Camp",null)),
            new Category("Resources","Resource Gathering",
                new Item("LumberCamp","Lumber Camp",null),
                new Item("StoneQuarry","Stone Quarry",null),
                new Item("ClayPit","Clay Pit",null),
                new Item("IronMine","Iron Mine",null),
                new Item("GoldMine","Gold Mine",null),
                new Item("ResourceWarehouse","Resource Warehouse",FreeKingdomBuildingKind.Storehouse)),
            new Category("Industry","Industry & Production",
                new Item("CarpenterWorkshop","Carpenter Workshop",null),
                new Item("BlacksmithWorkshop","Blacksmith Workshop",null),
                new Item("PotteryWorkshop","Pottery Workshop",null),
                new Item("TextileWorkshop","Textile Workshop",null),
                new Item("BrickKiln","Brick Kiln",null),
                new Item("WeaponWorkshop","Weapon Workshop",null),
                new Item("CartWorkshop","Cart Workshop",null)),
            new Category("Infrastructure","Infrastructure",
                new Item("DirtRoad","Dirt Road",null),
                new Item("StoneRoad","Stone Road",null),
                new Item("WoodenBridge","Wooden Bridge",null),
                new Item("StoneBridge","Stone Bridge",null)),
            new Category("Military","Military",
                new Item("BasicArmyCamp","Basic Army Camp",null),
                new Item("InfantryBarracks","Infantry Barracks",FreeKingdomBuildingKind.Barracks),
                new Item("ArcherTrainingCamp","Archer Training Camp",null),
                new Item("CavalryStable","Cavalry Stable",null),
                new Item("WarElephantStable","War Elephant Stable",null),
                new Item("CommandHeadquarters","Command Headquarters",null)),
            new Category("Defence","Defence & Fortifications",
                new Item("WoodenFence","Wooden Fence",null),
                new Item("WoodenWall","Wooden Wall",null),
                new Item("StoneWall","Stone Wall",FreeKingdomBuildingKind.Wall),
                new Item("WoodenGate","Wooden Gate",null),
                new Item("FortifiedGate","Fortified Gate",FreeKingdomBuildingKind.Gate),
                new Item("Watchtower","Watchtower",FreeKingdomBuildingKind.Watchtower),
                new Item("GuardPost","Guard Post",null),
                new Item("DefensiveTower","Defensive Tower",null),
                new Item("Fortress","Fortress",null)),
            new Category("ReligionCulture","Religion & Culture",
                new Item("Temple","Temple",FreeKingdomBuildingKind.Temple),
                new Item("Vatadageya","Vatadageya",FreeKingdomBuildingKind.Vatadageya)),
        };
    }
}
