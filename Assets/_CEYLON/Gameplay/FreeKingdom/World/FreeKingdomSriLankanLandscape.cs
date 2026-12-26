using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Authored compressed Sri Lankan biomes, not a survey or a copy of the DEM.
    // Terrain, water geometry and water queries all use the same coordinates.
    [DisallowMultipleComponent]
    internal sealed class FreeKingdomSriLankanLandscape : MonoBehaviour
    {
        private readonly List<Mesh> meshes=new List<Mesh>();
        private readonly List<Material> materials=new List<Material>();
        internal const float Range=480f;
        private const float FallsZ=285f;
        private static readonly Vector2 Pond=new Vector2(-244,-155),Tank=new Vector2(-355,120);
        private static readonly Vector2 Cave=new Vector2(-248,190), WetCave=new Vector2(-325,-25);
        private float size,seed;
        private Terrain terrain;
        internal void Configure(float worldSize,float terrainSeed){size=worldSize;seed=terrainSeed;}
        private static float Smooth(float t)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
        private static float Ellipse(float x,float z,Vector2 center,float rx,float rz)
            =>Mathf.Sqrt(Mathf.Pow((x-center.x)/rx,2)+Mathf.Pow((z-center.y)/rz,2));
        internal float RiverX(float z)=>290f+35f*Mathf.Sin(z*.011f)+19f*Mathf.Sin(z*.0047f+.4f);
        internal float RiverWidth(float z)=>17f+3f*Mathf.Sin(z*.017f)+11f*Mathf.Exp(-Mathf.Pow((z-(FallsZ-29))/25f,2));
        internal float RiverLevel(float z)=>15f+Mathf.Clamp(z*.007f,-7,18)+35f*Smooth((z-FallsZ+12f)/24f);
        private float StreamEnd=>RiverX(425f);
        private float StreamZ(float x)=>425f+14f*Mathf.Sin((StreamEnd-x)*.016f);
        private float StreamLevel(float x)=>RiverLevel(425f)+Mathf.Max(0,StreamEnd-x)*.017f;
        private float StreamWidth(float x)=>10f+Mathf.Sin(x*.027f);
        private bool InStream(Vector3 p)=>p.x>=-145f&&p.x<=StreamEnd&&Mathf.Abs(p.z-StreamZ(p.x))<=StreamWidth(p.x);
        internal bool TryWaterSurface(Vector3 p,out float level,out Vector3 current)
        {
            current=Vector3.zero;level=0;
            if(Ellipse(p.x,p.z,WetCave,9,19)<=1f){level=23.5f;return true;}
            if(Mathf.Abs(p.x-RiverX(p.z))<=RiverWidth(p.z))
            {
                level=RiverLevel(p.z);
                float dx=(RiverX(p.z-1)-RiverX(p.z+1))*.5f;
                float gradient=(RiverLevel(p.z+1)-RiverLevel(p.z-1))*.5f;
                current=new Vector3(dx,0,-1).normalized*Mathf.Lerp(.8f,2.65f,Mathf.Clamp01(gradient));
                return true;
            }
            if(InStream(p))
            {
                level=StreamLevel(p.x);
                current=new Vector3(1,0,(StreamZ(p.x+1)-StreamZ(p.x-1))*.5f).normalized*.48f;
                return true;
            }
            if(Ellipse(p.x,p.z,Pond,32,24)<=1f){level=19;return true;}
            if(Ellipse(p.x,p.z,Tank,49,35)<=1f){level=23;return true;}
            return false;
        }
        internal Vector3 NearestWater(Vector3 p)
        {
            Vector3 river=new Vector3(RiverX(p.z),RiverLevel(p.z),p.z);
            float x=Mathf.Clamp(p.x,-145f,StreamEnd);
            Vector3 stream=new Vector3(x,StreamLevel(x),StreamZ(x));
            Vector3 pond=new Vector3(Pond.x,19,Pond.y),tank=new Vector3(Tank.x,23,Tank.y);
            Vector3 best=river;
            foreach(var q in new[]{stream,pond,tank})
                if((new Vector2(q.x-p.x,q.z-p.z)).sqrMagnitude<(new Vector2(best.x-p.x,best.z-p.z)).sqrMagnitude)best=q;
            return best;
        }
        private float Ridge(float x,float z,float cx,float cz,float rx,float rz,float h,float angle)
        {
            float a=angle*Mathf.Deg2Rad,c=Mathf.Cos(a),s=Mathf.Sin(a),dx=x-cx,dz=z-cz;
            float r=Mathf.Sqrt(Mathf.Pow((dx*c+dz*s)/rx,2)+Mathf.Pow((-dx*s+dz*c)/rz,2));
            float crest=Mathf.Pow(Mathf.Clamp01(1-r),1.28f);
            float ridges=.76f+.24f*Mathf.PerlinNoise(x*.017f+seed,z*.017f+seed+11);
            return h*crest*ridges;
        }
        private float Basin(float h,float x,float z,Vector2 center,float rx,float rz,float level)
        {
            float r=Ellipse(x,z,center,rx,rz);
            float bed=level-3.1f+Smooth(r)*2.98f;
            return Mathf.Lerp(bed,h,Smooth((r-1.08f)/.50f));
        }
        internal float Height(float x,float z)
        {
            float radial=Mathf.Sqrt(x*x+z*z);
            float broad=Mathf.PerlinNoise(x*.0038f+seed,z*.0038f+seed);
            float detail=Mathf.PerlinNoise(x*.019f+seed+14,z*.019f+seed+37);
            float micro=Mathf.PerlinNoise(x*.045f+seed+103,z*.045f+seed+57);
            float h=20f+(broad-.5f)*21f+(detail-.5f)*5f+(micro-.5f)*2.2f;
            // Central highland massifs, buttresses and separate lower rock outcrops.
            h+=Ridge(x,z,-525,575,440,560,310,-28);
            h+=Ridge(x,z,-680,250,340,410,155,22);
            h+=Ridge(x,z,590,730,490,570,350,25);
            h+=Ridge(x,z,790,270,350,460,130,-12);
            h+=Ridge(x,z,-610,-580,390,460,235,38);
            h+=Ridge(x,z,600,-640,420,350,172,-23);
            // An isolated dry-zone granite escarpment with a broad crown and steep faces.
            float scarp=Ellipse(x,z,new Vector2(-438,-365),76,108);
            h+=66f*(1-Smooth((scarp-.73f)/.27f));
            // Secondary foothills outside the starter valley; waterways are carved below.
            h+=Ridge(x,z,-340,670,160,240,52,18);
            h+=Ridge(x,z,510,-330,150,210,38,-35);
            h+=Ridge(x,z,-760,-170,180,250,64,12);
            // Additional scenery beyond the compact gameplay valley on Medium / Large.
            float distant=Smooth((radial-780f)/450f);
            h+=distant*Mathf.Pow(Mathf.PerlinNoise(x*.0016f+seed+71,z*.0016f+seed+9),3)*265f;
            h+=34f*Smooth((z-FallsZ)/180f)*Mathf.Exp(-Mathf.Pow((x-RiverX(z))/180f,2));
            // The village and all starter construction radii retain broad, gently graded land.
            float field=20f+(broad-.5f)*1.3f+(detail-.5f)*.38f;
            h=Mathf.Lerp(field,h,Smooth((radial-180f)/100f));
            float riverDistance=Mathf.Abs(x-RiverX(z)),width=RiverWidth(z),level=RiverLevel(z);
            float depth=4.7f+3f*Mathf.Exp(-Mathf.Pow((z-FallsZ)/18f,2));
            float bed=level-depth+Mathf.Pow(Mathf.Clamp01(riverDistance/width),2)*(depth-.25f);
            float apron=level+Mathf.Lerp(-.25f,5f,Smooth((riverDistance-width)/(width*.72f)));
            float channel=Mathf.Lerp(bed,apron,Smooth((riverDistance-width)/6f));
            h=Mathf.Lerp(channel,h,Smooth((riverDistance-width-6f)/48f));
            // Shallow, tapered tributary connected to the upstream river.
            if(x>=-163&&x<=StreamEnd)
            {
                float sw=StreamWidth(x),d=Mathf.Abs(z-StreamZ(x)),sl=StreamLevel(x);
                float taper=Smooth((x+163)/18f);
                float sb=sl-3.3f+3.1f*Mathf.Pow(Mathf.Clamp01(d/sw),2);
                float bank=sl-.2f+5f*Smooth((d-sw)/12f);
                float sc=Mathf.Lerp(sb,bank,Smooth((d-sw)/6f));
                float influence=(1-Smooth((d-sw-5f)/35f))*taper;
                float streamHeight=Mathf.Lerp(h,sc,influence);
                h=Mathf.Lerp(streamHeight,Mathf.Min(h,streamHeight),1-Smooth((riverDistance-width)/30f));
            }
            h=Basin(h,x,z,Pond,32,24,19);
            h=Basin(h,x,z,Tank,49,35,23);
            // Level approach beneath the separate open-ended rock shelter mesh.
            float cave=Ellipse(x,z,Cave,38,66);
            h=Mathf.Lerp(23f,h,Smooth((cave-1.0f)/.35f));
            float wet=Ellipse(x,z,WetCave,32,53);
            h=Mathf.Lerp(25f,h,Smooth((wet-1f)/.35f));
            h=Basin(h,x,z,WetCave,9,19,23.5f);
            return Mathf.Clamp(h,1,Range-5);
        }
        internal bool IsWater(Vector3 p)
        {
            return TryWaterSurface(p,out _,out _);
        }
        internal bool CaveReserve(Vector3 p)=>(Mathf.Abs(p.x-Cave.x)<38f&&Mathf.Abs(p.z-Cave.y)<66f)||(Mathf.Abs(p.x-WetCave.x)<32f&&Mathf.Abs(p.z-WetCave.y)<53f);
        internal byte LandCover(float x,float z)
        {
            if(IsWater(new Vector3(x,0,z)))return 80;
            float r=Mathf.Sqrt(x*x+z*z);
            if(r<180||CaveReserve(new Vector3(x,0,z)))return 30;
            float climate=Mathf.PerlinNoise(x*.0038f+seed+9,z*.0038f+seed+22);
            if(z>130&&climate>.29f)return 10; // wet-side forest
            if(z< -170&&climate>.56f)return 10;
            return climate>.46f?(byte)20:(byte)30;
        }
        internal Vector3 Landmark(int index,out string label)
        {
            switch(index%7)
            {
                case 0:label="River valley";return new Vector3(RiverX(30),0,30);
                case 1:label="Highland waterfall";return new Vector3(RiverX(FallsZ),0,FallsZ);
                case 2:label="Forest pond";return new Vector3(Pond.x,0,Pond.y);
                case 3:label="Water reservoir";return new Vector3(Tank.x,0,Tank.y);
                case 4:label="Granite cave";return new Vector3(Cave.x,0,Cave.y);
                case 5:label="Central highlands";return new Vector3(590,0,730);
                default:label="Granite escarpment";return new Vector3(-438,0,-365);
            }
        }
        internal float[,] Heights(int resolution)
        {
            var result=new float[resolution,resolution];
            for(int z=0;z<resolution;z++)
            for(int x=0;x<resolution;x++)
                result[z,x]=Height((x/(float)(resolution-1)-.5f)*size,(z/(float)(resolution-1)-.5f)*size)/Range;
            return result;
        }
        internal void Build(Terrain ground)
        {
            terrain=ground;
            var shader=Resources.Load<Shader>("FreeKingdom/Water/LandscapeFlow");
            if(shader==null||!shader.isSupported)shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null){Debug.LogWarning("[CEYLON] Landscape water material missing.");return;}
            var water=new Material(shader){name="CEYLON river and cascade"};
            if(water.HasProperty("_BaseColor"))water.SetColor("_BaseColor",new Color(.13f,.40f,.36f));
            materials.Add(water);
            River(water);
            Stream(water);
            Pool(Pond,32,24,19,water,"Forest pond");
            Pool(Tank,49,35,23,water,"Ancient reservoir");
            MakeCave(Cave,55f,30f,46f,"Highland granite cavern");
            MakeCave(WetCave,42f,25f,34f,"Flooded mountain cavern");
            Pool(WetCave,9,19,23.5f,water,"Underground lake");
            Debug.Log("[CEYLON] Sri Lankan Landscape: river, cascade, pond, reservoir, highlands, cliffs, grasslands and open rock shelter.");
        }
        private void Add(string name,List<Vector3> v,List<int> t,List<Vector2> uv,Material mat,bool collision=false)
        {
            var mesh=new Mesh{name=name};if(v.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();meshes.Add(mesh);
            var obj=new GameObject(name);obj.transform.SetParent(transform,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
            r.shadowCastingMode=collision?ShadowCastingMode.On:ShadowCastingMode.Off;
            r.receiveShadows=collision;
            if(collision)obj.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        private void River(Material water)
        {
            var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
            int n=Mathf.CeilToInt(size/3f);const int cross=8;
            for(int i=0;i<=n;i++)
            {
                float z=-size*.5f+size*i/n,x=RiverX(z),y=RiverLevel(z),w=RiverWidth(z);
                for(int j=0;j<=cross;j++)
                {
                    float u=j/(float)cross;
                    v.Add(new Vector3(x+Mathf.Lerp(-w,w,u),y,z));
                    uv.Add(new Vector2(u,z*.045f));
                    if(i==0||j==0)continue;
                    int a=i*(cross+1)+j,b=a-cross-1;
                    t.AddRange(new[]{b-1,a-1,a,b-1,a,b});
                }
            }
            Add("Meandering river and 35m waterfall",v,t,uv,water);
        }
        private void Stream(Material water)
        {
            var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
            int n=Mathf.CeilToInt((StreamEnd+145f)/2.5f);
            for(int i=0;i<=n;i++)
            {
                float x=Mathf.Lerp(-145f,StreamEnd,i/(float)n),z=StreamZ(x),w=StreamWidth(x),y=StreamLevel(x)+.018f;
                v.Add(new Vector3(x,y,z-w));v.Add(new Vector3(x,y,z+w));
                uv.Add(new Vector2(0,x*.045f));uv.Add(new Vector2(1,x*.045f));
                if(i>0){int a=2*i;t.AddRange(new[]{a-2,a-1,a+1,a-2,a+1,a});}
            }
            Add("Highland tributary",v,t,uv,water);
        }
        private void Pool(Vector2 c,float rx,float rz,float level,Material water,string name)
        {
            var v=new List<Vector3>{new Vector3(c.x,level,c.y)};
            var t=new List<int>();var uv=new List<Vector2>{new Vector2(.5f,0)};
            const int n=96;
            for(int i=0;i<=n;i++)
            {
                float a=i*Mathf.PI*2/n;
                v.Add(new Vector3(c.x+Mathf.Cos(a)*rx,level,c.y+Mathf.Sin(a)*rz));
                uv.Add(new Vector2(0,0));
                if(i>0)t.AddRange(new[]{0,i+1,i});
            }
            Add(name,v,t,uv,water);
        }
        private void MakeCave(Vector2 center,float halfLength,float width,float peak,string name)
        {
            // Real convex/concave shell, no solid collider across the entrance.
            // Design the shelter as a naturally weathered overhang with both ends open.
            Shader shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null)return;
            var mat=new Material(shader){name="Weathered granite cave"};
            mat.SetColor("_BaseColor",new Color(.72f,.68f,.60f));
            var rock=Resources.Load<Texture2D>("FreeKingdom/Visuals/GroundRock");
            if(rock!=null)mat.SetTexture("_BaseMap",rock);
            var normal=Resources.Load<Texture2D>("FreeKingdom/Visuals/GroundRockNormal");
            if(normal!=null){mat.SetTexture("_BumpMap",normal);mat.EnableKeyword("_NORMALMAP");}
            mat.SetFloat("_Smoothness",.09f);materials.Add(mat);
            var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
            const int rings=48,segments=40;
            float y=(center==WetCave?25f:23f)+terrain.transform.position.y-1.2f;
            for(int skin=0;skin<2;skin++)
            for(int j=0;j<=rings;j++)
            for(int i=0;i<=segments;i++)
            {
                float q=j/(float)rings,a=i*Mathf.PI/segments,z=center.y+Mathf.Lerp(-halfLength,halfLength,q);
                float irregular=1.3f*Mathf.Sin(a*7+q*11)+.65f*Mathf.Cos(q*19-a*4);
                float chamber=Mathf.Pow(Mathf.Sin(q*Mathf.PI),2);
                float innerX=6f+chamber*10f+irregular*.45f,innerY=7f+chamber*12f+irregular*.5f;
                float rx=skin==0?innerX:width*(.58f+.42f*chamber)+irregular;
                float ry=skin==0?innerY:peak*(.35f+.65f*chamber)+irregular;
                float bend=3f*Mathf.Sin(q*Mathf.PI*2);
                v.Add(new Vector3(center.x+bend+Mathf.Cos(a)*rx,y+Mathf.Sin(a)*ry,z));
                uv.Add(new Vector2(a*rx*.35f,q*halfLength*.7f));
            }
            int layer=(rings+1)*(segments+1);
            for(int skin=0;skin<2;skin++)
            for(int j=0;j<rings;j++)
            for(int i=0;i<segments;i++)
            {
                int a=skin*layer+j*(segments+1)+i,b=a+segments+1;
                if(skin==0)t.AddRange(new[]{a,b+1,a+1,a,b,b+1});
                else t.AddRange(new[]{a,a+1,b+1,a,b+1,b});
            }
            // Close the thickness at both open mouths, not the central passage.
            for(int j=0;j<=rings;j+=rings)
            for(int i=0;i<segments;i++)
            {
                int a=j*(segments+1)+i,b=a+layer;
                if(j==0)t.AddRange(new[]{a,a+1,b,a+1,b+1,b});
                else t.AddRange(new[]{a,b,a+1,a+1,b,b+1});
            }
            // Bottom strips embed slightly in ground.
            for(int j=0;j<rings;j++)
            foreach(int i in new[]{0,segments})
            {
                int a=j*(segments+1)+i,b=a+segments+1,c=a+layer,d=b+layer;
                t.AddRange(new[]{a,c,b,b,c,d});
            }
            Add(name,v,t,uv,mat,true);
        }
        private void OnDestroy()
        {
            foreach(var m in meshes)if(m!=null)Destroy(m);
            foreach(var m in materials)if(m!=null)Destroy(m);
        }
    }
}
