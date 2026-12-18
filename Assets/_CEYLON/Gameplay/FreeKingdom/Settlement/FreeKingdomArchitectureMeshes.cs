using System.Collections.Generic;
using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    // A single batched mesh per building, with meter-space UVs and explicit surface IDs.
    internal sealed class FreeKingdomArchitectureMeshes
    {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>(),surface=new List<Vector2>();
        readonly List<Color> color=new List<Color>();
        readonly List<int> triangles=new List<int>();
        const int Stone=1,Wood=2,Clay=3,Thatch=4,Cloth=5,Earth=6;
        static readonly Color Neutral=Color.white;
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int tag,Color tint)
        {
            int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
            float u=Vector3.Distance(a,b),v=Vector3.Distance(b,c);
            uv.Add(Vector2.zero);uv.Add(new Vector2(u,0));uv.Add(new Vector2(u,v));uv.Add(new Vector2(0,v));
            for(int j=0;j<4;j++){surface.Add(new Vector2(tag,0));color.Add(tint);}
            triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
        }
        void Box(Vector3 center,Vector3 size,int tag,Quaternion rot,Color tint)
        {
            Vector3 h=size*.5f;
            Vector3 P(float x,float y,float z)=>center+rot*new Vector3(x*h.x,y*h.y,z*h.z);
            var a=P(-1,-1,-1);var b=P(1,-1,-1);var c=P(1,-1,1);var d=P(-1,-1,1);
            var e=P(-1,1,-1);var f=P(1,1,-1);var g=P(1,1,1);var h1=P(-1,1,1);
            Quad(a,e,f,b,tag,tint);Quad(b,f,g,c,tag,tint);Quad(c,g,h1,d,tag,tint);
            Quad(d,h1,e,a,tag,tint);Quad(e,h1,g,f,tag,tint);Quad(d,a,b,c,tag,tint);
        }
        void Box(float x,float y,float z,float w,float h,float d,int tag)
            =>Box(new Vector3(x,y,z),new Vector3(w,h,d),tag,Quaternion.identity,Neutral);
        void Beam(Vector3 a,Vector3 b,float width,float depth,int tag=Wood)
        {
            var delta=b-a;if(delta.sqrMagnitude<.001f)return;
            Box((a+b)*.5f,new Vector3(width,delta.magnitude,depth),tag,Quaternion.FromToRotation(Vector3.up,delta.normalized),Neutral);
        }
        void Roof(float halfWidth,float halfDepth,float eave,float peak)
        {
            float slope=(peak-eave)/halfWidth,angle=Mathf.Atan(slope)*Mathf.Rad2Deg;
            // Interlocking thatch courses with a substantial underside and visible rafters.
            for(int side=-1;side<=1;side+=2)
            {
                int courses=Mathf.CeilToInt(halfWidth/.38f);
                float step=halfWidth/courses;
                for(int j=0;j<courses;j++)
                {
                    float x=(j+.5f)*step;
                    float variation=.93f+.065f*Mathf.Sin(j*3.7f+side);
                    Box(new Vector3(side*x,peak-x*slope,0),new Vector3(step*Mathf.Sqrt(1+slope*slope)+.11f,.15f,halfDepth*2+.05f*Mathf.Sin(j*1.5f)),
                        Thatch,Quaternion.Euler(0,0,-side*angle),new Color(variation,variation,variation));
                }
                for(int i=0;i<8;i++)
                {
                    float z=Mathf.Lerp(-halfDepth+.14f,halfDepth-.14f,i/7f);
                    Beam(new Vector3(0,peak-.15f,z),new Vector3(side*halfWidth,eave-.15f,z),.13f,.13f);
                }
                Box(side*halfWidth,eave-.10f,0,.14f,.19f,halfDepth*2,Wood);
            }
            Box(0,peak+.04f,0,.29f,.22f,halfDepth*2+.08f,Thatch);
        }
        void HouseBody(float w,float d,float h,float peak,Color team,bool store)
        {
            float x=w*.43f,z=d*.40f,door=1.68f,doorTop=Mathf.Min(h-.25f,2.15f);
            Box(0,-.04f,0,w*.91f,.26f,d*.91f,Stone);
            Box(0,.095f,0,w*.86f,.10f,d*.80f,Earth);
            Box(0,h*.5f,z,x*2,h,.20f,Clay);
            for(int side=-1;side<=1;side+=2)
            {
                float segment=x-door*.5f;
                Box(side*(door*.5f+segment*.5f),h*.5f,-z,segment,h,.22f,Clay);
                // Two-part walls and raised window sill leave a real opening.
                float window=1.05f;
                Box(side*x,.49f,0,.22f,.98f,z*2,Clay);
                Box(side*x,(1.85f+h)*.5f,0,.22f,h-1.85f,z*2,Clay);
                for(int j=-1;j<=1;j+=2)
                {
                    float span=z-window*.5f;
                    Box(side*x,1.415f,j*(window*.5f+span*.5f),.22f,.87f,span,Clay);
                    Box(side*x,h*.5f,j*z,.26f,h,.26f,Wood);
                    Box(side*x,1.40f,j*window*.5f,.25f,.88f,.10f,Wood);
                }
                Box(side*x,.99f,0,.36f,.13f,window+.18f,Wood);
                Box(side*x,1.85f,0,.28f,.12f,window+.15f,Wood);
                Box(side*(door*.5f+.08f),doorTop*.5f,-z-.05f,.16f,doorTop,.27f,Wood);
                Box(side*x,h-.02f,0,.25f,.25f,z*2+.3f,Wood);
            }
            Box(0,(doorTop+h)*.5f,-z,door,h-doorTop,.22f,Clay);
            Box(0,doorTop,-z-.06f,door+.32f,.19f,.32f,Wood);
            Box(0,h-.02f,-z,x*2+.27f,.23f,.25f,Wood);
            Box(0,h-.02f,z,x*2+.27f,.23f,.25f,Wood);
            // Gable infill with stepped timber siding, not a solid interior ceiling.
            int boards=6;
            for(int j=0;j<boards;j++)
            {
                float frac=(j+.5f)/boards;
                float yy=h+(peak-h)*frac;
                for(int sign=-1;sign<=1;sign+=2)
                    Box(0,yy,sign*z,w*.93f*(1-frac),(peak-h)/boards+.03f,.13f,Wood);
            }
            Roof(w*.54f,d*.56f,h+.03f,peak);
            Box(0,.055f,-z-.32f,door+.25f,.13f,.70f,Stone);
            Box(w*.25f,.54f,z*.57f,w*.27f,.12f,.60f,Wood);
            for(int j=-1;j<=1;j+=2)Box(w*.25f+j*w*.10f,.30f,z*.57f,.14f,.45f,.45f,Wood);
            Box(-w*.25f,.16f,z*.22f,1.05f,.035f,1.65f,Thatch);
            if(store)
            {
                for(int i=0;i<3;i++)Box(w*.28f,.37f,-z*.60f+i*.65f,.55f,.48f,.55f,Wood);
            }
            Box(new Vector3(-x+.34f,1.60f,-z-.16f),new Vector3(.46f,.65f,.045f),Cloth,Quaternion.identity,team);
        }
        void Tower(Color team)
        {
            Box(0,-.08f,0,3.5f,.30f,3.5f,Stone);
            const float deck=2.58f;
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
            {
                Box(x*1.5f,.21f,z*1.5f,.44f,.42f,.44f,Stone);
                Box(x*1.5f,2.36f,z*1.5f,.25f,4.3f,.25f,Wood);
            }
            for(int side=-1;side<=1;side+=2)
            {
                Beam(new Vector3(side*1.5f,.55f,-1.38f),new Vector3(side*1.5f,2.45f,1.38f),.15f,.15f);
                Beam(new Vector3(side*1.5f,.55f,1.38f),new Vector3(side*1.5f,2.45f,-1.38f),.15f,.15f);
                Box(side*1.50f,deck-.17f,0,.22f,.28f,3.1f,Wood);
                Box(side*1.50f,deck+.94f,0,.13f,.15f,3.20f,Wood);
                for(int j=0;j<5;j++)Box(side*1.5f,deck+.50f,-1.25f+j*.625f,.10f,.89f,.10f,Wood);
            }
            // A real stair opening occupies the left half; the right half is a walkable deck.
            for(int j=0;j<12;j++)
            {
                float zz=-1.5f+j*.25f;
                Box(.78f,deck-.075f,zz,1.45f,.15f,.247f,Wood);
            }
            Box(-.70f,deck-.075f,1.36f,1.49f,.15f,.54f,Wood);
            for(int j=0;j<12;j++)
            {
                float yy=.15f+j*.21f,zz=-1.57f+j*.25f;
                Box(-.69f,yy,zz,1.14f,.18f,.30f,Wood);
            }
            for(int side=-1;side<=1;side+=2)
            {
                float xx=-.69f+side*.62f;
                Beam(new Vector3(xx,.08f,-1.71f),new Vector3(xx,deck,1.48f),.14f,.19f);
                Beam(new Vector3(xx,.95f,-1.63f),side<0?new Vector3(xx,deck+.84f,1.48f):new Vector3(xx,1.95f,-.25f),.09f,.10f);
                for(int j=0;j<(side<0?4:2);j++)Box(xx,.54f+j*.63f,-1.57f+j*.75f,.09f,.81f,.09f,Wood);
            }
            Box(0,deck+.94f,1.52f,3.12f,.15f,.13f,Wood);
            Box(.78f,deck+.94f,-1.52f,1.50f,.15f,.13f,Wood);
            for(int j=0;j<5;j++)Box(-1.25f+j*.625f,deck+.50f,1.52f,.10f,.89f,.10f,Wood);
            Box(0,4.48f,1.50f,3.12f,.20f,.20f,Wood);Box(0,4.48f,-1.50f,3.12f,.20f,.20f,Wood);
            Roof(1.94f,1.95f,4.58f,5.52f);
            Box(new Vector3(.72f,deck+.49f,-1.61f),new Vector3(.91f,.62f,.045f),Cloth,Quaternion.identity,team);
        }
        public static Mesh Farm()
        {
            var b=new FreeKingdomArchitectureMeshes();
            b.Box(0,-.035f,0,5.86f,.08f,5.86f,Earth);
            for(int side=-1;side<=1;side+=2)
            {
                b.Box(side*2.82f,.035f,0,.22f,.12f,5.86f,Earth);
                b.Box(0,.035f,side*2.82f,5.86f,.12f,.22f,Earth);
            }
            return b.Build("Ground-level earthen rice paddy");
        }
        Mesh Build(string name)
        {
            var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetUVs(1,surface);
            mesh.SetColors(color);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        public static Mesh House(float w,float d,float h,float peak,Color team,bool store=false)
        {var b=new FreeKingdomArchitectureMeshes();b.HouseBody(w,d,h,peak,team,store);return b.Build("Detailed timber and thatch dwelling");}
        public static Mesh Watchtower(Color team)
        {var b=new FreeKingdomArchitectureMeshes();b.Tower(team);return b.Build("Braced watchtower with stairs");}
    }
}
