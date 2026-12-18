using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Identity and ownership for the next selection/command system.
    [DisallowMultipleComponent]
    public sealed class FreeKingdomVillager : MonoBehaviour
    {
        public FreeKingdomProfession Profession {get;private set;}
        public int UnitId { get; private set; }
        public int Team { get; private set; }
        public string KingdomName { get; private set; }
        public bool IsHumanControlled { get; private set; }
        public void Initialize(int id,FreeKingdomSlot owner,FreeKingdomProfession profession)
        {
            Profession=profession;UnitId=id;Team=owner.team;KingdomName=owner.name;IsHumanControlled=owner.human;
        }
    }
}
