using System.Collections.Generic;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Physical geometry is separate from the RTS pick collider and path footprint.
    internal static class FreeKingdomExplorationGeometry
    {
        public static MeshCollider Attach(GameObject owner,Mesh mesh,bool twoSided=false)
        {
            if(mesh==null)return null;
            var child=new GameObject("Exploration collision");child.transform.SetParent(owner.transform,false);
            var collision=child.AddComponent<MeshCollider>();collision.convex=false;collision.sharedMesh=mesh;
            if(twoSided)
            {
                // The reference-derived monuments contain both winding conventions.
                // A separate reversed collision mesh makes stairs/floors solid from above
                // and thin masonry surfaces solid from either direction.
                var reverse=new Mesh{name="Reverse masonry collision",indexFormat=mesh.indexFormat};
                reverse.vertices=mesh.vertices;var indices=mesh.triangles;
                for(int i=0;i<indices.Length;i+=3){int tmp=indices[i+1];indices[i+1]=indices[i+2];indices[i+2]=tmp;}
                reverse.triangles=indices;reverse.RecalculateBounds();
                var back=new GameObject("Reverse masonry collision");back.transform.SetParent(child.transform,false);
                var collider=back.AddComponent<MeshCollider>();collider.sharedMesh=reverse;
                back.AddComponent<FreeKingdomOwnedCollisionMesh>().Initialize(reverse);
            }
            return collision;
        }

        // A flat building pad with a continuous tapered earth skirt. Conforms to the
        // existing terrain without modifying the geographic heightmap or water mask.
        public static Mesh Grade(Transform site,Vector2 size,float depth,FreeKingdomGroundPaths paths,bool vatadage=false)
        {
            float margin=Mathf.Clamp(depth*2.8f,1.1f,5f);
            float hx=size.x*.5f,hz=size.y*.5f;
            int nx=Mathf.CeilToInt((size.x+margin*2)/.5f);
            int nz=Mathf.CeilToInt((size.y+margin*2)/.5f);
            var v=new List<Vector3>((nx+1)*(nz+1));var c=new List<Color>(v.Capacity);
            var t=new List<int>(nx*nz*6);
            for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++)
            {
                float lx=Mathf.Lerp(-hx-margin,hx+margin,x/(float)nx);
                float lz=Mathf.Lerp(-hz-margin,hz+margin,z/(float)nz);
                Vector3 local=new Vector3(lx,0,lz);
                Vector3 world=site.TransformPoint(local);
                float ground=paths.Ground(world).y-site.position.y;
                float dist=new Vector2(Mathf.Max(0,Mathf.Abs(lx)-hx),Mathf.Max(0,Mathf.Abs(lz)-hz)).magnitude;
                if(vatadage)
                {
                    float radial=Mathf.Max(0,new Vector2(lx,lz).magnitude-18.65f);
                    float avenue=new Vector2(Mathf.Max(0,Mathf.Abs(lx)-2.65f),Mathf.Max(0,Mathf.Max(-24.40f-lz,lz+17.6f))).magnitude;
                    dist=Mathf.Min(radial,avenue);
                }
                float blend=Mathf.SmoothStep(0,1,Mathf.Clamp01(dist/margin));
                if(!paths.CanExplore(world))blend=1;
                local.y=Mathf.Lerp(-.025f,ground-.045f,blend);
                float noise=Mathf.PerlinNoise(world.x*.35f,world.z*.35f);
                Color soil=Color.Lerp(new Color(.42f,.34f,.22f),new Color(.53f,.44f,.28f),noise);
                Color grass=Color.Lerp(new Color(.43f,.43f,.24f),new Color(.53f,.48f,.29f),noise);
                v.Add(local);c.Add(Color.Lerp(soil,grass,Mathf.SmoothStep(0,1,.35f+blend*.65f)));
            }
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)
            {
                int a=z*(nx+1)+x,b=a+1,d=a+nx+1,e=d+1;
                t.Add(a);t.Add(d);t.Add(e);t.Add(a);t.Add(e);t.Add(b);
            }
            var mesh=new Mesh{name="Terrain-conforming earth apron"};
            mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(t,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}
