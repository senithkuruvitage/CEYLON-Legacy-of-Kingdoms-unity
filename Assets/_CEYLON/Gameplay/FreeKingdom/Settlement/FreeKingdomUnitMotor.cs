using System.Collections.Generic;
using Ceylon.Core;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    internal sealed class FreeKingdomUnitMotor : MonoBehaviour
    {
        private FreeKingdomGroundPaths navigation;
        private List<Vector3> route;
        private int next;
        private float currentSpeed;
        public bool HasRoute=>route!=null&&next<route.Count;
        public bool TryGetDestination(out Vector3 destination)
        {
            destination=HasRoute?route[route.Count-1]:transform.position;return HasRoute;
        }
        public void StopRoute(){route=null;next=0;currentSpeed=0;}
        private LineRenderer ring;
        public float Speed {get;set;}=3.2f;
        public float RingRadius {get;set;}=.66f;
        public void Initialize(FreeKingdomGroundPaths paths,Material ringMaterial)
        {
            navigation=paths;
            var obj=new GameObject("Selection Ring");
            obj.transform.SetParent(transform,false);
            ring=obj.AddComponent<LineRenderer>();
            ring.sharedMaterial=ringMaterial;
            ring.useWorldSpace=true;ring.loop=true;ring.positionCount=32;
            ring.startWidth=.10f;ring.endWidth=.10f;
            ring.startColor=ring.endColor=Color.white;
            ring.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows=false;
            ring.enabled=false;
        }
        public void Select(bool selected)
        {
            if(ring!=null)
            {
                ring.enabled=selected;
                if(selected)UpdateRing();
            }
        }
        public bool MoveTo(Vector3 target)
        {
            if(!navigation.TryFind(transform.position,target,out var path))return false;
            route=path;next=0;return true;
        }
        private void Update()
        {
            if(navigation==null||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return;
            if(route!=null&&next<route.Count)
            {
                Vector3 p=transform.position,destination=route[next];
                Vector3 delta=destination-p;delta.y=0;
                float d=delta.magnitude;
                if(d>.025f)
                {
                    float desired=next==route.Count-1?Mathf.Min(Speed,Mathf.Max(.25f,Mathf.Sqrt(12f*d))):Speed;
                    currentSpeed=Mathf.MoveTowards(currentSpeed,desired,8f*Time.deltaTime);
                    Vector3 step=p+delta/d*Mathf.Min(d,currentSpeed*Mathf.Min(Time.deltaTime,.05f));
                    if(navigation.Walkable(step))
                    {
                        transform.position=navigation.Ground(step);
                        transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),360f*Time.deltaTime);
                    }
                    else { route=null;next=0; }
                }
                else {next++;if(!HasRoute)currentSpeed=0;}
            }
            if(ring!=null&&ring.enabled)UpdateRing();
        }
        private void UpdateRing()
        {
            Vector3 p=transform.position;
            for(int i=0;i<32;i++)
            {
                float a=i*Mathf.PI*2/32;
                Vector3 q=p+new Vector3(Mathf.Cos(a)*RingRadius,0,Mathf.Sin(a)*RingRadius);
                ring.SetPosition(i,navigation.Ground(q)+Vector3.up*.10f);
            }
        }
    }
}
