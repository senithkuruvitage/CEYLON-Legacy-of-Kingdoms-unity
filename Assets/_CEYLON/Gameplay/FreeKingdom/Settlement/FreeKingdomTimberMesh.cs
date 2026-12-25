using System.Collections.Generic;
using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    internal static class FreeKingdomTimberMesh
    {
        // Clip the original tree mesh at a waist-height cut. The upper part pivots at
        // the actual cut surface; the lower part stays in place until timber is cleared.
        public static Mesh SplitTree(Mesh source,float cut,bool upper)
        {
            var input=source.vertices;var original=source.colors;var indices=source.triangles;
            var v=new List<Vector3>();var c=new List<Color>();var t=new List<int>();
            var polygon=new List<Vector3>(4);var tint=new List<Color>(4);
            Vector3 offset=upper?Vector3.up*cut:Vector3.zero;
            bool Inside(Vector3 p)=>upper?p.y>=cut:p.y<=cut;
            void Add(Vector3 p,Color color){v.Add(p-offset);c.Add(color);}
            for(int i=0;i<indices.Length;i+=3)
            {
                polygon.Clear();tint.Clear();
                for(int j=0;j<3;j++)
                {
                    int a=indices[i+j],b=indices[i+(j+1)%3];
                    Vector3 pa=input[a],pb=input[b];Color ca=original[a],cb=original[b];
                    bool ia=Inside(pa),ib=Inside(pb);
                    if(ia){polygon.Add(pa);tint.Add(ca);}
                    if(ia!=ib)
                    {
                        float k=(cut-pa.y)/(pb.y-pa.y);
                        polygon.Add(Vector3.Lerp(pa,pb,k));tint.Add(Color.Lerp(ca,cb,k));
                    }
                }
                if(polygon.Count<3)continue;
                int start=v.Count;
                for(int j=0;j<polygon.Count;j++)Add(polygon[j],tint[j]);
                for(int j=1;j<polygon.Count-1;j++)t.AddRange(new[]{start,start+j,start+j+1});
            }
            // Cap the cross-section, slightly inset from the original bark.
            Vector3 center=new Vector3(.15f*cut/3.5f,cut,.10f*cut/3.5f);
            float radius=Mathf.Lerp(.58f,.25f,cut/3.5f)*.94f;
            for(int ring=0;ring<5;ring++)
            for(int i=0;i<24;i++)
            {
                float a=i*Mathf.PI*2/24,b=(i+1)*Mathf.PI*2/24;
                Vector3 x=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),y=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                float ro=radius*(1-ring*.2f),ri=radius*(1-(ring+1)*.2f);
                Color wood=ring%2==0?new Color(.77f,.56f,.31f,0):new Color(.62f,.39f,.21f,0);
                int k=v.Count;Add(center+x*ro,wood);Add(center+y*ro,wood);Add(center+y*ri,wood);Add(center+x*ri,wood);
                t.AddRange(upper?new[]{k,k+1,k+2,k,k+2,k+3}:new[]{k,k+2,k+1,k,k+3,k+2});
            }
            var mesh=new Mesh{name=upper?"Felled upper trunk":"Cut tree stump"};
            if(v.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        public static Mesh CreatePile(bool carried=false)
        {
            var vertices=new List<Vector3>();var colors=new List<Color>();var triangles=new List<int>();
            void V(Vector3 p,Color c){vertices.Add(p);colors.Add(c);}
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
            {int n=vertices.Count;V(a,color);V(b,color);V(c,color);V(d,color);triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
            void Log(Vector3 c,float length,float r,int seed)
            {
                const int n=20;
                Vector3 a=c-Vector3.right*length*.5f,b=c+Vector3.right*length*.5f;
                for(int i=0;i<n;i++)
                {
                    float t=i*2*Mathf.PI/n,u=(i+1)*2*Mathf.PI/n;
                    Vector3 v=new Vector3(0,Mathf.Cos(t),Mathf.Sin(t)),w=new Vector3(0,Mathf.Cos(u),Mathf.Sin(u));
                    float tint=.8f+.2f*Mathf.Sin(i*5.7f+seed);
                    Quad(a+v*r,a+w*r,b+w*r,b+v*r,new Color(.32f,.21f,.12f)*tint);
                    for(int ring=0;ring<5;ring++)
                    {
                        float outer=r*(1-ring*.19f),inner=ring==4?0:outer-r*.19f;
                        Color cut=ring==0?new Color(.45f,.28f,.15f):ring%2==0?new Color(.73f,.56f,.34f):new Color(.83f,.66f,.42f);
                        Quad(a+v*outer,a+v*inner,a+w*inner,a+w*outer,cut);
                        Quad(b+w*outer,b+w*inner,b+v*inner,b+v*outer,cut);
                    }
                }
            }
            float rad=carried?.093f:.16f,len=carried?.82f:1.28f;
            Log(new Vector3(0,rad,-rad),len,rad,1);
            Log(new Vector3(.025f,rad,rad),len*.94f,rad,2);
            Log(new Vector3(-.035f,rad*2.72f,0),len*.91f,rad,3);
            var mesh=new Mesh{name=carried?"Three carried logs":"Three cut logs"};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}
