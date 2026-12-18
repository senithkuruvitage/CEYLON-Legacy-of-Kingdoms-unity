using System.Collections.Generic;
using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    internal sealed class FreeKingdomConstructionMeshes
    {
        private readonly List<Vector3> v=new List<Vector3>();
        private readonly List<Color> c=new List<Color>();
        private readonly List<int> t=new List<int>();
        private static readonly Color Soil=new Color(.40f,.25f,.13f),Wood=new Color(.29f,.18f,.10f),
            Clay=new Color(.56f,.39f,.23f),Roof=new Color(.52f,.38f,.19f);
        private void Tri(Vector3 a,Vector3 b,Vector3 d,Color color)
        {int i=v.Count;v.Add(a);v.Add(b);v.Add(d);c.Add(color);c.Add(color);c.Add(color);t.Add(i);t.Add(i+1);t.Add(i+2);}
        private void Quad(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Color color)
        {Tri(a,b,d,color);Tri(a,d,e,color);}
        private void Box(Vector3 center,Vector3 size,Color color)
        {
            Vector3 h=size*.5f;
            Vector3 a=center+new Vector3(-h.x,-h.y,-h.z),b=center+new Vector3(h.x,-h.y,-h.z);
            Vector3 d=center+new Vector3(h.x,-h.y,h.z),e=center+new Vector3(-h.x,-h.y,h.z);
            Vector3 f=a+Vector3.up*size.y,g=b+Vector3.up*size.y,k=d+Vector3.up*size.y,l=e+Vector3.up*size.y;
            Quad(a,f,g,b,color);Quad(b,g,k,d,color);Quad(d,k,l,e,color);
            Quad(e,l,f,a,color);Quad(f,l,k,g,color);Quad(e,a,b,d,color);
        }
        private void Hut(float width,float depth,float wall,float peak,Color team,bool barracks)
        {
            Box(new Vector3(0,-.09f,0),new Vector3(width,.32f,depth),Soil);
            Box(new Vector3(0,wall*.5f,depth*.40f),new Vector3(width*.84f,wall,.22f),Clay);
            for(int side=-1;side<=1;side+=2)
            {
                Box(new Vector3(side*width*.42f,wall*.5f,0),new Vector3(.25f,wall,depth*.80f),Clay);
                Box(new Vector3(side*width*.29f,wall*.5f,-depth*.40f),new Vector3(width*.26f,wall,.22f),Clay);
                for(int z=-1;z<=1;z+=2)
                    Box(new Vector3(side*width*.44f,wall*.5f,z*depth*.42f),new Vector3(.20f,wall,.20f),Wood);
                for(int rib=0;rib<5;rib++)
                {
                    float a=rib/5f,b=(rib+1)/5f;
                    float x0=side*width*.5f*a,x1=side*width*.5f*b;
                    float y0=Mathf.Lerp(peak,wall,a),y1=Mathf.Lerp(peak,wall,b);
                    Color rc=Roof*(.86f+.09f*(rib%3));rc.a=1;
                    Quad(new Vector3(x0,y0,-depth*.5f),new Vector3(x1,y1,-depth*.5f),
                        new Vector3(x1,y1,depth*.5f),new Vector3(x0,y0,depth*.5f),rc);
                }
            }
            float doorWidth=width*.32f;
            float doorTop=Mathf.Max(2.04f,wall*.82f);
            if(wall>doorTop)Box(new Vector3(0,(doorTop+wall)*.5f,-depth*.40f),new Vector3(doorWidth,wall-doorTop,.22f),Clay);
            // Interior furniture leaves a clear corridor from the entrance.
            Box(new Vector3(width*.25f,.43f,depth*.25f),new Vector3(width*.27f,.13f,.55f),Wood);
            foreach(int sign in new[]{-1,1})Box(new Vector3(width*.25f+sign*width*.10f,.23f,depth*.25f),new Vector3(.14f,.30f,.45f),Wood);
            Box(new Vector3(-width*.25f,.085f,depth*.17f),new Vector3(width*.21f,.03f,depth*.45f),new Color(.58f,.44f,.25f));
            for(int i=0;i<8;i++)Box(new Vector3(-width*.34f+i*width*.025f,.108f,depth*.17f),new Vector3(.025f,.014f,depth*.43f),Wood*.96f);
            // Raised bamboo ridge and exposed rafters add readable close-up silhouettes.
            Box(new Vector3(0,peak+.015f,0),new Vector3(.18f,.16f,depth*1.03f),Roof*.82f);
            for(int side=-1;side<=1;side+=2)
            {
                Box(new Vector3(side*width*.49f,wall-.07f,0),new Vector3(.13f,.19f,depth),Wood);
                for(int j=-2;j<=2;j++)
                    Box(new Vector3(side*width*.423f,1.15f,j*depth*.15f),new Vector3(.28f,wall*.90f,.11f),Wood);
            }
            for(int z=-1;z<=1;z+=2)
                Tri(new Vector3(-width*.42f,wall,z*depth*.41f),new Vector3(0,peak,z*depth*.41f),
                    new Vector3(width*.42f,wall,z*depth*.41f),Roof);
            Box(new Vector3(0,.045f,-depth*.45f),new Vector3(width*.35f,.09f,.65f),Wood);
            if(barracks)
            {
                Box(new Vector3(width*.29f,wall*.73f,-depth*.42f),new Vector3(width*.16f,.46f,.10f),team);
                for(int i=-1;i<=1;i+=2)Box(new Vector3(i*width*.32f,.45f,-depth*.46f),new Vector3(.75f,.9f,.65f),Wood);
            }
            else for(int i=-1;i<=1;i+=2)
                Box(new Vector3(i*width*.27f,.46f,-depth*.45f),new Vector3(.70f,.84f,.70f),Wood);
        }
        public static Mesh Foundation(Vector2 size,float depth)
        {
            var b=new FreeKingdomConstructionMeshes();
            // Low, irregular earthen apron instead of a single floating plain square.
            int nx=Mathf.CeilToInt(size.x/.85f),nz=Mathf.CeilToInt(size.y/.85f);
            float dx=size.x/nx,dz=size.y/nz;
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)
            {
                float x0=-size.x*.5f+x*dx,z0=-size.y*.5f+z*dz;
                bool edge=x==0||z==0||x==nx-1||z==nz-1;
                float variation=.5f+.5f*Mathf.Sin(x*.79f+z*.43f);
                Color dirt=Color.Lerp(new Color(.38f,.32f,.20f),new Color(.48f,.37f,.24f),variation);
                if(edge)dirt=Color.Lerp(dirt,new Color(.37f,.40f,.20f),.48f);
                b.Quad(new Vector3(x0,0,z0),new Vector3(x0,0,z0+dz),
                    new Vector3(x0+dx,0,z0+dz),new Vector3(x0+dx,0,z0),dirt);
            }
            Color side=new Color(.39f,.30f,.18f);
            float a=size.x*.5f,h=size.y*.5f;
            b.Quad(new Vector3(-a,-depth,-h),new Vector3(-a,0,-h),new Vector3(a,0,-h),new Vector3(a,-depth,-h),side);
            b.Quad(new Vector3(a,-depth,-h),new Vector3(a,0,-h),new Vector3(a,0,h),new Vector3(a,-depth,h),side);
            b.Quad(new Vector3(a,-depth,h),new Vector3(a,0,h),new Vector3(-a,0,h),new Vector3(-a,-depth,h),side);
            b.Quad(new Vector3(-a,-depth,h),new Vector3(-a,0,h),new Vector3(-a,0,-h),new Vector3(-a,-depth,-h),side);
            var mesh=new Mesh{name="Terrain foundation"};
            mesh.SetVertices(b.v);mesh.SetColors(b.c);mesh.SetTriangles(b.t,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(false);return mesh;
        }
        public static Mesh Worksite(Vector2 size)
        {
            var b=new FreeKingdomConstructionMeshes();
            b.Box(new Vector3(0,-.18f,0),new Vector3(size.x,.40f,size.y),Soil);
            for(int x=-1;x<=1;x+=2)
            for(int z=-1;z<=1;z+=2)
            {
                b.Box(new Vector3(x*(size.x*.5f-.15f),.85f,z*(size.y*.5f-.15f)),
                    new Vector3(.15f,1.8f,.15f),Wood);
                b.Box(new Vector3(0,.85f,z*(size.y*.5f-.15f)),new Vector3(size.x,.12f,.12f),Wood);
            }
            for(int x=-1;x<=1;x+=2)
                b.Box(new Vector3(x*(size.x*.5f-.15f),.85f,0),new Vector3(.12f,.12f,size.y),Wood);
            var mesh=new Mesh{name="Timber construction worksite"};
            mesh.SetVertices(b.v);mesh.SetColors(b.c);mesh.SetTriangles(b.t,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(false);return mesh;
        }
        private void Fortification(FreeKingdomBuildingKind kind,Color team,bool open)
        {
            Color stone=new Color(.46f,.43f,.36f);
            if(kind==FreeKingdomBuildingKind.Wall)
            {
                Box(new Vector3(0,.12f,0),new Vector3(6.82f,.4f,1.4f),stone*.86f);
                for(int j=0;j<3;j++)for(int i=0;i<6;i++)
                    Box(new Vector3(-2.5f+i+(i==0?-.205f:i==5 ? .205f : 0),.48f+j*.58f,0),new Vector3(i==0||i==5?1.41f:.96f,.56f,1.12f),stone*(.9f+.06f*((i+j)%3)));
                Box(new Vector3(0,2.02f,0),new Vector3(6.82f,.24f,1.4f),stone);
                for(int i=0;i<5;i++)Box(new Vector3(-2.4f+i*1.2f,2.35f,0),new Vector3(.65f,.5f,1.05f),stone);
            }
            else if(kind==FreeKingdomBuildingKind.Gate)
            {
                foreach(int sign in new[]{-1,1})
                {
                    Box(new Vector3(sign*2.65f,1.35f,0),new Vector3(1.5f,2.7f,2.0f),stone);
                    Box(new Vector3(sign*2.65f,2.85f,0),new Vector3(1.52f,.35f,2.2f),stone);
                    if(open)Box(new Vector3(sign*1.62f,1.18f,sign*.72f),new Vector3(.18f,2.35f,1.65f),Wood);
                }
                if(!open)
                {
                    for(int i=0;i<10;i++)
                        Box(new Vector3(-1.8f+i*.4f,1.18f,0),new Vector3(.38f,2.35f,.24f),Wood*(.85f+.05f*(i%4)));
                    Box(new Vector3(0,.65f,-.17f),new Vector3(3.8f,.18f,.12f),stone);
                    Box(new Vector3(0,1.85f,-.17f),new Vector3(3.8f,.18f,.12f),stone);
                }
                Box(new Vector3(0,2.92f,0),new Vector3(4,.32f,.55f),Wood);
            }
            else
            {
                Box(new Vector3(0,.15f,0),new Vector3(3.6f,.5f,3.6f),stone);
                for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                    Box(new Vector3(x*1.3f,2f,z*1.3f),new Vector3(.28f,4,.28f),Wood);
                Box(new Vector3(0,3.65f,0),new Vector3(3.5f,.3f,3.5f),Wood);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Box(new Vector3(sign*1.6f,4.1f,0),new Vector3(.2f,.7f,3.3f),Wood);
                    Box(new Vector3(0,4.1f,sign*1.6f),new Vector3(3.3f,.7f,.2f),Wood);
                }
                Box(new Vector3(0,4.08f,-1.72f),new Vector3(1.3f,.55f,.13f),team);
                Box(new Vector3(0,5.05f,0),new Vector3(3.5f,.2f,3.5f),Roof);
                for(int i=0;i<5;i++)Box(new Vector3(0,.3f+i*.62f,-1.45f),new Vector3(.8f,.12f,.24f),Wood);
            }
        }
        public static Mesh OpenGate(Color team)
        {
            var b=new FreeKingdomConstructionMeshes();b.Fortification(FreeKingdomBuildingKind.Gate,team,true);
            var mesh=new Mesh{name="Open timber gate"};mesh.SetVertices(b.v);mesh.SetColors(b.c);mesh.SetTriangles(b.t,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(false);return mesh;
        }
        public static Mesh Create(FreeKingdomBuildingKind kind,Color team)
        {
            if(FreeKingdomCultureMeshes.IsCulture(kind))
                return FreeKingdomCultureMeshes.Create(kind);
            if(kind==FreeKingdomBuildingKind.House)return FreeKingdomArchitectureMeshes.House(6.8f,5.6f,2.65f,4.15f,team);
            if(kind==FreeKingdomBuildingKind.Storehouse)return FreeKingdomArchitectureMeshes.House(5.5f,4.5f,2.5f,3.65f,team,true);
            if(kind==FreeKingdomBuildingKind.Barracks)return FreeKingdomArchitectureMeshes.House(8f,6f,2.8f,4.3f,team,true);
            if(kind==FreeKingdomBuildingKind.Watchtower)return FreeKingdomArchitectureMeshes.Watchtower(team);
            if(kind==FreeKingdomBuildingKind.Farm)return FreeKingdomArchitectureMeshes.Farm();
            var b=new FreeKingdomConstructionMeshes();
            if((int)kind>=(int)FreeKingdomBuildingKind.Wall)b.Fortification(kind,team,false);
            else if(kind==FreeKingdomBuildingKind.Farm)
            {
                // Paddy is a recessed, low earthen field; not a raised planter box.
                b.Box(new Vector3(0,-.035f,0),new Vector3(5.9f,.08f,5.9f),new Color(.40f,.32f,.18f));
                for(int side=-1;side<=1;side+=2)
                {
                    b.Box(new Vector3(side*2.86f,.045f,0),new Vector3(.18f,.11f,5.85f),new Color(.39f,.38f,.20f));
                    b.Box(new Vector3(0,.045f,side*2.86f),new Vector3(5.85f,.11f,.18f),new Color(.39f,.38f,.20f));
                }
                for(int i=0;i<6;i++)
                    b.Box(new Vector3(-2.4f+i*.95f,.016f,0),new Vector3(.65f,.035f,5.4f),new Color(.49f,.37f,.22f));
            }
            else if(kind==FreeKingdomBuildingKind.House){b.Hut(6.8f,5.6f,2.55f,4.1f,team,false);b.Box(new Vector3(-2f,1.7f,-2.3f),new Vector3(.70f,.80f,.16f),team);}
            else if(kind==FreeKingdomBuildingKind.Storehouse)b.Hut(5.5f,4.5f,2.4f,3.5f,team,false);
            else b.Hut(8f,6f,2.8f,4.2f,team,true);
            var mesh=new Mesh{name="CEYLON "+kind};
            mesh.SetVertices(b.v);mesh.SetColors(b.c);mesh.SetTriangles(b.t,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(false);return mesh;
        }
    }
}
