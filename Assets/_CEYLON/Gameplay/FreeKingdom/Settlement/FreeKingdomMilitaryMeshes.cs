using System.Collections.Generic;
using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    internal sealed class FreeKingdomMilitaryMeshes
    {
        private readonly List<Vector3> v=new List<Vector3>();
        private readonly List<Color> c=new List<Color>();
        private readonly List<int> t=new List<int>();
        private void Tri(Vector3 a,Vector3 b,Vector3 d,Color color)
        {int i=v.Count;v.Add(a);v.Add(b);v.Add(d);c.Add(color);c.Add(color);c.Add(color);t.Add(i);t.Add(i+1);t.Add(i+2);}
        private void Quad(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Color color){Tri(a,b,d,color);Tri(a,d,e,color);}
        private void Box(Vector3 center,Vector3 size,Color color)
        {
            Vector3 h=size*.5f;
            Vector3 a=center+new Vector3(-h.x,-h.y,-h.z),b=center+new Vector3(h.x,-h.y,-h.z);
            Vector3 d=center+new Vector3(h.x,-h.y,h.z),e=center+new Vector3(-h.x,-h.y,h.z);
            Vector3 f=a+Vector3.up*size.y,g=b+Vector3.up*size.y,k=d+Vector3.up*size.y,l=e+Vector3.up*size.y;
            Quad(a,f,g,b,color);Quad(b,g,k,d,color);Quad(d,k,l,e,color);Quad(e,l,f,a,color);
            Quad(f,l,k,g,color);Quad(e,a,b,d,color);
        }
        public static Mesh Horse(Color team)
        {
            var b=new FreeKingdomMilitaryMeshes();
            Color hide=new Color(.34f,.19f,.10f),mane=new Color(.15f,.10f,.07f),hoof=new Color(.12f,.11f,.09f);
            b.Box(new Vector3(0,1.08f,0),new Vector3(.75f,.70f,1.65f),hide);
            b.Box(new Vector3(0,1.47f,.63f),new Vector3(.48f,.9f,.48f),hide);
            b.Box(new Vector3(0,1.92f,.9f),new Vector3(.43f,.44f,.72f),hide);
            b.Box(new Vector3(0,1.82f,1.25f),new Vector3(.36f,.25f,.24f),hide*.75f);
            b.Box(new Vector3(0,1.48f,.42f),new Vector3(.13f,.83f,.22f),mane);
            b.Box(new Vector3(0,.8f,-.91f),new Vector3(.18f,.85f,.18f),mane);
            for(int x=-1;x<=1;x+=2)
            {
                b.Box(new Vector3(x*.15f,2.19f,.72f),new Vector3(.11f,.25f,.13f),hide);
                for(int z=-1;z<=1;z+=2)
                {
                    b.Box(new Vector3(x*.26f,.50f,z*.6f),new Vector3(.19f,.95f,.23f),hide);
                    b.Box(new Vector3(x*.26f,.08f,z*.6f+.04f),new Vector3(.23f,.16f,.28f),hoof);
                }
            }
            b.Box(new Vector3(0,1.43f,-.12f),new Vector3(.87f,.12f,.83f),team);
            b.Box(new Vector3(0,1.51f,-.12f),new Vector3(.54f,.13f,.52f),mane);
            var mesh=new Mesh{name="CEYLON cavalry horse"};
            mesh.SetVertices(b.v);mesh.SetColors(b.c);mesh.SetTriangles(b.t,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);return mesh;
        }
        public static Mesh Equipment(FreeKingdomMilitaryKind kind,Color team)
        {
            var b=new FreeKingdomMilitaryMeshes();
            Color timber=new Color(.33f,.20f,.095f),metal=new Color(.46f,.49f,.45f);
            if(kind!=FreeKingdomMilitaryKind.Archer)
            {
                b.Box(new Vector3(.39f,1.14f,.06f),new Vector3(.055f,2.2f,.055f),timber);
                b.Tri(new Vector3(.39f,2.43f,.06f),new Vector3(.30f,2.15f,.06f),new Vector3(.48f,2.15f,.06f),metal);
                Vector3 center=new Vector3(-.34f,1.08f,-.19f);
                for(int i=0;i<8;i++)
                {
                    float a=i*Mathf.PI/4,d=(i+1)*Mathf.PI/4;
                    b.Tri(center+Vector3.back*.045f,center+new Vector3(Mathf.Cos(a)*.32f,Mathf.Sin(a)*.36f,0),
                        center+new Vector3(Mathf.Cos(d)*.32f,Mathf.Sin(d)*.36f,0),i%2==0?team:metal);
                }
            }
            else
            {
                for(int i=0;i<7;i++)
                {
                    float a=i/7f*Mathf.PI,beta=(i+1)/7f*Mathf.PI;
                    Vector3 p=new Vector3(.38f+Mathf.Sin(a)*.35f,.55f+1.25f*i/7f,-.06f);
                    Vector3 q=new Vector3(.38f+Mathf.Sin(beta)*.35f,.55f+1.25f*(i+1)/7f,-.06f);
                    b.Quad(p+Vector3.forward*.04f,q+Vector3.forward*.04f,q-Vector3.forward*.04f,p-Vector3.forward*.04f,timber);
                }
                b.Box(new Vector3(.38f,1.17f,-.06f),new Vector3(.018f,1.25f,.018f),new Color(.80f,.70f,.45f));
                b.Box(new Vector3(0,1.18f,.18f),new Vector3(.19f,.55f,.20f),timber);
            }
            b.Box(new Vector3(0,1.72f,.025f),new Vector3(.30f,.12f,.28f),metal);
            var mesh=new Mesh{name="CEYLON "+kind+" equipment"};
            mesh.SetVertices(b.v);mesh.SetColors(b.c);mesh.SetTriangles(b.t,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);return mesh;
        }
    }
}
