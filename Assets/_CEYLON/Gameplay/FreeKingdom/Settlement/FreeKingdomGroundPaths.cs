using System.Collections.Generic;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Bounded, on-demand A*; no giant navigation grid or runtime NavMesh bake.
    internal sealed class FreeKingdomGroundPaths
    {
        private const float Step=2f;
        private const int Budget=5000;
        private readonly Terrain terrain;
        private readonly FreeKingdomSriLankanLandscape landscape;
        private readonly FreeKingdomWaterSystem water;
        private readonly Collider shelter;
        private IReadOnlyList<FreeKingdomResourceNode> resourceNodes;
        private IReadOnlyList<FreeKingdomConstructionSite> buildings;
        private IReadOnlyList<FreeKingdomCombatant> combatants;
        public void SetCombatants(IReadOnlyList<FreeKingdomCombatant> actors)=>combatants=actors;
        public void SetBuildings(IReadOnlyList<FreeKingdomConstructionSite> sites)=>buildings=sites;
        public void SetResources(IReadOnlyList<FreeKingdomResourceNode> nodes)=>resourceNodes=nodes;
        private readonly Vector3 origin,size;
        private readonly Dictionary<Vector2Int,bool> passable=new Dictionary<Vector2Int,bool>();
        private static readonly Vector2Int[] Directions={new Vector2Int(1,0),new Vector2Int(-1,0),
            new Vector2Int(0,1),new Vector2Int(0,-1),new Vector2Int(1,1),new Vector2Int(-1,1),
            new Vector2Int(1,-1),new Vector2Int(-1,-1)};
        private sealed class Node
        {
            public Vector2Int Cell;
            public float G,F;
            public long Serial;
        }
        private sealed class Order : IComparer<Node>
        {
            public int Compare(Node a,Node b)
            {
                int c=a.F.CompareTo(b.F);
                if(c!=0)return c;
                c=b.G.CompareTo(a.G);
                return c!=0?c:a.Serial.CompareTo(b.Serial);
            }
        }
        public FreeKingdomGroundPaths(Terrain ground,FreeKingdomWaterSystem waterSystem,Collider building)
        {
            terrain=ground;water=waterSystem;shelter=building;
            landscape=ground.GetComponentInParent<FreeKingdomSriLankanLandscape>();
            origin=terrain.transform.position;size=terrain.terrainData.size;
        }
        public Vector3 HomeEntrance=>Ground(shelter.transform.TransformPoint(new Vector3(0,0,-4.4f)));
        public Vector3 HomeInterior=>Ground(shelter.transform.TransformPoint(new Vector3(0,0,-1.05f)));
        private bool HomeCorridor(Vector3 p)
        {
            if(shelter==null)return false;
            Vector3 q=shelter.transform.InverseTransformPoint(p);
            return Mathf.Abs(q.x)<.48f&&q.z>=-4.5f&&q.z<=-.95f;
        }
        public Vector3 Ground(Vector3 p)
        {
            p.y=origin.y+terrain.SampleHeight(p);
            if(HomeCorridor(p))
            {
                Vector3 q=shelter.transform.InverseTransformPoint(p);
                float floor=shelter.transform.position.y+.145f;
                p.y=Mathf.Lerp(p.y,Mathf.Max(p.y,floor),Mathf.InverseLerp(-3.25f,-2.10f,q.z));
            }
            if(buildings!=null)foreach(var site in buildings)
            {
                if(site==null||!site.Complete||site.Kind!=FreeKingdomBuildingKind.Farm)continue;
                Vector3 d=site.transform.InverseTransformPoint(p);
                if(Mathf.Abs(d.x)<site.Size.x*.5f&&Mathf.Abs(d.z)<site.Size.y*.5f)
                    p.y=Mathf.Max(p.y,site.transform.position.y+.035f);
            }
            return p;
        }
        // Exploration uses real geometry collision, not RTS building footprints.
        public bool InsideWorld(Vector3 p)
        {
            float x=p.x-origin.x,z=p.z-origin.z;
            return x>=.5f&&z>=.5f&&x<=size.x-.5f&&z<=size.z-.5f;
        }
        public bool CanExplore(Vector3 p)
        {
            float x=p.x-origin.x,z=p.z-origin.z;
            if(x<.5f||z<.5f||x>size.x-.5f||z>size.z-.5f)return false;
            return water==null||(!water.IsWaterAt(p)&&!water.IsWaterAt(p+Vector3.right*.3f)&&
                !water.IsWaterAt(p-Vector3.right*.3f)&&!water.IsWaterAt(p+Vector3.forward*.3f)&&
                !water.IsWaterAt(p-Vector3.forward*.3f));
        }
        public bool Walkable(Vector3 p)
        {
            float x=p.x-origin.x,z=p.z-origin.z;
            if(x<.5f||z<.5f||x>size.x-.5f||z>size.z-.5f)return false;
            // Cave is explored using the player's real mesh collisions; RTS agents
            // and building previews avoid the whole shelter footprint.
            if(landscape!=null&&landscape.CaveReserve(p))return false;
            if(shelter!=null)
            {
                Bounds b=shelter.bounds;
                if(p.x>b.min.x-.55f&&p.x<b.max.x+.55f&&p.z>b.min.z-.55f&&p.z<b.max.z+.55f&&!HomeCorridor(p))return false;
            }
            if(combatants!=null)
                foreach(var actor in combatants)if(actor!=null&&actor.Blocks(p))return false;
            if(buildings!=null)
                foreach(var site in buildings)if(site!=null&&site.Blocks(p))return false;
            if(resourceNodes!=null)
                foreach(var node in resourceNodes)
                    if(node!=null&&node.Blocks(p))return false;
            if(water!=null&&(water.IsWaterAt(p)||water.IsWaterAt(p+Vector3.right*.4f)||
               water.IsWaterAt(p-Vector3.right*.4f)||water.IsWaterAt(p+Vector3.forward*.4f)||
               water.IsWaterAt(p-Vector3.forward*.4f)))return false;
            return terrain.terrainData.GetSteepness(x/size.x,z/size.z)<=30f;
        }
        public bool ClearSegment(Vector3 a,Vector3 b)
        {
            a.y=b.y=0;
            int n=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/.45f));
            for(int i=0;i<=n;i++)
                if(!Walkable(Vector3.Lerp(a,b,i/(float)n)))return false;
            return true;
        }
        private Vector2Int Cell(Vector3 p)=>new Vector2Int(Mathf.FloorToInt((p.x-origin.x)/Step),Mathf.FloorToInt((p.z-origin.z)/Step));
        private Vector3 Point(Vector2Int c)=>origin+new Vector3((c.x+.5f)*Step,0,(c.y+.5f)*Step);
        private bool Pass(Vector2Int c)
        {
            if(!passable.TryGetValue(c,out bool result))
            {
                result=Walkable(Point(c));passable[c]=result;
            }
            return result;
        }
        private bool Link(Vector3 p,out Vector2Int cell)
        {
            Vector2Int center=Cell(p);
            cell=center;float best=float.MaxValue;bool found=false;
            for(int z=-2;z<=2;z++)
            for(int x=-2;x<=2;x++)
            {
                Vector2Int c=center+new Vector2Int(x,z);
                float d=(Point(c)-new Vector3(p.x,origin.y,p.z)).sqrMagnitude;
                if(d>=best||!Pass(c)||!ClearSegment(p,Point(c)))continue;
                best=d;cell=c;found=true;
            }
            return found;
        }
        private static float Heuristic(Vector2Int a,Vector2Int b)
        {
            int x=Mathf.Abs(a.x-b.x),z=Mathf.Abs(a.y-b.y);
            return Mathf.Max(x,z)+.41421356f*Mathf.Min(x,z);
        }
        public bool TryFind(Vector3 start,Vector3 goal,out List<Vector3> path)
        {
            path=null;
            if(!Walkable(goal))return false;
            if(ClearSegment(start,goal))
            {
                path=new List<Vector3>{Ground(goal)};return true;
            }
            if(HomeCorridor(start)&&(start-HomeEntrance).sqrMagnitude>.35f*.35f)
            {
                if(!TryFind(HomeEntrance,goal,out path))return false;
                path.Insert(0,HomeEntrance);return true;
            }
            passable.Clear();
            if(!Link(start,out Vector2Int first)||!Link(goal,out Vector2Int last))return false;
            var open=new SortedSet<Node>(new Order());
            var costs=new Dictionary<Vector2Int,float>();
            var parents=new Dictionary<Vector2Int,Vector2Int>();
            long serial=0;int visited=0;
            costs[first]=0f;
            open.Add(new Node{Cell=first,G=0,F=Heuristic(first,last),Serial=serial++});
            while(open.Count>0&&visited<Budget)
            {
                Node current=open.Min;open.Remove(current);
                if(current.G>costs[current.Cell]+.001f)continue;
                visited++;
                if(current.Cell==last)
                {
                    var reverse=new List<Vector3>();
                    Vector2Int c=last;
                    reverse.Add(Ground(Point(c)));
                    while(c!=first)
                    {
                        c=parents[c];reverse.Add(Ground(Point(c)));
                    }
                    reverse.Reverse();reverse.Add(Ground(goal));
                    // Remove collinear/visible turns with a short greedy lookahead.
                    path=new List<Vector3>();Vector3 p=start;
                    int i=0;
                    while(i<reverse.Count)
                    {
                        int j=Mathf.Min(reverse.Count-1,i+12);
                        while(j>i&&!ClearSegment(p,reverse[j]))j--;
                        path.Add(reverse[j]);p=reverse[j];i=j+1;
                    }
                    return true;
                }
                foreach(Vector2Int offset in Directions)
                {
                    Vector2Int next=current.Cell+offset;
                    if(!Pass(next))continue;
                    bool diagonal=offset.x!=0&&offset.y!=0;
                    if(diagonal&&(!Pass(current.Cell+new Vector2Int(offset.x,0))||
                       !Pass(current.Cell+new Vector2Int(0,offset.y))))continue;
                    if(!ClearSegment(Point(current.Cell),Point(next)))continue;
                    float cost=current.G+(diagonal?1.41421356f:1f);
                    if(costs.TryGetValue(next,out float old)&&old<=cost)continue;
                    costs[next]=cost;parents[next]=current.Cell;
                    open.Add(new Node{Cell=next,G=cost,F=cost+Heuristic(next,last),Serial=serial++});
                }
            }
            return false;
        }
    }
}
