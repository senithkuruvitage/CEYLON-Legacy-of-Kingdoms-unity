using System.Collections.Generic;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Original simple meshes. Shapes are artistic placeholders, not reconstructed monuments.
    internal sealed class FreeKingdomSettlementMeshes
    {
        private readonly List<Vector3> vertices=new List<Vector3>();
        private readonly List<Color> colors=new List<Color>();
        private readonly List<int> triangles=new List<int>();
        private static readonly Color Soil=new Color(.38f,.24f,.13f);
        private static readonly Color Clay=new Color(.61f,.44f,.26f);
        private static readonly Color Timber=new Color(.25f,.16f,.09f);
        private static readonly Color Thatch=new Color(.49f,.36f,.16f);
        private static Color Tone(Color c,float mul)=>new Color(c.r*mul,c.g*mul,c.b*mul,1f);

        private void Tri(Vector3 a,Vector3 b,Vector3 c,Color color)
        {
            int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);
            colors.Add(color);colors.Add(color);colors.Add(color);
            triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
        }
        private void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
        {
            Tri(a,b,c,color);Tri(a,c,d,color);
        }
        private void Box(Vector3 center,Vector3 size,Color color)
        {
            Vector3 h=size*.5f;
            Vector3 a=center+new Vector3(-h.x,-h.y,-h.z),b=center+new Vector3(h.x,-h.y,-h.z);
            Vector3 c=center+new Vector3(h.x,-h.y,h.z),d=center+new Vector3(-h.x,-h.y,h.z);
            Vector3 e=a+Vector3.up*size.y,f=b+Vector3.up*size.y,g=c+Vector3.up*size.y,k=d+Vector3.up*size.y;
            Quad(a,e,f,b,color);Quad(b,f,g,c,Tone(color,.92f));Quad(c,g,k,d,color);
            Quad(d,k,e,a,Tone(color,.92f));Quad(e,k,g,f,Tone(color,1.08f));Quad(d,a,b,c,Tone(color,.76f));
        }
        private void Tube(Vector3 a,Vector3 b,float r0,float r1,int sides,Color color)
        {
            Vector3 axis=(b-a).normalized;
            Vector3 side=Vector3.Cross(axis,Vector3.forward).normalized;
            if(side.sqrMagnitude<.1f)side=Vector3.Cross(axis,Vector3.right).normalized;
            Vector3 front=Vector3.Cross(side,axis).normalized;
            for(int i=0;i<sides;i++)
            {
                float t0=i*Mathf.PI*2/sides,t1=(i+1)*Mathf.PI*2/sides;
                Vector3 n0=side*Mathf.Cos(t0)+front*Mathf.Sin(t0),n1=side*Mathf.Cos(t1)+front*Mathf.Sin(t1);
                Quad(a+n0*r0,a+n1*r0,b+n1*r1,b+n0*r1,Tone(color,i%2==0?1f:.9f));
                Tri(a,a+n1*r0,a+n0*r0,color);
                Tri(b,b+n0*r1,b+n1*r1,color);
            }
        }
        private void Ball(Vector3 center,Vector3 size,Color color)
        {
            const int sides=8,bands=4;
            for(int j=0;j<bands;j++)
            for(int i=0;i<sides;i++)
            {
                Vector3 Point(int y,int x)
                {
                    float p=y*Mathf.PI/bands,t=x*Mathf.PI*2/sides;
                    return center+new Vector3(Mathf.Sin(p)*Mathf.Cos(t)*size.x,Mathf.Cos(p)*size.y,Mathf.Sin(p)*Mathf.Sin(t)*size.z);
                }
                Vector3 a=Point(j,i),b=Point(j,i+1),c=Point(j+1,i+1),d=Point(j+1,i);
                if(j>0)Tri(a,b,c,color);
                if(j<bands-1)Tri(a,c,d,color);
            }
        }
        private Mesh Build(string name)
        {
            var mesh=new Mesh { name=name };
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(false);
            return mesh;
        }
        public static Mesh Shelter(Color team)
        {
            return FreeKingdomArchitectureMeshes.House(6.8f,5.6f,2.65f,4.33f,team);
        }
        public static Mesh Villager(Color team)
        {
            var b=new FreeKingdomSettlementMeshes();
            Color skin=new Color(.50f,.30f,.19f),cloth=new Color(.65f,.56f,.40f),hair=new Color(.11f,.08f,.06f);
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*.13f;
                b.Tube(new Vector3(x,.09f,0),new Vector3(x,.72f,0),.065f,.09f,6,skin);
                b.Box(new Vector3(x,.085f,-.065f),new Vector3(.15f,.13f,.26f),skin);
                Vector3 shoulder=new Vector3(side*.23f,1.37f,0),hand=new Vector3(side*.34f,.88f,-.03f);
                b.Tube(shoulder,hand,.07f,.055f,6,skin);
                b.Ball(hand,new Vector3(.065f,.075f,.06f),skin);
            }
            b.Tube(new Vector3(0,.65f,0),new Vector3(0,1.09f,0),.27f,.19f,8,cloth);
            b.Tube(new Vector3(0,1.05f,0),new Vector3(0,1.45f,0),.18f,.22f,8,team);
            b.Tube(new Vector3(0,1.42f,0),new Vector3(0,1.54f,0),.075f,.075f,6,skin);
            b.Ball(new Vector3(0,1.65f,0),new Vector3(.13f,.16f,.13f),skin);
            b.Ball(new Vector3(0,1.74f,.025f),new Vector3(.135f,.10f,.13f),hair);
            return b.Build("Starting Villager Prototype");
        }
    }
}
