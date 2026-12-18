using System.Collections.Generic;
using Ceylon.Core;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    internal sealed class FreeKingdomBuilder : MonoBehaviour
    {
        private FreeKingdomUnitMotor motor;
        private FreeKingdomGroundPaths paths;
        private FreeKingdomConstructionSite site;
        private readonly Queue<FreeKingdomConstructionSite> queue=new Queue<FreeKingdomConstructionSite>();
        private Vector3 destination;
        private float angle,retry;
        private int side;
        private bool assignedRoute;
        public bool Working=>site!=null&&Arrived();
        public bool Busy=>site!=null||queue.Count>0;
        public string JobStatus=>site==null?"Queued construction":(Arrived()?"Building ":motor.HasRoute?"Going to ":"Finding route to ")+site.Kind+(queue.Count>0?" ("+queue.Count+" queued)":"");
        public void Initialize(FreeKingdomUnitMotor movement,FreeKingdomGroundPaths nav,int id)
        {motor=movement;paths=nav;angle=id*2.39996f;retry=(id%7)*.08f;}
        public void Cancel()
        {
            if(site!=null)site.RemoveBuilder(this);
            site=null;queue.Clear();assignedRoute=false;
            if(motor!=null)motor.StopRoute();
        }
        public bool Assign(FreeKingdomConstructionSite target,bool append=false)
        {
            var villager=GetComponent<FreeKingdomVillager>();
            if(target==null||target.Complete||villager==null||villager.Profession!=FreeKingdomProfession.Builder)return false;
            if(append&&Busy)
            {
                if(site!=target&&!queue.Contains(target))queue.Enqueue(target);
                return true;
            }
            Cancel();
            GetComponent<FreeKingdomGatherer>()?.Cancel();
            StartSite(target);return true;
        }
        private void StartSite(FreeKingdomConstructionSite target)
        {
            site=target;site.AddBuilder(this);assignedRoute=false;side=0;
            retry=.1f+Mathf.Repeat(angle,.4f);
        }
        private bool NextSite()
        {
            while(queue.Count>0)
            {
                var next=queue.Dequeue();
                if(next==null||next.Complete)continue;
                StartSite(next);return true;
            }
            return false;
        }
        private bool Arrived()
        {
            if(site==null||!assignedRoute||motor.HasRoute)return false;
            Vector3 d=transform.position-destination;d.y=0;
            return d.sqrMagnitude<.32f*.32f&&site.DistanceTo(transform.position)<2.1f&&paths.Walkable(transform.position);
        }
        public bool WorkingOn(FreeKingdomConstructionSite target)=>site==target&&Arrived();
        private void Update()
        {
            if(motor==null||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return;
            if(site==null)
            {
                if(assignedRoute){motor.StopRoute();assignedRoute=false;}
                NextSite();return;
            }
            if(site.Complete)
            {
                site=null;motor.StopRoute();assignedRoute=false;NextSite();return;
            }
            if(motor.HasRoute||Arrived())return;
            retry-=Time.deltaTime;
            if(retry>0)return;
            // Use the actual rotated rectangular footprint, not an approximate circular radius.
            // One A* request at a time; retry alternative sides if temporarily blocked.
            float a=angle+side*Mathf.PI*.25f;side=(side+1)%8;
            Vector3 pos=site.Approach(new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),1.35f);
            if(paths.Walkable(pos)&&motor.MoveTo(pos))
            {destination=pos;assignedRoute=true;retry=.45f;return;}
            assignedRoute=false;retry=side==0?2.0f:.4f;
        }
    }
}
