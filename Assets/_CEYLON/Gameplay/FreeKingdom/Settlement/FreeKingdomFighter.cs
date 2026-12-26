using Ceylon.Core;
using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    internal sealed class FreeKingdomFighter : MonoBehaviour
    {
        private FreeKingdomCombatant actor,target,mission;
        private FreeKingdomUnitMotor motor;
        private FreeKingdomGroundPaths paths;
        private FreeKingdomMilitarySystem world;
        private float reach,interval,cooldown,repath,scan;
        private int damage,routeAttempt;
        private bool autonomous,engaging;
        private bool autoDefense,resumeMove;
        private Vector3 defenseAnchor,resumeGoal;
        private float defenseCooldown;
        private Vector3 guard;
        public FreeKingdomMilitaryKind Kind {get;private set;}
        public string JobStatus=>target!=null&&target.Alive?(autoDefense?"Defending":"Attacking"):motor!=null&&motor.HasRoute?"Moving":"Guarding";
        public bool Alive=>actor!=null&&actor.Alive;
        public bool OnMission=>mission!=null&&mission.Alive;
        public void AssignMission(FreeKingdomCombatant objective)
        {
            if(world==null||world.PeacefulAge||objective==null||!objective.Alive||objective.Team==actor.Team)return;
            mission=objective;autonomous=true;Attack(objective);
        }
        public void Initialize(FreeKingdomCombatant identity,FreeKingdomUnitMotor movement,
            FreeKingdomGroundPaths pathfinder,FreeKingdomMilitarySystem system,
            FreeKingdomMilitaryKind kind,bool ai,Vector3 guardPosition)
        {
            actor=identity;motor=movement;paths=pathfinder;world=system;Kind=kind;autonomous=ai;guard=guardPosition;
            reach=kind==FreeKingdomMilitaryKind.Archer?9f:kind==FreeKingdomMilitaryKind.Cavalry?2.1f:1.65f;
            damage=kind==FreeKingdomMilitaryKind.Archer?7:kind==FreeKingdomMilitaryKind.Cavalry?18:12;
            interval=kind==FreeKingdomMilitaryKind.Archer?1.55f:kind==FreeKingdomMilitaryKind.Cavalry?1.25f:1.1f;
        }
        public void Cancel()
        {target=null;mission=null;engaging=false;autoDefense=false;resumeMove=false;defenseCooldown=.35f;motor.StopRoute();}
        public bool Attack(FreeKingdomCombatant enemy)
        {
            if(world==null||world.PeacefulAge||enemy==null||!enemy.Alive||enemy.Team==actor.Team)return false;
            autoDefense=false;resumeMove=false;target=enemy;engaging=true;motor.StopRoute();routeAttempt=0;repath=.04f+(Mathf.Abs(Mathf.RoundToInt(transform.position.x * 10f) % 7)*.03f);return true;
        }
        private void BeginDefense(FreeKingdomCombatant enemy)
        {
            bool moving=motor.TryGetDestination(out Vector3 oldGoal);
            if(!Attack(enemy))return;
            autoDefense=true;defenseAnchor=transform.position;resumeMove=moving;resumeGoal=oldGoal;
        }
        private void EndDefense()
        {
            Vector3 goal=resumeMove?resumeGoal:defenseAnchor;
            autoDefense=false;resumeMove=false;target=null;engaging=false;motor.StopRoute();
            defenseCooldown=2.0f;
            if(Distance(transform.position,goal)>.5f&&paths.Walkable(goal))motor.MoveTo(goal);
        }
        private float Distance(Vector3 a,Vector3 b)
        {a.y=b.y=0;return Vector3.Distance(a,b);}
        private void Update()
        {
            if(actor==null||!actor.Alive||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return;
            if(world.PeacefulAge){if(target!=null||mission!=null||engaging)Cancel();return;}
            float dt=Time.deltaTime;
            cooldown=Mathf.Max(0,cooldown-dt);repath-=dt;scan-=dt;
            if(target!=null&&(!target.Alive||target.Team==actor.Team))target=null;
            if(mission!=null&&!mission.Alive)mission=null;
            defenseCooldown-=dt;
            if(actor.Controlled)
            {
                if(autoDefense&&(target==null||Distance(transform.position,defenseAnchor)>16f||
                    Distance(target.transform.position,defenseAnchor)>18f))
                {EndDefense();return;}
                if(!autoDefense&&target==null&&defenseCooldown<=0&&scan<=0)
                {
                    scan=.65f;
                    var enemy=world.FindNearbyEnemyUnit(actor,Kind==FreeKingdomMilitaryKind.Archer?12f:10f);
                    if(enemy!=null)BeginDefense(enemy);
                }
            }
            if(OnMission)
            {
                if(target==null)Attack(mission);
                if(scan<=0&&target==mission)
                {
                    scan=.75f;
                    var nearby=world.FindHostile(actor,9f);
                    if(nearby!=null&&!nearby.Building&&nearby!=mission)Attack(nearby);
                }
            }
            if(autonomous&&!OnMission&&target!=null&&Distance(transform.position,guard)>27f)
            {target=null;engaging=false;motor.StopRoute();}
            if(target==null)
            {
                if(engaging){motor.StopRoute();engaging=false;}
                if(!autonomous||scan>0)return;
                scan=.75f;
                var enemy=world.FindHostile(actor,15f);
                if(enemy!=null&&Distance(enemy.transform.position,guard)<26f)Attack(enemy);
                else if(!motor.HasRoute&&Distance(transform.position,guard)>2f)motor.MoveTo(guard);
                return;
            }
            Vector3 delta=target.transform.position-transform.position;delta.y=0;
            float extra=target.Building?target.BlockRadius:0f;
            float distance=target.Site!=null?target.Site.DistanceTo(transform.position):Mathf.Max(0,delta.magnitude-extra);
            bool clear=Kind!=FreeKingdomMilitaryKind.Archer||distance>reach||world.ClearShot(actor,target);
            if(distance<=reach&&clear)
            {
                motor.StopRoute();
                if(delta.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(delta),360f*dt);
                if(cooldown<=0){target.Hurt(damage+(actor.Controlled&&world.PlayerArms?2:0),actor.Team);cooldown=interval;}
                return;
            }
            if(repath>0)return;
            repath=1.25f;
            if(target.Building&&motor.HasRoute)return;
            Vector3 center=target.transform.position;
            Vector3 toward=transform.position-center;toward.y=0;
            Vector3 primary=toward.sqrMagnitude>.01f?toward.normalized:Vector3.forward;
            Vector3 direction=Quaternion.Euler(0,routeAttempt*90,0)*primary;
            float stand=Kind==FreeKingdomMilitaryKind.Archer&&!clear?1.1f:Mathf.Max(1.1f,reach*.75f);
            Vector3 goal=target.Site!=null?target.Site.Approach(direction,stand):center+direction*(extra+stand);
            if(!(Kind==FreeKingdomMilitaryKind.Archer&&!clear&&Distance(transform.position,goal)<.6f)&&
                paths.Walkable(goal)&&motor.MoveTo(goal)){routeAttempt=0;return;}
            routeAttempt++;
            if(routeAttempt<4){repath=.4f;return;}
            routeAttempt=0;
            if(OnMission&&target==mission)
            {
                var obstacle=world.FindObstruction(actor,mission);
                if(obstacle!=null){Attack(obstacle);return;}
            }
            repath=2.5f;
        }
    }
}
