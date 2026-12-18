using System.Collections.Generic;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    internal sealed class FreeKingdomTorchMeshes
    {
        private readonly List<Vector3> vertices=new List<Vector3>();
        private readonly List<Color> colors=new List<Color>();
        private readonly List<int> triangles=new List<int>();
        private void RingShape(float y0,float y1,float r0,float r1,Color c0,Color c1,int sides,Vector2 center)
        {
            int start=vertices.Count;
            for(int row=0;row<2;row++)
                for(int i=0;i<sides;i++)
                {
                    float a=i*Mathf.PI*2/sides,r=row==0?r0:r1;
                    vertices.Add(new Vector3(center.x+Mathf.Cos(a)*r,row==0?y0:y1,center.y+Mathf.Sin(a)*r));
                    colors.Add(row==0?c0:c1);
                }
            for(int i=0;i<sides;i++)
            {
                int a=start+i,b=start+(i+1)%sides;
                triangles.Add(a);triangles.Add(a+sides);triangles.Add(b+sides);
                triangles.Add(a);triangles.Add(b+sides);triangles.Add(b);
            }
        }
        private Mesh Finish(string name)
        {
            var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        internal static Mesh Fixture()
        {
            var b=new FreeKingdomTorchMeshes();
            Color timber=new Color(.36f,.23f,.13f),dark=new Color(.22f,.14f,.09f),basket=new Color(.41f,.27f,.13f);
            b.RingShape(0,1.29f,.057f,.038f,dark,timber,9,Vector2.zero);
            b.RingShape(1.25f,1.43f,.064f,.126f,dark,basket,12,Vector2.zero);
            b.RingShape(1.43f,1.49f,.132f,.132f,basket,dark,12,Vector2.zero);
            b.RingShape(1.49f,1.41f,.115f,.045f,dark,dark,12,Vector2.zero);
            for(int i=0;i<3;i++)
                b.RingShape(1.12f+i*.055f,1.14f+i*.055f,.056f,.056f,basket,dark,9,Vector2.zero);
            return b.Finish("Timber and woven torch holder");
        }
        internal static Mesh Flame()
        {
            var b=new FreeKingdomTorchMeshes();
            Color red=new Color(.96f,.14f,.025f,.52f),orange=new Color(1,.38f,.025f,.86f);
            Color gold=new Color(1,.76f,.16f,.80f),tip=new Color(1,.32f,.02f,.04f);
            b.RingShape(0,.10f,.045f,.115f,red,orange,9,Vector2.zero);
            b.RingShape(.10f,.25f,.115f,.072f,orange,gold,9,Vector2.zero);
            b.RingShape(.25f,.45f,.072f,.002f,gold,tip,9,Vector2.zero);
            Color core=new Color(1,.93f,.51f,.98f);
            b.RingShape(.015f,.15f,.035f,.060f,core,core,8,Vector2.zero);
            b.RingShape(.15f,.31f,.060f,.002f,core,new Color(1,.50f,.05f,.10f),8,Vector2.zero);
            return b.Finish("Layered oil flame");
        }
    }
}
