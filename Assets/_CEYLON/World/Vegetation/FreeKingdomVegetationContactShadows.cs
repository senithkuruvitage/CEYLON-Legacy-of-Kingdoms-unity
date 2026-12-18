using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ceylon.Gameplay.FreeKingdom
{
    // One combined, terrain-conforming, soft shadow mesh. No extra shadow-map pass.
    internal sealed class FreeKingdomVegetationContactShadows
    {
        private const int Cap=220, Segments=12;
        private readonly Terrain terrain;
        private readonly FreeKingdomWaterSystem water;
        private readonly Transform root;
        private readonly Mesh mesh;
        private readonly Material material;
        private readonly Vector3[] samples=new Vector3[Segments+1];
        private readonly List<Vector3> vertices=new List<Vector3>(Cap*(Segments+1));
        private readonly List<Color> colors=new List<Color>(Cap*(Segments+1));
        private readonly List<int> indices=new List<int>(Cap*Segments*3);

        public FreeKingdomVegetationContactShadows(Transform parent,Terrain ground,FreeKingdomWaterSystem waterSystem)
        {
            terrain=ground;water=waterSystem;
            Shader shader=Resources.Load<Shader>("FreeKingdom/Vegetation/VegetationContactShadow");
            if(shader==null||!shader.isSupported) return;
            var obj=new GameObject("Vegetation Contact Shadows");
            root=obj.transform;root.SetParent(parent,false);
            mesh=new Mesh { name="Combined vegetation contact shadows" };
            mesh.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            material=new Material(shader);
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }

        private bool Sample(Vector3 p,out Vector3 vertex)
        {
            Vector3 origin=terrain.transform.position;
            float x=p.x-origin.x,z=p.z-origin.z;
            Vector3 size=terrain.terrainData.size;
            vertex=Vector3.zero;
            if(x<0||z<0||x>=size.x||z>=size.z||water!=null&&water.IsWaterAt(p)) return false;
            p.y=origin.y+terrain.terrainData.GetInterpolatedHeight(x/size.x,z/size.z)+.18f;
            vertex=root.InverseTransformPoint(p);
            return true;
        }

        private bool Add(Matrix4x4 transform,int type,Vector3 direction)
        {
            Vector4 column=transform.GetColumn(3);
            Vector3 basePos=new Vector3(column.x,column.y,column.z);
            float scale=transform.GetColumn(0).magnitude;
            float width=(type==0?3.5f:type==3?1.3f:2.7f)*scale;
            float length=width*(type==3?1.1f:1.65f);
            Vector3 center=basePos+direction*(type==3?.3f:2.1f)*scale;
            Vector3 side=Vector3.Cross(Vector3.up,direction);
            if(!Sample(center,out samples[0])) return false;
            for(int i=0;i<Segments;i++)
            {
                float angle=i*Mathf.PI*2f/Segments;
                if(!Sample(center+direction*(Mathf.Cos(angle)*length)+side*(Mathf.Sin(angle)*width),
                    out samples[i+1])) return false;
            }
            int first=vertices.Count;
            for(int i=0;i<samples.Length;i++)
            {
                vertices.Add(samples[i]);
                colors.Add(new Color(0,0,0,i==0?(type==3?.23f:.38f):0f));
            }
            for(int i=0;i<Segments;i++)
            {
                indices.Add(first);
                indices.Add(first+i+1);
                indices.Add(first+(i+1)%Segments+1);
            }
            return true;
        }

        public void Rebuild(List<Matrix4x4>[] instances)
        {
            if(mesh==null)return;
            vertices.Clear();colors.Clear();indices.Clear();
            Vector3 direction=RenderSettings.sun!=null?RenderSettings.sun.transform.forward:new Vector3(-.57f,0,.82f);
            direction.y=0;
            if(direction.sqrMagnitude<.01f)direction=Vector3.forward;
            direction.Normalize();
            int total=0;
            // Near-instance lists only; shadows disappear at the far LOD to save fill rate.
            for(int type=0;type<4&&total<Cap;type++)
                foreach(var matrix in instances[type])
                {
                    if(Add(matrix,type,direction))total++;
                    if(total>=Cap)break;
                }
            mesh.Clear();
            if(vertices.Count==0)return;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0,true);
        }

        public void Dispose()
        {
            if(root!=null)Object.Destroy(root.gameObject);
            if(material!=null)Object.Destroy(material);
            if(mesh!=null)Object.Destroy(mesh);
        }
    }
}
