using System.Collections.Generic;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Original procedural meshes: detailed nearby silhouettes and economical distant LODs.
    internal sealed class FreeKingdomVegetationMeshes
    {
        private readonly List<Vector3> verts=new List<Vector3>();
        private readonly List<Color> colors=new List<Color>();
        private readonly List<int> tris=new List<int>();
        private static readonly Color Bark=new Color(.29f,.20f,.12f);
        private static readonly Color Leaf=new Color(.19f,.37f,.13f);
        private static readonly Color LightLeaf=new Color(.27f,.43f,.16f);
        private static readonly Color DarkLeaf=new Color(.12f,.27f,.09f);

        private static float Noise(int n)
        {
            unchecked { uint h=(uint)n*747796405u+2891336453u; h=((h>>((int)(h>>28)+4))^h)*277803737u; return ((h>>22)^h)/4294967295f; }
        }
        private static Color Shade(Color c,float amount,float wind)
        {
            return new Color(c.r*amount,c.g*amount,c.b*amount,wind);
        }
        private void Tri(Vector3 a,Vector3 b,Vector3 c,Color color)
        {
            int i=verts.Count;verts.Add(a);verts.Add(b);verts.Add(c);
            colors.Add(color);colors.Add(color);colors.Add(color);
            tris.Add(i);tris.Add(i+1);tris.Add(i+2);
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
                Vector3 n0=side*Mathf.Cos(t0)+front*Mathf.Sin(t0);
                Vector3 n1=side*Mathf.Cos(t1)+front*Mathf.Sin(t1);
                Vector3 p=a+n0*r0,q=a+n1*r0,r=b+n1*r1,s=b+n0*r1;
                Color c=Shade(color,.76f+Noise(i+31)*.31f,0);
                Tri(p,q,r,c);Tri(p,r,s,c);
            }
        }
        private static Vector3 Ring(Vector3 center,Vector3 size,int j,int i,int bands,int sides,int seed)
        {
            float phi=j*Mathf.PI/bands,theta=(i%sides)*Mathf.PI*2/sides;
            float irregular=(j==0||j==bands)?1f:.82f+Noise(seed+j*83+(i%sides)*19)*.34f;
            return center+new Vector3(Mathf.Sin(phi)*Mathf.Cos(theta)*size.x,
                Mathf.Cos(phi)*size.y,Mathf.Sin(phi)*Mathf.Sin(theta)*size.z)*irregular;
        }
        private void Crown(Vector3 center,Vector3 size,int sides,int bands,Color color,int seed,float wind)
        {
            for(int j=0;j<bands;j++)
            for(int i=0;i<sides;i++)
            {
                Vector3 a=Ring(center,size,j,i,bands,sides,seed);
                Vector3 b=Ring(center,size,j,i+1,bands,sides,seed);
                Vector3 c=Ring(center,size,j+1,i+1,bands,sides,seed);
                Vector3 d=Ring(center,size,j+1,i,bands,sides,seed);
                Color tint=Shade(color,.77f+Noise(seed+i*13+j*47)*.43f,wind);
                if(j>0)Tri(a,b,c,tint);
                if(j<bands-1)Tri(a,c,d,tint);
            }
        }
        // Two folded triangles form one small leaf silhouette.
        private void LeafBlade(Vector3 start,Vector3 end,Vector3 side,float width,Color color)
        {
            Vector3 mid=Vector3.Lerp(start,end,.48f);
            Vector3 raised=mid+Vector3.up*width*.22f;
            Vector3 left=mid+side*width,right=mid-side*width;
            Tri(start,left,raised,color);Tri(left,end,raised,color);
            Color dark=Shade(color,.83f,color.a);
            Tri(start,raised,right,dark);Tri(raised,end,right,dark);
        }
        private void LeafClusters(Vector3 center,Vector3 size,int seed,int count)
        {
            for(int i=0;i<count;i++)
            {
                float angle=Noise(seed+i*17)*Mathf.PI*2;
                Vector3 dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                Vector3 side=Vector3.Cross(Vector3.up,dir);
                float height=(Noise(seed+i*23+7)-.35f)*size.y;
                Vector3 p=center+new Vector3(dir.x*size.x*.78f,height,dir.z*size.z*.78f);
                float len=.25f+Noise(seed+i*31+9)*.33f;
                Color tint=Shade(i%3==0?LightLeaf:Leaf,.78f+Noise(seed+i*47+3)*.43f,.85f);
                LeafBlade(p,p+dir*len+Vector3.down*.2f,side,len*.27f,tint);
            }
        }
        private void BroadTree(bool far)
        {
            Vector3 fork=new Vector3(.15f,3.5f,.1f);
            Tube(Vector3.zero,fork,.58f,.25f,far?5:9,Bark);
            Tube(fork,new Vector3(.0f,6.1f,.1f),.25f,.10f,far?5:7,Bark);
            if(far)
            {
                Crown(new Vector3(-1.25f,5.6f,-.3f),new Vector3(2.7f,1.8f,2.8f),6,3,DarkLeaf,31,.2f);
                Crown(new Vector3(1.25f,6.6f,.2f),new Vector3(3.1f,2.0f,2.9f),7,3,Leaf,47,.25f);
                return;
            }
            for(int i=0;i<4;i++)
            {
                float a=i*Mathf.PI*.5f+.35f;
                Vector3 outward=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 basePos=fork+outward*.14f;
                Vector3 elbow=basePos+outward*1.65f+Vector3.up*.9f;
                Vector3 tip=elbow+outward*1.05f+Vector3.up*1.1f;
                Tube(basePos,elbow,.23f,.12f,6,Bark);
                Tube(elbow,tip,.12f,.045f,5,Bark);
                Vector3 center=tip+Vector3.up*.65f;
                Vector3 size=new Vector3(2.05f,1.25f,1.8f);
                Crown(center,size,12,7,i%2==0?DarkLeaf:Leaf,70+i*99,.52f);
                for(int l=0;l<5;l++)
                {
                    float la=l*2.39996f+i;
                    Vector3 q=center+new Vector3(Mathf.Cos(la)*1.33f,.40f+Noise(l+i*7)*.45f,Mathf.Sin(la)*1.12f);
                    Crown(q,new Vector3(.85f,.58f,.79f),7,4, l%2==0?Leaf:LightLeaf,160+i*37+l*17,.62f);
                }
                LeafClusters(center,size,210+i*83,52);
            }
            Vector3 top=new Vector3(0,7.0f,.2f);
            Crown(top,new Vector3(2.7f,1.65f,2.45f),14,8,LightLeaf,313,.56f);
            LeafClusters(top,new Vector3(2.7f,1.65f,2.45f),811,65);
        }
        private void Palm(bool far,bool fan)
        {
            float h=fan?8.4f:9.5f;
            Vector3 top=new Vector3(.55f,h,.15f);
            Vector3 mid=new Vector3(.06f,h*.48f,-.06f);
            Tube(Vector3.zero,mid,.32f,.25f,far?5:8,Bark);
            Tube(mid,top,.25f,.17f,far?5:8,Bark);
            if(!far)
            {
                for(int i=1;i<=7;i++)
                {
                    float t=i/9f;
                    Vector3 p=t<.48f?Vector3.Lerp(Vector3.zero,mid,t/.48f):Vector3.Lerp(mid,top,(t-.48f)/.52f);
                    float r=Mathf.Lerp(.32f,.17f,t);
                    Tube(p-Vector3.up*.045f,p+Vector3.up*.045f,r*1.04f,r*1.04f,6,Bark);
                }
            }
            int fronds=far?6:13;
            for(int i=0;i<fronds;i++)
            {
                float a=i*Mathf.PI*2/fronds+.13f*Noise(i+15);
                Vector3 dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 side=new Vector3(-dir.z,0,dir.x);
                float len=(fan?2.6f:4.2f)*(.88f+.22f*Noise(100+i));
                Vector3 root=top+Vector3.up*(i%2)*.14f;
                Color color=Shade(i%3==0?LightLeaf:Leaf,.83f+.25f*Noise(15+i),far?.36f:.92f);
                if(fan)
                {
                    Vector3 center=root+dir*len+Vector3.up*.1f;
                    Vector3 stem=Vector3.Lerp(root,center,.57f);
                    int rays=far?4:8;
                    for(int k=0;k<rays;k++)
                    {
                        float wing=(k/(float)(rays-1)-.5f)*2;
                        Vector3 tip=center+side*wing*len*.58f+dir*(1-Mathf.Abs(wing))*.35f;
                        LeafBlade(stem,tip,side,far?.16f:.22f,color);
                    }
                    continue;
                }
                Vector3 FrondPoint(float t)
                {
                    return root+dir*(len*t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*1.18f-1.30f*t*t);
                }
                if(far)
                {
                    Vector3 arch=FrondPoint(.48f),end=FrondPoint(1f);
                    Tri(root,arch+side*.54f,arch-side*.54f,color);
                    Tri(arch+side*.54f,end,arch-side*.54f,color);
                    continue;
                }
                for(int k=0;k<11;k++)
                {
                    float t=(k+1)/12f;
                    Vector3 p=FrondPoint(t);
                    float blade=(.35f+Mathf.Sin(t*Mathf.PI)*.86f);
                    LeafBlade(p,p+side*blade+dir*.38f+Vector3.down*.30f,dir,.13f,color);
                    LeafBlade(p,p-side*blade+dir*.38f+Vector3.down*.30f,dir,.13f,color);
                }
                LeafBlade(FrondPoint(.7f),FrondPoint(1f),side,.12f,color);
            }
        }
        private void Shrub(bool far)
        {
            Crown(new Vector3(0,.65f,0),new Vector3(1.05f,.72f,1.08f),far?5:7,3,DarkLeaf,701,.42f);
            if(!far)
            {
                Vector3 p=new Vector3(.48f,.81f,.18f);
                Crown(p,new Vector3(.76f,.61f,.69f),6,3,Leaf,742,.55f);
                LeafClusters(p,new Vector3(.76f,.61f,.69f),891,10);
            }
        }
        private void Grass()
        {
            for(int i=0;i<7;i++)
            {
                float a=i*2.39996f;
                Vector3 dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 side=Vector3.Cross(Vector3.up,dir);
                Vector3 root=dir*(.05f+Noise(i+21)*.13f);
                float h=.28f+Noise(i+71)*.37f;
                Vector3 mid=root+dir*.08f+Vector3.up*h*.52f;
                Vector3 end=root+dir*.24f+Vector3.up*h;
                Color low=Shade(DarkLeaf,1.05f,0),high=Shade(LightLeaf,1.05f,.78f);
                Tri(root-side*.038f,mid-side*.025f,mid+side*.025f,low);
                Tri(root-side*.038f,mid+side*.025f,root+side*.038f,low);
                Tri(mid-side*.025f,end,mid+side*.025f,high);
                // Make the shared middle vertices use the same wind weight on both segments.
                int k=colors.Count; colors[k-3]=Shade(LightLeaf,.85f,.32f); colors[k-1]=colors[k-3];
                colors[k-8]=colors[k-3]; colors[k-7]=colors[k-3]; colors[k-5]=colors[k-3];
            }
        }
        public static Mesh Create(int type,bool far)
        {
            var b=new FreeKingdomVegetationMeshes();
            if(type==0)b.BroadTree(far);
            else if(type==1)b.Palm(far,false);
            else if(type==2)b.Palm(far,true);
            else if(type==3)b.Shrub(far);
            else b.Grass();
            var mesh=new Mesh {name="CEYLON Tropical Vegetation "+type+(far?" Far":" Near")};
            mesh.SetVertices(b.verts);mesh.SetColors(b.colors);mesh.SetTriangles(b.tris,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            Bounds padded=mesh.bounds;padded.Expand(.7f);mesh.bounds=padded;
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
