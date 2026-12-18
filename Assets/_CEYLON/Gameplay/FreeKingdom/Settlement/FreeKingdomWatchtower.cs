using Ceylon.Core;
using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    internal sealed class FreeKingdomWatchtower : MonoBehaviour
    {
        private FreeKingdomCombatant actor;
        private FreeKingdomMilitarySystem military;
        private float cooldown;
        public void Initialize(FreeKingdomCombatant identity,FreeKingdomMilitarySystem world)
        {actor=identity;military=world;}
        private void Update()
        {
            if(actor==null||!actor.Alive||military==null||GameManager.Instance==null||
                GameManager.Instance.CurrentState!=GameState.Playing)return;
            cooldown-=Time.deltaTime;
            if(cooldown>0)return;
            var target=military.FindHostile(actor,16f);
            cooldown=target==null ? .9f : 1.8f;
            if(target!=null&&military.ClearShot(actor,target))
                target.Hurt(11+(military.PlayerArms?2:0),actor.Team);
        }
    }
}
