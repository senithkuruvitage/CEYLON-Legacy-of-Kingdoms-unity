using System.Collections.Generic;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Original procedural animal silhouettes; part meshes use shared instanced material.
    internal static class FreeKingdomFaunaMeshes
    {
        public enum Kind { Elephant,Deer,Monkey,Peacock,Crocodile,Bird,Fish,WaterPlant,Stone }
        private static Color C(float r,float g,float b,float a=.05f)=>new Color(r,g,b,a);
        private static readonly Color Dark=C(.055f,.047f,.037f),Ivory=C(.81f,.78f,.65f);
        private sealed class Builder
        {
            private readonly List<Vector3> v=new List<Vector3>();
            private readonly List<Color> colors=new List<Color>();
            private readonly List<int> t=new List<int>();
            private void Add(Vector3 p,Color c){v.Add(p);colors.Add(c);}
            private void Quad(int a,int b,int c,int d){t.Add(a);t.Add(b);t.Add(c);t.Add(a);t.Add(c);t.Add(d);}
            internal void Oval(Vector3 center,Vector3 radius,Color color,int sides=20,int rows=14,Quaternion rotation=default)
            {
                if(rotation==default)rotation=Quaternion.identity;
                int start=v.Count;
                for(int j=0;j<=rows;j++)
                {
                    float p=j*Mathf.PI/rows,y=Mathf.Cos(p),r=Mathf.Sin(p);
                    for(int i=0;i<sides;i++)
                    {
                        float a=i*Mathf.PI*2/sides;
                        Color c=color*(.94f+.045f*Mathf.Cos(a*5+p*6)+.035f*y);c.a=color.a;
                        Add(center+rotation*Vector3.Scale(new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r),radius),c);
                    }
                }
                for(int j=0;j<rows;j++)for(int i=0;i<sides;i++)
                {
                    int a=start+j*sides+i,b=start+j*sides+(i+1)%sides;Quad(a,b,b+sides,a+sides);
                }
            }
            internal void Tube(Vector3[] points,float[] radii,Color color,int sides=12)
            {
                int start=v.Count;
                for(int j=0;j<points.Length;j++)
                {
                    Vector3 dir=(points[Mathf.Min(j+1,points.Length-1)]-points[Mathf.Max(0,j-1)]).normalized;
                    Vector3 x=Vector3.Cross(dir,Vector3.up).normalized;if(x.sqrMagnitude<.1f)x=Vector3.Cross(dir,Vector3.forward).normalized;
                    Vector3 z=Vector3.Cross(dir,x).normalized;
                    for(int i=0;i<sides;i++)
                    {
                        float a=i*2*Mathf.PI/sides;Color c=color*(.96f+.04f*Mathf.Sin(a*4+j));c.a=color.a;
                        Add(points[j]+(x*Mathf.Cos(a)+z*Mathf.Sin(a))*radii[j],c);
                    }
                }
                for(int j=0;j<points.Length-1;j++)for(int i=0;i<sides;i++)
                {
                    int a=start+j*sides+i,b=start+j*sides+(i+1)%sides;Quad(a,a+sides,b+sides,b);
                }
            }
            internal void Triangle(Vector3 a,Vector3 b,Vector3 c,Color color)
            {int i=v.Count;Add(a,color);Add(b,color);Add(c,color);t.AddRange(new[]{i,i+1,i+2});}
            internal Mesh Finish(string name)
            {
                var m=new Mesh{name=name};m.SetVertices(v);m.SetColors(colors);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;
            }
        }
        private static void Eyes(Builder b,Vector3 center,float x,float y,float z,float size)
        {
            foreach(int s in new[]{-1,1})
            {
                b.Oval(center+new Vector3(s*x,y,z),new Vector3(size,size,size*.9f),Dark,12,8);
                b.Oval(center+new Vector3(s*(x+size*.28f),y+size*.3f,z+size*.28f),Vector3.one*size*.22f,Ivory,8,5);
            }
        }
        internal static Mesh Body(Kind k)
        {
            var b=new Builder();
            switch(k)
            {
                case Kind.Elephant:
                {
                    Color skin=C(.36f,.35f,.32f),ear=C(.43f,.37f,.34f);
                    b.Oval(new Vector3(0,2.0f,-.15f),new Vector3(.86f,1.02f,1.29f),skin,30,20);
                    b.Oval(new Vector3(0,2.27f,1.02f),new Vector3(.64f,.72f,.59f),skin,26,18);
                    b.Oval(new Vector3(0,1.99f,1.42f),new Vector3(.39f,.42f,.32f),skin);
                    for(int s=-1;s<=1;s+=2)
                    {
                        b.Oval(new Vector3(s*.69f,2.30f,.95f),new Vector3(.10f,.60f,.46f),ear,24,16,Quaternion.Euler(0,s*18,s*12));
                        b.Tube(new[]{new Vector3(s*.30f,1.87f,1.41f),new Vector3(s*.37f,1.60f,1.80f),new Vector3(s*.36f,1.75f,2.14f)},
                            new[]{.105f,.064f,.003f},Ivory);
                    }
                    Eyes(b,new Vector3(0,2.38f,1.2f),.54f,0,.12f,.072f);
                    b.Tube(new[]{new Vector3(0,2.01f,1.45f),new Vector3(0,1.58f,1.66f),new Vector3(0,1.04f,1.74f),new Vector3(0,.66f,1.96f),new Vector3(0,.72f,2.09f)},new[]{.25f,.20f,.14f,.11f,.08f},skin,20);
                    b.Tube(new[]{new Vector3(0,2.04f,-1.28f),new Vector3(0,1.18f,-1.61f),new Vector3(.12f,.83f,-1.62f)},new[]{.075f,.045f,.025f},skin);
                    break;
                }
                case Kind.Deer:
                {
                    Color coat=C(.58f,.35f,.17f),cream=C(.78f,.66f,.43f);
                    b.Oval(new Vector3(0,1.06f,-.1f),new Vector3(.34f,.42f,.77f),coat,26,16);
                    b.Oval(new Vector3(0,1.12f,.38f),new Vector3(.28f,.4f,.36f),coat);
                    b.Oval(new Vector3(0,1.40f,.57f),new Vector3(.19f,.43f,.22f),coat,18,14,Quaternion.Euler(25,0,0));
                    b.Oval(new Vector3(0,1.73f,.75f),new Vector3(.18f,.24f,.29f),coat);
                    b.Oval(new Vector3(0,1.65f,.99f),new Vector3(.13f,.12f,.18f),cream);
                    Eyes(b,new Vector3(0,1.76f,.82f),.163f,0,.03f,.045f);b.Oval(new Vector3(0,1.64f,1.13f),new Vector3(.09f,.065f,.05f),Dark);
                    for(int s=-1;s<=1;s+=2)
                    {
                        b.Oval(new Vector3(s*.22f,1.9f,.71f),new Vector3(.07f,.19f,.09f),coat,16,12,Quaternion.Euler(-15,0,-s*32));
                        Vector3 a=new Vector3(s*.12f,1.93f,.69f),c=new Vector3(s*.26f,2.26f,.53f);
                        b.Tube(new[]{a,c,new Vector3(s*.34f,2.47f,.41f)},new[]{.042f,.027f,.002f},Ivory,9);
                        b.Tube(new[]{c,new Vector3(s*.43f,2.39f,.60f)},new[]{.027f,.002f},Ivory,9);
                        for(int j=0;j<6;j++)for(int i=0;i<3;i++)
                            b.Oval(new Vector3(s*(.30f-Mathf.Abs(i-1)*.035f),.98f+i*.1f,-.56f+j*.145f),new Vector3(.02f,.028f,.038f),cream,8,6);
                    }
                    b.Oval(new Vector3(0,1.16f,-.81f),new Vector3(.09f,.10f,.17f),cream);
                    break;
                }
                case Kind.Monkey:
                {
                    Color fur=C(.39f,.32f,.25f),face=C(.58f,.43f,.32f);
                    b.Oval(new Vector3(0,.59f,0),new Vector3(.23f,.34f,.31f),fur);
                    b.Oval(new Vector3(0,.90f,.20f),new Vector3(.20f,.20f,.19f),fur);
                    b.Oval(new Vector3(0,.87f,.33f),new Vector3(.145f,.145f,.10f),face);
                    Eyes(b,new Vector3(0,.93f,.35f),.085f,0,.05f,.027f);
                    for(int s=-1;s<=1;s+=2)b.Oval(new Vector3(s*.18f,.92f,.20f),new Vector3(.055f,.09f,.06f),face);
                    b.Tube(new[]{new Vector3(0,.48f,-.25f),new Vector3(0,.39f,-.55f),new Vector3(.10f,.69f,-.78f),new Vector3(.24f,.92f,-.70f)},new[]{.06f,.05f,.037f,.018f},fur,12);
                    break;
                }
                case Kind.Peacock:
                {
                    Color blue=C(.10f,.34f,.47f,.3f),green=C(.17f,.36f,.20f,.3f),brown=C(.37f,.30f,.18f);
                    b.Oval(new Vector3(0,.55f,-.04f),new Vector3(.28f,.30f,.46f),green);
                    b.Oval(new Vector3(0,.83f,.29f),new Vector3(.11f,.32f,.13f),blue);
                    b.Oval(new Vector3(0,1.14f,.31f),new Vector3(.12f,.14f,.15f),blue);
                    b.Tube(new[]{new Vector3(0,1.12f,.44f),new Vector3(0,1.10f,.58f)},new[]{.06f,.005f},Ivory);
                    Eyes(b,new Vector3(0,1.16f,.34f),.102f,0,.05f,.028f);
                    for(int s=-1;s<=1;s+=2)b.Oval(new Vector3(s*.21f,.58f,-.12f),new Vector3(.11f,.17f,.33f),brown);
                    for(int i=0;i<7;i++)b.Tube(new[]{new Vector3(0,.57f,-.34f),new Vector3((i-3)*.055f,.39f,-1.35f)},new[]{.055f,.014f},green,8);
                    for(int i=0;i<5;i++)b.Tube(new[]{new Vector3(0,1.24f,.26f),new Vector3((i-2)*.028f,1.42f,.20f)},new[]{.012f,.018f},blue,8);
                    break;
                }
                case Kind.Crocodile:
                {
                    Color skin=C(.29f,.34f,.20f,.33f),scute=C(.19f,.24f,.12f,.3f);
                    b.Oval(new Vector3(0,.29f,0),new Vector3(.39f,.31f,.96f),skin,26,16);
                    b.Oval(new Vector3(0,.25f,.83f),new Vector3(.35f,.23f,.50f),skin);
                    b.Oval(new Vector3(0,.21f,1.3f),new Vector3(.26f,.13f,.54f),skin);
                    b.Oval(new Vector3(0,.13f,1.29f),new Vector3(.25f,.084f,.51f),C(.46f,.44f,.27f));
                    Eyes(b,new Vector3(0,.41f,.80f),.24f,0,.16f,.052f);
                    for(int i=0;i<8;i++)for(int s=-1;s<=1;s+=2)
                        b.Oval(new Vector3(s*.13f,.52f,-.70f+i*.19f),new Vector3(.09f,.07f,.08f),scute,8,6);
                    for(int s=-1;s<=1;s+=2)for(int i=0;i<6;i++)
                        b.Oval(new Vector3(s*.23f,.17f,1.02f+i*.12f),new Vector3(.026f,.036f,.021f),Ivory,8,5);
                    b.Tube(new[]{new Vector3(0,.27f,-.78f),new Vector3(0,.23f,-1.3f),new Vector3(0,.15f,-1.94f),new Vector3(.12f,.11f,-2.45f)},new[]{.28f,.20f,.10f,.012f},skin,16);break;
                }
                case Kind.Bird:
                {
                    Color feather=C(.57f,.54f,.43f),head=C(.82f,.79f,.67f);
                    b.Oval(new Vector3(0,0,0),new Vector3(.15f,.13f,.28f),feather);
                    b.Oval(new Vector3(0,.07f,.24f),new Vector3(.10f,.10f,.10f),head);
                    b.Tube(new[]{new Vector3(0,.06f,.31f),new Vector3(0,.05f,.51f)},new[]{.05f,.003f},C(.48f,.27f,.10f));
                    Eyes(b,new Vector3(0,.09f,.26f),.08f,0,.035f,.025f);
                    b.Triangle(new Vector3(-.12f,0,-.13f),new Vector3(.12f,0,-.13f),new Vector3(0,0,-.45f),feather);break;
                }
                case Kind.Fish:
                {
                    Color silver=C(.44f,.57f,.48f,.86f),belly=C(.76f,.77f,.63f,.75f),fin=C(.46f,.44f,.28f,.65f);
                    // Streamlined continuous silhouette along Z: rounded head, tapered peduncle.
                    b.Oval(Vector3.zero,new Vector3(.118f,.18f,.38f),silver,28,18);
                    b.Oval(new Vector3(0,-.063f,.08f),new Vector3(.093f,.112f,.29f),belly,24,14);
                    b.Oval(new Vector3(0,.015f,.27f),new Vector3(.099f,.116f,.15f),silver,24,16);
                    Eyes(b,new Vector3(0,.055f,.24f),.097f,0,.045f,.043f);
                    b.Oval(new Vector3(0,-.025f,.405f),new Vector3(.055f,.025f,.016f),Dark,10,6);
                    b.Triangle(new Vector3(0,.125f,.12f),new Vector3(0,.32f,-.06f),new Vector3(0,.15f,-.21f),fin);
                    b.Triangle(new Vector3(0,-.09f,-.07f),new Vector3(0,-.24f,-.23f),new Vector3(0,-.09f,-.30f),fin);
                    for(int s=-1;s<=1;s+=2)
                    {
                        b.Triangle(new Vector3(s*.08f,-.01f,.15f),new Vector3(s*.22f,-.13f,-.04f),new Vector3(s*.08f,-.07f,-.12f),fin);
                        b.Oval(new Vector3(s*.107f,.01f,.13f),new Vector3(.009f,.096f,.014f),C(.27f,.37f,.30f,.6f),10,8);
                    }
                    break;
                }
                case Kind.WaterPlant:
                {
                    for(int i=0;i<9;i++)
                    {
                        float a=i*2.39996f;Vector3 end=new Vector3(Mathf.Cos(a)*.25f,.38f+i%3*.17f,Mathf.Sin(a)*.25f);
                        b.Tube(new[]{Vector3.zero,end*.48f,end},new[]{.016f,.025f,.002f},C(.17f+i*.015f,.33f,.15f,.22f),6);
                    }
                    break;
                }
                case Kind.Stone:
                {
                    b.Oval(new Vector3(0,.12f,0),new Vector3(.28f,.16f,.23f),C(.38f,.37f,.31f,.2f),13,10);
                    b.Oval(new Vector3(.19f,.085f,.04f),new Vector3(.13f,.10f,.17f),C(.46f,.44f,.35f,.25f),12,8);
                    break;
                }
            }
            return b.Finish(k+" body");
        }
        internal static Mesh Limb(Kind k)
        {
            var b=new Builder();
            switch(k)
            {
                case Kind.Elephant:
                    b.Oval(new Vector3(0,-.57f,0),new Vector3(.23f,.77f,.24f),C(.36f,.35f,.32f),18,14);
                    b.Oval(new Vector3(0,-1.33f,.07f),new Vector3(.24f,.19f,.28f),C(.34f,.32f,.29f));break;
                case Kind.Deer:
                    b.Tube(new[]{Vector3.zero,new Vector3(0,-.41f,-.035f),new Vector3(0,-.83f,.045f)},new[]{.098f,.054f,.035f},C(.49f,.29f,.14f));
                    b.Oval(new Vector3(0,-.87f,.06f),new Vector3(.055f,.065f,.075f),Dark);break;
                case Kind.Monkey:
                    b.Tube(new[]{Vector3.zero,new Vector3(0,-.22f,.03f),new Vector3(0,-.45f,.06f)},new[]{.075f,.054f,.039f},C(.37f,.30f,.23f));
                    b.Oval(new Vector3(0,-.47f,.08f),new Vector3(.06f,.045f,.085f),C(.53f,.40f,.30f));break;
                case Kind.Peacock:
                    b.Tube(new[]{Vector3.zero,new Vector3(0,-.26f,0),new Vector3(0,-.48f,.05f)},new[]{.027f,.023f,.017f},C(.53f,.43f,.30f),8);
                    for(int i=-1;i<=1;i++)b.Tube(new[]{new Vector3(0,-.48f,.05f),new Vector3(i*.055f,-.49f,.16f)},new[]{.017f,.002f},C(.53f,.43f,.30f),6);break;
                case Kind.Crocodile:
                    b.Tube(new[]{Vector3.zero,new Vector3(.17f,-.05f,.02f),new Vector3(.23f,-.18f,.15f)},new[]{.12f,.08f,.035f},C(.27f,.33f,.18f),10);break;
                case Kind.Bird:
                    b.Triangle(Vector3.zero,new Vector3(.26f,.02f,.13f),new Vector3(.71f,.01f,-.10f),C(.49f,.46f,.39f));
                    b.Triangle(Vector3.zero,new Vector3(.71f,.01f,-.10f),new Vector3(.28f,.01f,-.31f),C(.62f,.58f,.49f));
                    for(int i=0;i<5;i++)b.Triangle(new Vector3(.25f+i*.07f,0,-.11f),new Vector3(.29f+i*.08f,0,-.30f+i*.025f),new Vector3(.38f+i*.07f,0,-.17f),C(.66f,.62f,.52f));break;
                case Kind.Fish:
                    b.Oval(new Vector3(0,0,-.075f),new Vector3(.045f,.064f,.105f),C(.44f,.53f,.39f,.7f),16,10);
                    b.Triangle(Vector3.zero,new Vector3(0,.20f,-.26f),new Vector3(0,0,-.15f),C(.51f,.51f,.32f,.75f));
                    b.Triangle(Vector3.zero,new Vector3(0,0,-.15f),new Vector3(0,-.20f,-.25f),C(.51f,.51f,.32f,.75f));break;
            }
            return b.Finish(k+" limb");
        }
        internal static Mesh Fan()
        {
            var b=new Builder();Color green=C(.16f,.39f,.21f,.4f);
            for(int i=0;i<25;i++)
            {
                float a=Mathf.Lerp(-1.1f,1.1f,i/24f);
                Vector3 end=new Vector3(Mathf.Sin(a)*1.55f,.15f+Mathf.Cos(a)*1.45f,-.29f);
                b.Tube(new[]{Vector3.zero,end},new[]{.022f,.036f},green,8);
                b.Oval(end*.87f,new Vector3(.075f,.13f,.024f),C(.51f,.46f,.12f,.4f),14,10,Quaternion.Euler(0,0,-a*Mathf.Rad2Deg));
                b.Oval(end*.87f+Vector3.back*.025f,new Vector3(.052f,.073f,.018f),C(.12f,.39f,.43f,.6f),12,8);
                b.Oval(end*.87f+Vector3.back*.039f,new Vector3(.026f,.034f,.012f),C(.08f,.11f,.22f,.6f),10,6);
            }
            return b.Finish("Peacock fan");
        }
    }
}
