using System.Collections;
using System.Collections.Generic;
using Ceylon.Core;
using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    internal sealed class FreeKingdomLocalRealm
    {
        public FreeKingdomSlot Slot;
        public FreeKingdomCombatant Camp;
        public readonly List<FreeKingdomFighter> Fighters=new List<FreeKingdomFighter>();
        public int Reserve;
        public FreeKingdomRealmEconomy Economy;
    }

    // Local-war scenario with finite reserves and bounded worker-driven development.
    [DisallowMultipleComponent]
    internal sealed class FreeKingdomWarDirector : MonoBehaviour
    {
        private readonly List<FreeKingdomLocalRealm> realms=new List<FreeKingdomLocalRealm>();
        private FreeKingdomMilitarySystem military;
        private FreeKingdomGameplayHud hud;
        private FreeKingdomCombatant capital;
        private FreeKingdomSlot player;
        private int difficulty,roundRobin,initialHostiles;
        private float raidClock,aidClock,displayClock;
        private bool victory,defeat;
        private Coroutine dispatch;
        public void Initialize(FreeKingdomMilitarySystem system,FreeKingdomGameplayHud panel,
            FreeKingdomSlot human,FreeKingdomCombatant startingHouse,int level)
        {
            military=system;hud=panel;player=human;capital=startingHouse;difficulty=Mathf.Clamp(level,0,2);
            raidClock=new[]{240f,180f,120f}[difficulty];
        }
        public FreeKingdomLocalRealm AddRealm(FreeKingdomSlot slot,FreeKingdomCombatant camp)
        {
            var realm=new FreeKingdomLocalRealm{Slot=slot,Camp=camp,Reserve=slot.team==player.team?1:new[]{2,4,6}[difficulty]};
            realms.Add(realm);if(slot.team!=player.team)initialHostiles++;
            return realm;
        }
        public string RealmSummary(FreeKingdomCombatant camp)
        {
            foreach(var r in realms)if(r.Camp==camp&&r.Economy!=null)return r.Economy.Summary;
            return "Settlement";
        }
        private bool CampAlive(FreeKingdomLocalRealm r)=>r.Camp!=null&&r.Camp.Alive;
        private int LiveTroops(FreeKingdomLocalRealm r)
        {
            r.Fighters.RemoveAll(f=>f==null||!f.Alive);return r.Fighters.Count;
        }
        private bool CanRaid()
        {
            foreach(var r in realms)if(r.Slot.team!=player.team&&CampAlive(r)&&r.Reserve>0)return true;
            return false;
        }
        private void Update()
        {
            if(military==null||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing||defeat)return;
            if(military.PeacefulAge)
            {
                if(dispatch!=null){StopCoroutine(dispatch);dispatch=null;}
                hud.SetWarStatus("Settlement Age • Peaceful exploration • No enemy raids");
                return;
            }
            float dt=Time.deltaTime;
            if(capital==null||!capital.Alive)
            {
                defeat=true;
                GameManager.Instance.SetState(GameState.GameOver);
                hud.ShowDefeat(()=>GameManager.Instance.GetComponent<SceneLoader>()?.LoadScene("MainMenu",GameState.MainMenu));
                return;
            }
            raidClock-=dt;aidClock=Mathf.Max(0,aidClock-dt);displayClock-=dt;
            int hostileCamps=0,hostileTroops=0,allies=0;
            foreach(var r in realms)
            {
                bool alive=CampAlive(r);
                if(r.Slot.team==player.team){if(alive)allies++;}
                else {if(alive)hostileCamps++;hostileTroops+=LiveTroops(r);}
            }
            if(!victory&&initialHostiles>0&&hostileCamps==0&&hostileTroops==0)
            {
                victory=true;
                hud.SetStatus("Local victory! Continue expanding your kingdom.");
                Debug.Log("[CEYLON] All placed hostile local camps and troops defeated.");
            }
            if(!victory&&raidClock<=0&&dispatch==null)
            {
                raidClock=new[]{180f,125f,90f}[difficulty];
                for(int i=0;i<realms.Count;i++)
                {
                    int index=(roundRobin+i)%realms.Count;
                    var r=realms[index];
                    if(r.Slot.team==player.team||!CampAlive(r)||r.Reserve<=0)continue;
                    roundRobin=(index+1)%realms.Count;
                    dispatch=StartCoroutine(Raid(r));break;
                }
            }
            if(displayClock<=0)
            {
                displayClock=1f;
                string timer=victory?"Local victory":!CanRaid()?"No reserves currently available":"Next raid ~"+Mathf.CeilToInt(Mathf.Max(0,raidClock))+"s";
                hud.SetWarStatus("Local camps "+hostileCamps+" hostile / "+allies+" friendly  •  Capital "+capital.Health+"/"+capital.MaxHealth+
                    "  •  "+timer+(aidClock>0?"  •  Aid "+Mathf.CeilToInt(aidClock)+"s":""));
            }
        }
        private IEnumerator Raid(FreeKingdomLocalRealm realm)
        {
            int sent=0;
            yield return null;
            int count=Mathf.Min(Mathf.Min(realm.Reserve,difficulty+1),Mathf.Max(0,6-LiveTroops(realm)));
            for(int i=0;i<count;i++)
            {
                if(defeat||victory||!CampAlive(realm)||capital==null||!capital.Alive||
                   GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)break;
                var kind=difficulty==2&&i==2?FreeKingdomMilitaryKind.Cavalry:
                    i%2==0?FreeKingdomMilitaryKind.Infantry:FreeKingdomMilitaryKind.Archer;
                var guard=military.SpawnReinforcement(realm.Slot,realm.Camp,kind);
                if(guard!=null)
                {
                    realm.Reserve--;realm.Fighters.Add(guard);
                    guard.AssignMission(capital);sent++;
                }
                yield return null;
            }
            if(sent>0)hud.SetStatus(realm.Slot.name+" sent a local raid ("+sent+" troops)");
            dispatch=null;
        }
        public void RequestAid()
        {
            if(military==null||military.PeacefulAge){hud?.SetStatus("Military aid unlocks in Village Age");return;}
            if(defeat||victory||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return;
            if(aidClock>0){hud.SetStatus("Allied aid available in "+Mathf.CeilToInt(aidClock)+"s");return;}
            FreeKingdomLocalRealm ally=null;
            FreeKingdomFighter helper=null;
            foreach(var realm in realms)
            {
                if(realm.Slot.team!=player.team||!CampAlive(realm))continue;
                foreach(var fighter in realm.Fighters)
                    if(fighter!=null&&fighter.Alive&&!fighter.OnMission){ally=realm;helper=fighter;break;}
                if(helper!=null)break;
                if(realm.Reserve>0&&ally==null)ally=realm;
            }
            if(ally==null){hud.SetStatus("No local allied kingdom is available");return;}
            FreeKingdomCombatant target=null;float best=float.MaxValue;
            // Prioritize defending the capital from an active nearby hostile troop.
            foreach(var actor in military.Actors)
            {
                if(actor==null||!actor.Alive||actor.Team==player.team||actor.Building)continue;
                Vector3 d=actor.transform.position-capital.transform.position;d.y=0;
                if(d.sqrMagnitude<25f*25f&&d.sqrMagnitude<best){best=d.sqrMagnitude;target=actor;}
            }
            if(target==null)
                foreach(var r in realms)
                {
                    if(r.Slot.team==player.team||!CampAlive(r))continue;
                    float d=(r.Camp.transform.position-capital.transform.position).sqrMagnitude;
                    if(d<best){best=d;target=r.Camp;}
                }
            if(target==null){hud.SetStatus("No hostile target for allied aid");return;}
            if(helper==null&&ally.Reserve>0&&LiveTroops(ally)<6)
            {
                helper=military.SpawnReinforcement(ally.Slot,ally.Camp,FreeKingdomMilitaryKind.Infantry);
                if(helper!=null){ally.Reserve--;ally.Fighters.Add(helper);}
            }
            if(helper==null){hud.SetStatus("Allied forces unavailable");return;}
            helper.AssignMission(target);aidClock=90f;
            hud.SetStatus(ally.Slot.name+" has sent military aid");
        }
    }
}
