using System.Collections.Generic;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    internal sealed class FreeKingdomResourceMeshes
    {
        private readonly List<Vector3> vertices=new List<Vector3>();
        private readonly List<Color> colors=new List<Color>();
        private readonly List<int> triangles=new List<int>();
        private void Tri(Vector3 a,Vector3 b,Vector3 c,Color color)
        {
            int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);
            colors.Add(color);colors.Add(color);colors.Add(color);
            triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
        }
        private void Rock(Vector3 center,Vector3 scale,Color color,bool gold)
        {
            const int N=7;
            Vector3 P(int i,bool upper)
            {
                float a=(i%N)*Mathf.PI*2/N;
                float r=.82f+.15f*Mathf.Sin((i%N)*2.1f);
                return center+new Vector3(Mathf.Cos(a)*scale.x*r*(upper?.58f:1f),
                    upper?scale.y*(.70f+.12f*Mathf.Sin(i%N)):0,
                    Mathf.Sin(a)*scale.z*r*(upper?.65f:1f));
            }
            for(int i=0;i<N;i++)
            {
                Color tint=color*(.83f+.10f*(i%4));tint.a=1;
                Vector3 a=P(i,false),b=P(i+1,false),c=P(i+1,true),d=P(i,true);
                Tri(a,b,c,tint);Tri(a,c,d,tint);
                Color top=gold&&i%3==0?new Color(.78f,.57f,.20f):color;
                Tri(d,c,center+new Vector3(.13f,scale.y,0),top);
                if(gold&&i%3==0)
                {
                    // Visible ore facet just above the rock surface.
                    Vector3 q=Vector3.Lerp(a,c,.48f);
                    Tri(Vector3.Lerp(a,d,.55f),q,Vector3.Lerp(c,d,.48f),new Color(.83f,.62f,.21f));
                }
            }
        }
        private void Foliage(Vector3 center,float radius,int seed)
        {
            for(int i=0;i<70;i++)
            {
                float a=i*2.39996f+seed, h=.12f+.62f*Mathf.Pow(Mathf.Abs(Mathf.Sin(i*1.83f)),.6f);
                float rad=radius*(.24f+.72f*Mathf.Sqrt(1-Mathf.Clamp01(h/.85f)));
                Vector3 dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)), side=Vector3.Cross(Vector3.up,dir);
                Vector3 start=center+dir*rad+Vector3.up*h,end=start+dir*.14f+Vector3.up*.07f;
                Vector3 middle=Vector3.Lerp(start,end,.5f);
                Color tint=Color.Lerp(new Color(.17f,.30f,.10f),new Color(.32f,.45f,.16f),.5f+.5f*Mathf.Sin(i*2.8f));
                Tri(start,middle+side*.044f,end,tint);Tri(start,end,middle-side*.044f,tint*.9f);
            }
        }
        public static Mesh Create(FreeKingdomResource kind)
        {
            var b=new FreeKingdomResourceMeshes();
            if(kind==FreeKingdomResource.Food)
            {
                b.Rock(new Vector3(-.35f,0,0),new Vector3(.74f,.67f,.64f),new Color(.22f,.34f,.13f),false);
                b.Rock(new Vector3(.42f,.05f,.08f),new Vector3(.59f,.61f,.59f),new Color(.18f,.29f,.10f),false);
                b.Foliage(new Vector3(-.31f,0,0),.78f,10);
                b.Foliage(new Vector3(.39f,0,.08f),.65f,30);
                for(int i=0;i<8;i++)
                {
                    float a=i*2.39996f;
                    b.Rock(new Vector3(Mathf.Cos(a)*.59f,.31f+(.09f*(i%4)),Mathf.Sin(a)*.53f),
                        new Vector3(.045f,.067f,.045f),new Color(.58f,.22f,.12f),false);
                }
            }
            else
            {
                bool gold=kind==FreeKingdomResource.Gold;
                Color color=gold?new Color(.42f,.36f,.25f):new Color(.41f,.42f,.39f);
                b.Rock(new Vector3(-.45f,0,.04f),new Vector3(.84f,1.02f,.82f),color,gold);
                b.Rock(new Vector3(.50f,0,.07f),new Vector3(.75f,.76f,.67f),color,gold);
                b.Rock(new Vector3(.12f,0,-.72f),new Vector3(.56f,.48f,.53f),color,gold);
            }
            var mesh=new Mesh{name="Gatherable "+kind};
            mesh.SetVertices(b.vertices);mesh.SetColors(b.colors);mesh.SetTriangles(b.triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
