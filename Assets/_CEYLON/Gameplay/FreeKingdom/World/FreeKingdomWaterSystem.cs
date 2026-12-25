using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Geographic permanent-water mask, with estimated surfaces rather than bathymetry.
    [DisallowMultipleComponent]
    public sealed class FreeKingdomWaterSystem : MonoBehaviour
    {
        [Serializable] private sealed class MaskMetadata
        {
            public int version,resolution,cellSizeMeters,waterCells;
            public float sizeMeters;
            public string civilization,spawnId,mapSize,rowOrder,columnOrder,waterEncoding;
        }

        private static readonly string[] Names={"small","medium","large"};
        private Terrain terrain;
        private FreeKingdomSriLankanLandscape landscape;
        private byte[] mask;
        private int[] regionLabels;
        private float[] regionLevels;
        private int resolution;
        private float cellSize;
        private Mesh mesh;
        private Material material;
        private Texture2D shorelineData;
        public int WaterCells { get; private set; }
        public int WaterBodies { get; private set; }

        public void Initialize(Terrain worldTerrain,FreeKingdomSetup setup)
        {
            terrain=worldTerrain;
            string prefix="FreeKingdom/Geography/sri_lanka/"+Names[setup.mapSize];
            var metaAsset=Resources.Load<TextAsset>(prefix+"_landcover_meta");
            var rawAsset=Resources.Load<TextAsset>(prefix+"_water");
            if(metaAsset==null || rawAsset==null)
                throw new InvalidOperationException("Missing geographic water mask. Run generate_gameplay_landcover.py.");
            try
            {
                var m=JsonUtility.FromJson<MaskMetadata>(metaAsset.text);
                if(m==null||m.version!=1||m.civilization!=setup.civilization||
                   m.spawnId!=setup.spawnId||m.mapSize!=Names[setup.mapSize]||
                   m.resolution!=m.sizeMeters/10||m.resolution<200||m.resolution>800||
                   m.cellSizeMeters!=10||Mathf.Abs(m.sizeMeters-terrain.terrainData.size.x)>.01f||
                   m.rowOrder!="south-to-north"||m.columnOrder!="west-to-east"||
                   m.waterEncoding!="uint8-0-land-1-water")
                    throw new InvalidOperationException("Water metadata does not match terrain.");
                resolution=m.resolution;
                cellSize=m.cellSizeMeters;
                mask=rawAsset.bytes;
                if(mask.Length!=resolution*resolution)throw new InvalidOperationException("Invalid water mask length.");
                foreach(byte cell in mask)
                {
                    if(cell>1)throw new InvalidOperationException("Invalid water mask value.");
                    WaterCells+=cell;
                }
                if(WaterCells!=m.waterCells)throw new InvalidOperationException("Water mask count differs from metadata.");
            }
            finally
            {
                Resources.UnloadAsset(metaAsset);
                Resources.UnloadAsset(rawAsset);
            }
            if(WaterCells==0)
            {
                Debug.Log("[CEYLON] No mapped permanent water in this geographic patch.");
                return;
            }
            BuildSurfaces();
        }

        internal void InitializeLandscape(Terrain ground,FreeKingdomSriLankanLandscape authored)
        {
            terrain=ground;landscape=authored;
            // Count approximate 10m cells for legacy fishing and water status consumers.
            // All gameplay queries use the analytic shore, not the approximate count.
            float size=ground.terrainData.size.x;Vector3 origin=ground.transform.position;
            for(float z=5;z<size;z+=10)
            for(float x=5;x<size;x+=10)
                if(authored.IsWater(origin+new Vector3(x,0,z)))WaterCells++;
            WaterBodies=3; // tributary connects to the main river
        }

        private float GroundHeight(int index)
        {
            float u=((index%resolution)+.5f)/resolution;
            float v=((index/resolution)+.5f)/resolution;
            return terrain.terrainData.GetInterpolatedHeight(u,v);
        }

        private void BuildSurfaces()
        {
            // Four-connected regions; one reusable queue and one labels array.
            int n=resolution;
            int[] labels=new int[mask.Length];
            int[] queue=new int[WaterCells];
            var levels=new List<float>{0f};
            var samples=new List<float>(256);
            for(int index=0;index<mask.Length;index++)
            {
                if(mask[index]==0||labels[index]!=0)continue;
                int id=levels.Count,head=0,tail=0;
                labels[index]=id;queue[tail++]=index;
                while(head<tail)
                {
                    int cell=queue[head++],x=cell%n,z=cell/n;
                    if(x>0)Visit(cell-1,id,labels,queue,ref tail);
                    if(x<n-1)Visit(cell+1,id,labels,queue,ref tail);
                    if(z>0)Visit(cell-n,id,labels,queue,ref tail);
                    if(z<n-1)Visit(cell+n,id,labels,queue,ref tail);
                }
                samples.Clear();
                int stride=Mathf.Max(1,Mathf.CeilToInt(tail/256f));
                for(int i=0;i<tail;i+=stride)samples.Add(GroundHeight(queue[i]));
                samples.Sort();
                // Estimated plane; high land may naturally occlude parts of the mask.
                float level=samples[Mathf.FloorToInt((samples.Count-1)*.68f)]+.20f;
                levels.Add(level);
            }
            WaterBodies=levels.Count-1;
            regionLabels=labels;regionLevels=levels.ToArray();
            var vertices=new List<Vector3>();
            var triangles=new List<int>();
            // Compact contiguous horizontal runs instead of a GameObject per cell.
            for(int z=0;z<n;z++)
            {
                int x=0;
                while(x<n)
                {
                    int id=labels[z*n+x];
                    if(id==0){x++;continue;}
                    int first=x++;
                    while(x<n&&labels[z*n+x]==id)x++;
                    float y=levels[id];
                    int i=vertices.Count;
                    vertices.Add(new Vector3(first*cellSize,y,z*cellSize));
                    vertices.Add(new Vector3(first*cellSize,y,(z+1)*cellSize));
                    vertices.Add(new Vector3(x*cellSize,y,(z+1)*cellSize));
                    vertices.Add(new Vector3(x*cellSize,y,z*cellSize));
                    triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
                    triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
                }
            }
            mesh=new Mesh { name="Geographic Water Surface" };
            if(vertices.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            Shader shader=Resources.Load<Shader>("FreeKingdom/Water/GeographicWaterShoreline");
            if(shader==null||!shader.isSupported)
            {
                shader=Shader.Find("Universal Render Pipeline/Unlit");
                if(shader==null)throw new InvalidOperationException("Water shader unavailable.");
                Debug.LogWarning("[CEYLON] Animated water shader unavailable; using static fallback.");
            }
            material=new Material(shader){name="Geographic Water Material"};
            if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",new Color(.105f,.32f,.32f,1));
            if(material.HasProperty("_ShoreData"))
            {
                shorelineData=FreeKingdomShoreData.Create(mask,resolution);
                Vector3 origin=terrain.transform.position;
                material.SetTexture("_ShoreData",shorelineData);
                material.SetVector("_WaterMap",new Vector4(origin.x,origin.z,
                    1f/terrain.terrainData.size.x,cellSize));
            }
            var surface=new GameObject("Geographic Water Surfaces");
            surface.transform.SetParent(transform,false);
            surface.transform.position=terrain.transform.position;
            surface.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=surface.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            Debug.Log($"[CEYLON] Geographic water ready: {WaterCells} cells, {WaterBodies} connected areas, {triangles.Count/3} triangles.");
        }

        private void Visit(int index,int id,int[] labels,int[] queue,ref int tail)
        {
            if(mask[index]==0||labels[index]!=0)return;
            labels[index]=id;
            queue[tail++]=index;
        }

        public bool IsWaterAt(Vector3 worldPosition)
        {
            if(landscape!=null)
            {
                Vector3 p=worldPosition-terrain.transform.position;
                float size=terrain.terrainData.size.x;
                return p.x>=0&&p.z>=0&&p.x<size&&p.z<size&&landscape.IsWater(worldPosition);
            }
            if(terrain==null||mask==null)return false;
            Vector3 local=worldPosition-terrain.transform.position;
            int x=Mathf.FloorToInt(local.x/cellSize),z=Mathf.FloorToInt(local.z/cellSize);
            if(x<0||z<0||x>=resolution||z>=resolution)return false;
            return mask[z*resolution+x]==1;
        }

        // Surface level and terrain bed are the same inputs used for visual water.
        // Geographic mode uses estimated planes, not surveyed bathymetry.
        internal bool TrySample(Vector3 p,out float surface,out float depth,out Vector3 current)
        {
            surface=depth=0;current=Vector3.zero;
            if(!IsWaterAt(p))return false;
            if(landscape!=null)
            {
                if(!landscape.TryWaterSurface(p,out surface,out current))return false;
            }
            else
            {
                if(regionLabels==null||regionLevels==null)return false;
                Vector3 local=p-terrain.transform.position;
                int x=Mathf.Clamp(Mathf.FloorToInt(local.x/cellSize),0,resolution-1);
                int z=Mathf.Clamp(Mathf.FloorToInt(local.z/cellSize),0,resolution-1);
                int id=regionLabels[z*resolution+x];if(id<=0)return false;
                surface=regionLevels[id]+terrain.transform.position.y;
            }
            depth=surface-(terrain.transform.position.y+terrain.SampleHeight(p));
            return depth>.035f;
        }
        internal bool NearestWater(Vector3 p,out Vector3 result)
        {
            result=p;
            if(terrain==null)return false;
            if(landscape!=null)
            {
                result=landscape.NearestWater(p);
                Vector3 origin=terrain.transform.position,size=terrain.terrainData.size;
                result.x=Mathf.Clamp(result.x,origin.x+1,origin.x+size.x-1);
                result.z=Mathf.Clamp(result.z,origin.z+1,origin.z+size.z-1);
                if(TrySample(result,out float level,out _,out _)){result.y=level;return true;}
            }
            for(int ring=0;ring<=24;ring++)
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;Vector3 q=p+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*ring*5;
                if(TrySample(q,out float level,out _,out _)){result=new Vector3(q.x,level,q.z);return true;}
            }
            return false;
        }

        // Use only when the fixed scenario starts inside a classified water cell.
        public Vector3 GetDryStartingPosition(Vector3 start)
        {
            if(!IsWaterAt(start))return start;
            if(landscape!=null)return Vector3.up*terrain.SampleHeight(Vector3.zero);
            Vector3 local=start-terrain.transform.position;
            int cx=Mathf.FloorToInt(local.x/cellSize),cz=Mathf.FloorToInt(local.z/cellSize);
            float nearest=float.PositiveInfinity;
            int best=-1;
            for(int z=0;z<resolution;z++)
            for(int x=0;x<resolution;x++)
            {
                int index=z*resolution+x;
                if(mask[index]!=0)continue;
                float dist=(x-cx)*(x-cx)+(z-cz)*(z-cz);
                if(dist<nearest){nearest=dist;best=index;}
            }
            if(best<0)throw new InvalidOperationException("No dry starting land in scenario.");
            Vector3 result=terrain.transform.position+new Vector3(((best%resolution)+.5f)*cellSize,0,((best/resolution)+.5f)*cellSize);
            result.y=terrain.transform.position.y+terrain.SampleHeight(result);
            Debug.LogWarning("[CEYLON] Fixed start intersected a mapped water cell; using nearest dry cell.");
            return result;
        }

        private void OnDestroy()
        {
            if(mesh!=null)Destroy(mesh);
            if(material!=null)Destroy(material);
            if(shorelineData!=null)Destroy(shorelineData);
        }
    }
}
