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
        private static readonly Color Bark=new Color(.37f,.28f,.19f);
        private static readonly Color Leaf=new Color(.25f,.43f,.16f);
        private static readonly Color LightLeaf=new Color(.37f,.52f,.21f);
        private static readonly Color DarkLeaf=new Color(.16f,.32f,.13f);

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
            for(int i=0;i<7;i++)
            {
                float a=i*Mathf.PI*2/7+.13f;
                Vector3 dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Tube(dir*.17f+Vector3.up*.34f,dir*(.88f+.3f*Noise(i+92))+Vector3.up*.025f,.22f,.04f,5,Bark);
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
                Crown(center,size*.82f,10,6,i%2==0?DarkLeaf:Leaf,70+i*99,.52f);
                for(int l=0;l<7;l++)
                {
                    float la=l*2.39996f+i;
                    Vector3 q=center+new Vector3(Mathf.Cos(la)*1.33f,.40f+Noise(l+i*7)*.45f,Mathf.Sin(la)*1.12f);
                    Crown(q,new Vector3(.91f,.61f,.83f),8,5, l%2==0?Leaf:LightLeaf,160+i*37+l*17,.62f);
                }
                LeafClusters(center,size,210+i*83,75);
            }
            Vector3 top=new Vector3(0,7.0f,.2f);
            Crown(top,new Vector3(2.25f,1.43f,2.0f),12,7,Leaf,313,.56f);
            for(int l=0;l<7;l++)
            {
                float a=l*2.39996f;
                Vector3 q=top+new Vector3(Mathf.Cos(a)*1.63f,.5f+Noise(l+231)*.55f,Mathf.Sin(a)*1.41f);
                Crown(q,new Vector3(.96f,.72f,.94f),8,5,l%2==0?LightLeaf:Leaf,l*19+313,.65f);
            }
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
        private void GradientTri(Vector3 a,Vector3 b,Vector3 c,Color ca,Color cb,Color cc)
        {
            int i=verts.Count;verts.Add(a);verts.Add(b);verts.Add(c);
            colors.Add(ca);colors.Add(cb);colors.Add(cc);tris.Add(i);tris.Add(i+1);tris.Add(i+2);
        }
        private void Blade(Vector3 root,Vector3 direction,float height,float width,float lean,Color tint)
        {
            Vector3 side=Vector3.Cross(Vector3.up,direction);
            Vector3 p=root;float previous=width;
            Color bottom=Shade(tint,.68f,0);
            for(int k=1;k<=4;k++)
            {
                float t=k/4f;
                Vector3 q=root+direction*(lean*t*t)+Vector3.up*(height*(t-.15f*t*t*t));
                float current=width*Mathf.Pow(1-t,.72f);
                Color top=Shade(tint,.82f+.28f*t,t*.95f);
                GradientTri(p-side*previous,q-side*current,q+side*current,bottom,top,top);
                if(current>.0001f)GradientTri(p-side*previous,q+side*current,p+side*previous,bottom,top,bottom);
                p=q;previous=current;bottom=top;
            }
        }
        private void Grass()
        {
            for(int i=0;i<13;i++)
            {
                float a=i*2.39996f;
                Vector3 direction=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 root=direction*(.035f+Noise(i+21)*.21f);
                float h=.25f+Noise(i+71)*.48f;
                Color color=i%4==0?new Color(.47f,.48f,.23f):i%3==0?LightLeaf:Leaf;
                Blade(root,direction,h,.023f+Noise(i+71)*.021f,.18f+Noise(i+11)*.25f,color);
            }
        }
        private void Fern()
        {
            for(int i=0;i<7;i++)
            {
                float angle=i*2.39996f;
                Vector3 dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle)),side=Vector3.Cross(Vector3.up,dir);
                float len=.6f+.39f*Noise(i+340);
                Vector3 Frond(float t)=>dir*len*t+Vector3.up*(.16f*t+.65f*Mathf.Sin(t*2.35f));
                for(int k=1;k<=8;k++)
                {
                    float t=k/9f;Vector3 p=Frond(t),next=Frond((k+1)/9f);
                    float width=.20f*Mathf.Sin(t*Mathf.PI)+.028f;
                    Color color=Shade(i%2==0?Leaf:LightLeaf,.8f+.18f*t,t*.9f);
                    GradientTri(p-side*.012f,next,next+side*.012f,color,color,color);
                    for(int sign=-1;sign<=1;sign+=2)
                        LeafBlade(p,p+side*(sign*width)+dir*.10f+Vector3.up*.035f,dir,.035f*(1-t)+.012f,color);
                }
            }
        }
        private void Rock()
        {
            Color granite=new Color(.43f,.42f,.36f);
            Crown(new Vector3(0,.16f,0),new Vector3(.53f,.31f,.43f),10,5,granite,940,0);
            Crown(new Vector3(.43f,.04f,.18f),new Vector3(.26f,.18f,.27f),8,4,granite*.93f,955,0);
            Crown(new Vector3(-.41f,.03f,-.14f),new Vector3(.19f,.14f,.21f),7,4,granite*1.11f,972,0);
        }
        private void Reed()
        {
            for(int i=0;i<11;i++)
            {
                float a=i*2.39996f;
                Vector3 dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 root=dir*(.08f+.23f*Noise(i+120));
                float height=.65f+.65f*Noise(i+130);
                Blade(root,dir,height,.035f,.22f, i%3==0?new Color(.44f,.47f,.18f):Leaf);
                if(i%3==0)
                {
                    Vector3 top=root+dir*.09f+Vector3.up*height*.94f;
                    Tube(root,top,.013f,.008f,4,DarkLeaf);
                    Crown(top+Vector3.up*.04f,new Vector3(.045f,.12f,.045f),5,3,new Color(.57f,.45f,.25f),101+i,.9f);
                }
            }
        }
        // The original mesh builder intentionally uses split vertices for material tints.
        // Share normals across matching positions without welding those color/weight streams.
        private static void SmoothSharedNormals(Mesh mesh)
        {
            var points=mesh.vertices;var normals=mesh.normals;
            var sums=new Dictionary<Vector3Int,Vector3>();
            var keys=new Vector3Int[points.Length];
            for(int i=0;i<points.Length;i++)
            {
                Vector3 p=points[i];
                keys[i]=new Vector3Int(Mathf.RoundToInt(p.x*10000),Mathf.RoundToInt(p.y*10000),Mathf.RoundToInt(p.z*10000));
                sums.TryGetValue(keys[i],out Vector3 sum);
                sums[keys[i]]=sum+normals[i];
            }
            for(int i=0;i<normals.Length;i++)
                if(sums[keys[i]].sqrMagnitude>.0001f)normals[i]=sums[keys[i]].normalized;
            mesh.normals=normals;
        }
        public static Mesh Create(int type,bool far)
        {
            var b=new FreeKingdomVegetationMeshes();
            if(type==0)b.BroadTree(far);
            else if(type==1)b.Palm(far,false);
            else if(type==2)b.Palm(far,true);
            else if(type==3)b.Shrub(far);
            else if(type==4)b.Grass();
            else if(type==5)b.Fern();
            else if(type==6)b.Rock();
            else b.Reed();
            var mesh=new Mesh {name="CEYLON Tropical Vegetation "+type+(far?" Far":" Near")};
            mesh.SetVertices(b.verts);mesh.SetColors(b.colors);mesh.SetTriangles(b.tris,0);
            mesh.RecalculateNormals();
            if(type!=6)SmoothSharedNormals(mesh);
            mesh.RecalculateBounds();
            Bounds padded=mesh.bounds;padded.Expand(.7f);mesh.bounds=padded;
            // The harvesting system clips nearby broadleaf trees at runtime. Retain their CPU mesh.
            mesh.UploadMeshData(type!=0||far);
            return mesh;
        }
    }
}
