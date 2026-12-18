using System.Collections.Generic;
using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    internal static class FreeKingdomFarmCrops
    {
        public static Mesh Mud()
        {
            var mesh=new Mesh{name="Flooded paddy strips"};
            var v=new List<Vector3>();var c=new List<Color>();var t=new List<int>();
            const int n=14;
            for(int z=0;z<=n;z++)for(int x=0;x<=n;x++)
            {
                float xx=Mathf.Lerp(-2.69f,2.69f,x/(float)n),zz=Mathf.Lerp(-2.69f,2.69f,z/(float)n);
                float grain=Mathf.PerlinNoise(xx*1.4f+15,zz*1.4f+24);
                float row=.5f+.5f*Mathf.Sin((xx+2.4f)*Mathf.PI*2/.61f);
                v.Add(new Vector3(xx,.040f,zz));
                c.Add(Color.Lerp(new Color(.24f,.29f,.22f),new Color(.45f,.43f,.30f),grain*.67f+row*.22f));
            }
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)
            {
                int a=z*(n+1)+x,b=a+1,d=a+n+1,e=d+1;
                t.Add(a);t.Add(d);t.Add(e);t.Add(a);t.Add(e);t.Add(b);
            }
            mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(t,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);return mesh;
        }
        public static Mesh Create(bool ripe=false)
        {
            var v=new List<Vector3>();var c=new List<Color>();var t=new List<int>();
            void Tri(Vector3 a,Vector3 b,Vector3 d,Color color)
            {int i=v.Count;v.Add(a);v.Add(b);v.Add(d);c.Add(color);c.Add(color);c.Add(color);t.Add(i);t.Add(i+1);t.Add(i+2);}
            for(int row=0;row<9;row++)
            for(int plant=0;plant<10;plant++)
            {
                float variation=Mathf.PerlinNoise(row*.71f,plant*.83f);
                Vector3 p=new Vector3(-2.43f+row*.61f+(variation-.5f)*.12f,0,-2.45f+plant*.54f);
                for(int leaf=0;leaf<6;leaf++)
                {
                    float a=leaf*2.39996f+plant*.71f;
                    Vector3 dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    Vector3 side=Vector3.Cross(Vector3.up,dir);
                    float h=.29f+variation*.17f+leaf%3*.035f;
                    Color leafColor=ripe?Color.Lerp(new Color(.44f,.47f,.16f),new Color(.67f,.58f,.25f),variation):
                        Color.Lerp(new Color(.20f,.37f,.11f),new Color(.39f,.54f,.18f),variation);
                    Vector3 mid=p+dir*.045f+Vector3.up*h*.52f,tip=p+dir*.16f+Vector3.up*h*.81f;
                    Tri(p,mid-side*.017f,mid+side*.017f,leafColor);
                    Tri(mid-side*.017f,tip,mid+side*.017f,leafColor);
                    if(ripe&&leaf%2==0)
                    {
                        Vector3 stalk=p+dir*.035f+Vector3.up*h,grain=stalk+dir*.065f-Vector3.up*.04f;
                        Color gold=new Color(.76f,.62f,.29f);
                        Tri(p-side*.006f,p+side*.006f,stalk,gold);
                        for(int g=0;g<4;g++)
                        {
                            Vector3 q=Vector3.Lerp(stalk,grain,g/3f);
                            Tri(q-side*.012f,q+Vector3.up*.025f,q+side*.013f,gold);
                            Tri(q-dir*.012f,q+Vector3.up*.025f,q+dir*.013f,gold*.92f);
                        }
                    }
                }
            }
            var mesh=new Mesh{name="CEYLON natural rice seedlings and panicles"};
            mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);return mesh;
        }
    }
}
