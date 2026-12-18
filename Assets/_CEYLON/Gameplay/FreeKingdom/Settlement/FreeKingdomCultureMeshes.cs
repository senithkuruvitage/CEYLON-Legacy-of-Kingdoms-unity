using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Original meter-scale meshes generated from supplied architectural references.
    internal static class FreeKingdomCultureMeshes
    {
        public static bool IsCulture(FreeKingdomBuildingKind kind)=>
            kind==FreeKingdomBuildingKind.Temple||kind==FreeKingdomBuildingKind.Vatadageya;
        public static Mesh Create(FreeKingdomBuildingKind kind)
        {
            if(!IsCulture(kind))throw new ArgumentOutOfRangeException(nameof(kind));
            return Read(kind.ToString(),kind==FreeKingdomBuildingKind.Vatadageya,false);
        }
        public static Mesh CreateVatadageCollision()=>Read("VatadageyaCollision",false,true);
        private static Vector3Int Key(Vector3 p)=>new Vector3Int(Mathf.RoundToInt(p.x*10000),Mathf.RoundToInt(p.y*10000),Mathf.RoundToInt(p.z*10000));
        private static Mesh Read(string name,bool detailed,bool collision)
        {
            TextAsset asset=Resources.Load<TextAsset>("FreeKingdom/Culture/"+name);
            if(asset==null)throw new InvalidOperationException("Missing culture model: "+name);
            byte[] data=asset.bytes;
            using(var reader=new BinaryReader(new MemoryStream(data,false)))
            {
                if(reader.ReadUInt32()!=0x31594543u)throw new InvalidDataException("Unexpected culture model header: "+name);
                int count=reader.ReadInt32();
                if(count<=0||count%3!=0||count>(detailed?420000:300000)||data.Length!=8+16*count)
                    throw new InvalidDataException("Invalid culture model size: "+name);
                var vertices=new Vector3[count];var colors=new Color32[count];var indices=new int[count];var tags=new Vector2[count];
                for(int i=0;i<count;i++)
                {
                    vertices[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    byte r=reader.ReadByte(),g=reader.ReadByte(),b=reader.ReadByte(),a=reader.ReadByte();
                    colors[i]=new Color32(r,g,b,255);indices[i]=i;
                    tags[i]=new Vector2(detailed&&(a==8||a==9||a==10)?a:7,0);
                }
                var mesh=new Mesh{name="CEYLON "+name,indexFormat=count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.vertices=vertices;mesh.triangles=indices;
                if(collision){mesh.RecalculateBounds();return mesh;}
                mesh.colors32=colors;mesh.RecalculateNormals();
                var normals=mesh.normals;var uv=new Vector2[count];
                // Only sculpted statue surfaces have averaged normals; stairs and cut blocks remain crisp.
                if(detailed)
                {
                    var sums=new Dictionary<Vector3Int,Vector3>();
                    for(int i=0;i<count;i++)if(tags[i].x==10)
                    {
                        var k=Key(vertices[i]);sums.TryGetValue(k,out Vector3 old);sums[k]=old+normals[i];
                    }
                    for(int i=0;i<count;i++)if(tags[i].x==10)
                    {
                        var n=sums[Key(vertices[i])];if(n.sqrMagnitude>.001f)normals[i]=n.normalized;
                    }
                    mesh.normals=normals;
                }
                for(int i=0;i<count;i+=3)
                {
                    Vector3 n=Vector3.Cross(vertices[i+1]-vertices[i],vertices[i+2]-vertices[i]).normalized;
                    float x=Mathf.Abs(n.x),y=Mathf.Abs(n.y),z=Mathf.Abs(n.z);
                    bool radial=tags[i].x==8&&y<.65f;
                    float angle0=Mathf.Atan2(vertices[i].z,vertices[i].x);
                    for(int j=i;j<i+3;j++)
                    {
                        Vector3 v=vertices[j];
                        if(radial)
                        {
                            float a=Mathf.Atan2(v.z,v.x);
                            if(a-angle0>Mathf.PI)a-=2*Mathf.PI;
                            if(a-angle0<-Mathf.PI)a+=2*Mathf.PI;
                            uv[j]=new Vector2(a*Mathf.Sqrt(v.x*v.x+v.z*v.z),v.y);
                        }
                        else uv[j]=y>=x&&y>=z?new Vector2(v.x,v.z):x>=z?new Vector2(v.z,v.y):new Vector2(v.x,v.y);
                    }
                }
                mesh.uv=uv;mesh.uv2=tags;
                mesh.RecalculateBounds();mesh.UploadMeshData(false);return mesh;
            }
        }
        // The main entrance extends north from the circular platform.
        public static bool VatadageFootprint(Vector3 local,float pad=0)
        {
            float r=18.65f+pad;
            return local.x*local.x+local.z*local.z<=r*r||
                Mathf.Abs(local.x)<=2.65f+pad&&local.z>=-24.40f-pad&&local.z<=-17.6f+pad;
        }
    }
}
