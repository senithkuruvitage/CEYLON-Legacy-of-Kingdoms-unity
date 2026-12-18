using System.Collections.Generic;
using UnityEngine;
using Ceylon.Core;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Original articulated RTS fallback, not a scanned human. One skinned body mesh per actor.
    // Gameplay stays on the parent object: rig has no physics, navigation or resource authority.
    [DisallowMultipleComponent]
    internal sealed class FreeKingdomVillagerVisual : MonoBehaviour
    {
        private FreeKingdomVillager identity;
        private Transform visual,pelvis,spine,head,leftArm,rightArm,leftFore,rightFore,leftLeg,rightLeg,leftShin,rightShin;
        private readonly List<Transform> bones=new List<Transform>();
        private readonly List<Mesh> owned=new List<Mesh>();
        private GameObject shoulderTool,handTool,sickle,beltSickle,basket;
        private SkinnedMeshRenderer bodyRenderer;
        private Material material;
        private FreeKingdomGatherer gatherer;
        private FreeKingdomBuilder builder;
        private FreeKingdomUnitMotor motor;
        private Vector3 last;
        private float motionTime,clock;
        private bool working,carrying,walking,playerAvatar;
        private FreeKingdomRiceStage riceStage;
        private Color skin,cloth,team,wood=new Color(.33f,.20f,.11f),iron=new Color(.40f,.43f,.43f);
        private static readonly Color Hair=new Color(.07f,.055f,.045f);
        private static readonly Color Linen=new Color(.77f,.70f,.53f);
        private static Transform Joint(Transform parent,string name,Vector3 pos)
        {
            var o=new GameObject(name).transform;o.SetParent(parent,false);o.localPosition=pos;return o;
        }
        private Transform Bone(Transform parent,string name,Vector3 pos)
        {var b=Joint(parent,name,pos);bones.Add(b);return b;}
        private int Id(Transform b)=>bones.IndexOf(b);

        public void Initialize(FreeKingdomVillager worker,Color playerColor,bool isPlayer=false)
        {
            identity=worker;team=playerColor;playerAvatar=isPlayer;
            int id=worker!=null?worker.UnitId:2;
            FreeKingdomProfession role=worker!=null?worker.Profession:FreeKingdomProfession.Builder;
            // Keep allegiance visible but use naturally dyed fabric rather than saturated blue.
            if(role==FreeKingdomProfession.Farmer)team=Color.Lerp(new Color(.43f,.32f,.20f),team,.20f);
            var old=GetComponent<MeshRenderer>();if(old==null||old.sharedMaterial==null)return;
            material=old.sharedMaterial;
            skin=Color.Lerp(new Color(.44f,.255f,.145f),new Color(.71f,.45f,.27f),(id%5)/4f);
            cloth=Color.Lerp(Linen,new Color(.65f,.55f,.39f),(id%3)/2f);
            bool female=role==FreeKingdomProfession.FruitGatherer;
            visual=Joint(transform,"CEYLON articulated character",Vector3.zero);
            pelvis=Bone(visual,"Pelvis",new Vector3(0,.94f,0));
            spine=Bone(pelvis,"Spine",new Vector3(0,.14f,0));
            head=Bone(spine,"Head",new Vector3(0,.43f,0));
            leftArm=Bone(spine,"Upper arm L",new Vector3(-.205f,.33f,0));
            rightArm=Bone(spine,"Upper arm R",new Vector3(.205f,.33f,0));
            leftFore=Bone(leftArm,"Forearm L",new Vector3(0,-.28f,0));
            rightFore=Bone(rightArm,"Forearm R",new Vector3(0,-.28f,0));
            leftLeg=Bone(pelvis,"Thigh L",new Vector3(-.105f,-.045f,0));
            rightLeg=Bone(pelvis,"Thigh R",new Vector3(.105f,-.045f,0));
            leftShin=Bone(leftLeg,"Calf L",new Vector3(0,-.445f,0));
            rightShin=Bone(rightLeg,"Calf R",new Vector3(0,-.445f,0));

            var b=new Shape(visual,bones);
            // One continuous torso silhouette, with narrower waist, rib cage and shoulders.
            b.Torso(spine,Id(spine),female?team:skin);
            if(female)b.Ring(spine,Id(spine),new Vector3(0,.015f,0),.06f,.151f,.10f,.158f,.103f,team,24);
            b.Oval(P(head),Id(head),new Vector3(0,-.027f,0),new Vector3(.064f,.09f,.058f),skin,12,8);
            b.Oval(P(head),Id(head),new Vector3(0,.117f,0),new Vector3(.105f,.139f,.096f),skin,28,20);
            b.Oval(P(head),Id(head),new Vector3(0,.071f,.036f),new Vector3(.078f,.075f,.069f),skin,22,15);
            b.Oval(P(head),Id(head),new Vector3(0,.105f,.10f),new Vector3(.023f,.039f,.035f),skin,12,8);
            for(int side=-1;side<=1;side+=2)
            {
                b.Oval(P(head),Id(head),new Vector3(side*.102f,.113f,.003f),new Vector3(.021f,.038f,.023f),skin,10,7);
                b.Oval(P(head),Id(head),new Vector3(side*.041f,.139f,.086f),new Vector3(.018f,.009f,.009f),new Color(.76f,.71f,.62f),12,8);
                b.Oval(P(head),Id(head),new Vector3(side*.041f,.139f,.094f),new Vector3(.008f,.008f,.004f),Hair,8,5);
                b.Oval(P(head),Id(head),new Vector3(side*.041f,.158f,.084f),new Vector3(.023f,.005f,.007f),Hair,9,5);
            }
            b.Oval(P(head),Id(head),new Vector3(0,.054f,.09f),new Vector3(.034f,.005f,.008f),new Color(.29f,.13f,.09f),10,5);
            b.Oval(P(head),Id(head),new Vector3(0,.205f,-.012f),new Vector3(.109f,.061f,.098f),Hair,24,16);
            if(female)
            {
                b.Oval(P(head),Id(head),new Vector3(0,.12f,-.077f),new Vector3(.106f,.126f,.06f),Hair,14,10);
                b.Oval(P(head),Id(head),new Vector3(0,.09f,-.144f),new Vector3(.066f,.067f,.055f),Hair,14,9);
            }
            else if(id%3==0)
                b.Oval(P(head),Id(head),new Vector3(0,.065f,.033f),new Vector3(.084f,.053f,.059f),Hair,12,8);
            if(!female&&(id%2==0||role==FreeKingdomProfession.Farmer))
            {
                b.Ring(P(head),Id(head),new Vector3(0,.19f,0),.035f,.117f,.107f,.113f,.103f,team,18);
                b.Box(P(head),Id(head),new Vector3(-.105f,.13f,-.025f),new Vector3(.035f,.13f,.07f),team);
            }

            // A folded waist wrap, not trousers. Team-coloured sash/hem.
            float hem=female?-.58f:-.38f;
            b.Ring(P(pelvis),Id(pelvis),new Vector3(0,hem,0),-hem+.075f,.235f,.156f,.157f,.108f,cloth,24,true);
            b.Ring(P(pelvis),Id(pelvis),new Vector3(0,hem,0),.05f,.238f,.158f,.231f,.155f,team,24,true);
            b.Ring(P(pelvis),Id(pelvis),new Vector3(0,.055f,0),.055f,.165f,.114f,.158f,.11f,team,20);
            b.Box(P(pelvis),Id(pelvis),new Vector3(.055f,hem*.38f,.154f),new Vector3(.045f,-hem*.82f,.012f),cloth*.87f);

            foreach(var arm in new[]{leftArm,rightArm})
            {
                b.Oval(P(arm),Id(arm),new Vector3(0,-.115f,0),new Vector3(.060f,.174f,.062f),skin,20,14);
                if(female)b.Oval(P(arm),Id(arm),new Vector3(0,-.04f,0),new Vector3(.068f,.092f,.069f),team,12,8);
            }
            foreach(var fore in new[]{leftFore,rightFore})
            {
                b.Oval(P(fore),Id(fore),new Vector3(0,-.115f,0),new Vector3(.048f,.163f,.050f),skin,20,14);
                b.Oval(P(fore),Id(fore),new Vector3(0,-.276f,.014f),new Vector3(.041f,.060f,.029f),skin,16,10);
                b.Oval(P(fore),Id(fore),new Vector3(.037f,-.252f,.034f),new Vector3(.014f,.039f,.017f),skin,12,8);
                for(int finger=0;finger<4;finger++)
                    b.Oval(fore,Id(fore),new Vector3(-.027f+finger*.017f,-.320f+(finger==3?.012f:0),.019f),new Vector3(.009f,.032f,.012f),skin,10,7);
            }
            foreach(var leg in new[]{leftLeg,rightLeg})
                b.Oval(P(leg),Id(leg),new Vector3(0,-.2f,0),new Vector3(.080f,.266f,.081f),skin,20,15);
            foreach(var shin in new[]{leftShin,rightShin})
            {
                b.Oval(P(shin),Id(shin),new Vector3(0,-.175f,0),new Vector3(.063f,.235f,.061f),skin,20,14);
                b.Oval(P(shin),Id(shin),new Vector3(0,-.387f,.061f),new Vector3(.064f,.055f,.132f),skin,14,8);
            }
            Mesh mesh=b.Finish(playerAvatar?"CEYLON Player":"CEYLON articulated "+role);owned.Add(mesh);
            var renderer=visual.gameObject.AddComponent<SkinnedMeshRenderer>();bodyRenderer=renderer;
                renderer.sharedMesh=mesh;renderer.sharedMaterial=material;renderer.bones=bones.ToArray();renderer.rootBone=pelvis;
            renderer.localBounds=new Bounds(Vector3.up*.9f,new Vector3(2.4f,2.7f,2.4f));
            renderer.updateWhenOffscreen=playerAvatar;
            renderer.shadowCastingMode=playerAvatar?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;
            old.enabled=false;
            if(!playerAvatar)BuildEquipment();
            last=transform.position;
        }
        public void SetAvatarVisible(bool visible)
        {
            if(bodyRenderer!=null&&playerAvatar)
                bodyRenderer.shadowCastingMode=visible?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }
        private static Transform P(Transform t)=>t;
        private GameObject Prop(Transform parent,string name,Vector3 loc,Quaternion rotation,System.Action<Shape,Transform> make)
        {
            var t=Joint(parent,name,loc);t.localRotation=rotation;
            var s=new Shape(t,null);make(s,t);var m=s.Finish(name);owned.Add(m);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=material;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return t.gameObject;
        }
        private void ToolShape(Shape s,Transform t,FreeKingdomProfession role)
        {
            float length=role==FreeKingdomProfession.Farmer?1.06f:role==FreeKingdomProfession.Fisherman?1.35f:.76f;
            s.Box(t,-1,new Vector3(0,length*.28f,0),new Vector3(.037f,length,.037f),wood);
            float y=length*.76f;
            if(role==FreeKingdomProfession.Woodcutter)
            {
                s.Box(t,-1,new Vector3(.05f,y,0),new Vector3(.17f,.13f,.035f),iron);
                s.Box(t,-1,new Vector3(.13f,y,0),new Vector3(.025f,.16f,.021f),new Color(.66f,.68f,.65f));
            }
            else if(role==FreeKingdomProfession.Miner)
            {
                s.Box(t,-1,new Vector3(0,y,0),new Vector3(.35f,.045f,.055f),iron);
                s.Box(t,-1,new Vector3(-.14f,y-.04f,0),new Vector3(.043f,.10f,.043f),iron);
                s.Box(t,-1,new Vector3(.14f,y-.04f,0),new Vector3(.043f,.10f,.043f),iron);
            }
            else if(role==FreeKingdomProfession.Builder)
                s.Box(t,-1,new Vector3(0,y,0),new Vector3(.23f,.10f,.09f),wood);
            else if(role==FreeKingdomProfession.Farmer)
                s.Box(t,-1,new Vector3(.08f,y,0),new Vector3(.19f,.15f,.035f),iron);
            else if(role==FreeKingdomProfession.Fisherman)
                s.Box(t,-1,new Vector3(0,y-.30f,.045f),new Vector3(.008f,.58f,.008f),Linen);
        }
        private void SickleShape(Shape s,Transform t)
        {
            s.Ring(t,-1,new Vector3(0,.02f,0),.17f,.018f,.018f,.016f,.016f,wood,16);
            s.Ring(t,-1,new Vector3(0,.17f,0),.033f,.018f,.018f,.018f,.018f,iron,16);
            s.SickleBlade(t,new Color(.36f,.38f,.37f),new Color(.65f,.67f,.64f));
        }
        private void BuildEquipment()
        {
            if(identity.Profession!=FreeKingdomProfession.FruitGatherer)
            {
                shoulderTool=Prop(spine,"Carried shoulder tool",new Vector3(.24f,.24f,.05f),Quaternion.Euler(62,0,-23),
                    (s,t)=>ToolShape(s,t,identity.Profession));
                handTool=Prop(rightFore,"Working tool",new Vector3(0,-.28f,.04f),Quaternion.Euler(92,0,0),
                    (s,t)=>ToolShape(s,t,identity.Profession));
                handTool.SetActive(false);
            }
            if(identity.Profession==FreeKingdomProfession.Farmer)
            {
                beltSickle=Prop(pelvis,"Belt sickle",new Vector3(-.18f,-.12f,.08f),Quaternion.Euler(0,0,-35),SickleShape);
                sickle=Prop(rightFore,"Harvest sickle",new Vector3(0,-.27f,.04f),Quaternion.Euler(90,0,0),SickleShape);
                sickle.SetActive(false);
            }
            basket=Prop(leftFore,"Produce basket",new Vector3(-.06f,-.25f,.10f),Quaternion.Euler(0,0,0),(s,t)=>
            {
                s.Ring(t,-1,new Vector3(0,-.12f,0),.18f,.10f,.10f,.16f,.16f,new Color(.59f,.40f,.20f),18,true);
                s.Oval(t,-1,new Vector3(0,.05f,0),new Vector3(.14f,.04f,.14f),new Color(.74f,.60f,.26f),12,7);
            });
            basket.SetActive(identity.Profession==FreeKingdomProfession.FruitGatherer);
        }
        private void LateUpdate()
        {
            if(visual==null||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return;
            if(playerAvatar)
            {
                float step=Time.deltaTime;if(step<=0)return;
                Vector3 delta=transform.position-last;delta.y=0;last=transform.position;
                float speed=delta.magnitude/step;
                bool moving=speed>.15f;
                motionTime+=step*(moving?Mathf.Lerp(8,14,Mathf.Clamp01(speed/5.6f)):1.5f);
                float swing=Mathf.Sin(motionTime),strength=moving?Mathf.Lerp(26,43,Mathf.Clamp01(speed/5.6f)):0;
                pelvis.localPosition=new Vector3(0,.94f+(moving?Mathf.Abs(swing)*.035f:Mathf.Sin(motionTime)*.006f),0);
                spine.localRotation=Quaternion.Euler(moving?Mathf.Min(speed*2,12):0,0,0);
                leftLeg.localRotation=Quaternion.Euler(swing*strength,0,0);rightLeg.localRotation=Quaternion.Euler(-swing*strength,0,0);
                leftShin.localRotation=Quaternion.Euler(Mathf.Max(0,-swing)*strength,0,0);rightShin.localRotation=Quaternion.Euler(Mathf.Max(0,swing)*strength,0,0);
                leftArm.localRotation=Quaternion.Euler(-swing*strength*.7f,0,8);rightArm.localRotation=Quaternion.Euler(swing*strength*.7f,0,-8);
                return;
            }
            if(identity==null)return;
            float dt=Time.deltaTime;if(dt<=0)return;
            if(bodyRenderer!=null&&!bodyRenderer.isVisible){last=transform.position;return;}
            if(motor==null)motor=GetComponent<FreeKingdomUnitMotor>();
            if(gatherer==null&&identity.Profession!=FreeKingdomProfession.Builder)gatherer=GetComponent<FreeKingdomGatherer>();
            if(builder==null&&identity.Profession==FreeKingdomProfession.Builder)builder=GetComponent<FreeKingdomBuilder>();
            clock-=dt;
            if(clock<=0)
            {
                clock=.12f;
                working=(gatherer!=null&&gatherer.Working)||(builder!=null&&builder.Working);
                carrying=gatherer!=null&&gatherer.Carrying;
                riceStage=gatherer!=null?gatherer.RiceStage:FreeKingdomRiceStage.Fallow;
            }
            Vector3 d=transform.position-last;d.y=0;last=transform.position;
            walking=d.sqrMagnitude>.000002f&&(playerAvatar||(motor!=null&&motor.HasRoute));
            motionTime+=dt*(walking?10.4f:working?4.6f:1.5f);
            float wave=Mathf.Sin(motionTime),opp=Mathf.Sin(motionTime+Mathf.PI);
            bool farmer=identity.Profession==FreeKingdomProfession.Farmer;
            bool plough=farmer&&(working||walking)&&gatherer!=null&&gatherer.Target!=null&&riceStage==FreeKingdomRiceStage.Ploughing;
            bool harvest=farmer&&working&&riceStage==FreeKingdomRiceStage.Ripe;
            bool sow=farmer&&working&&riceStage==FreeKingdomRiceStage.Sowing;
            bool useTool=working&&!sow&&!harvest&&identity.Profession!=FreeKingdomProfession.FruitGatherer;
            pelvis.localPosition=new Vector3(0,.94f+(walking?Mathf.Abs(wave)*.024f:Mathf.Sin(motionTime)*.008f),0);
            spine.localRotation=Quaternion.Euler(working?(harvest?35f:plough?22f:12f+wave*5f):walking?4f:0,0,walking?wave*2f:0);
            leftLeg.localRotation=Quaternion.Euler(walking?wave*31f:working?wave*3f:0,0,0);
            rightLeg.localRotation=Quaternion.Euler(walking?opp*31f:working?opp*3f:0,0,0);
            leftShin.localRotation=Quaternion.Euler(walking?Mathf.Max(0,-wave)*38f:0,0,0);
            rightShin.localRotation=Quaternion.Euler(walking?Mathf.Max(0,-opp)*38f:0,0,0);
            float arm=walking?wave*28f:0;
            leftArm.localRotation=Quaternion.Euler(working?-30f-wave*20f:arm,0,8);
            rightArm.localRotation=Quaternion.Euler(working?-58f-wave*52f:-arm,0,-8);
            leftFore.localRotation=Quaternion.Euler(working?-35f:-12,0,0);
            rightFore.localRotation=Quaternion.Euler(working?-35f-wave*35f:-12,0,0);
            if(carrying){leftArm.localRotation=Quaternion.Euler(-32,0,10);leftFore.localRotation=Quaternion.Euler(-70,0,0);}
            if(!working&&!carrying&&shoulderTool!=null)
            {
                rightArm.localRotation=Quaternion.Euler(-22,0,-16);
                rightFore.localRotation=Quaternion.Euler(-95,0,0);
            }
            if(shoulderTool!=null)shoulderTool.SetActive(!working&&!carrying&&!plough);
            if(handTool!=null)handTool.SetActive(useTool);
            if(sickle!=null)sickle.SetActive(harvest);
            if(beltSickle!=null)beltSickle.SetActive(!harvest);
            if(basket!=null)basket.SetActive(carrying||identity.Profession==FreeKingdomProfession.FruitGatherer||sow);
        }
        private void OnDestroy(){foreach(var m in owned)if(m!=null)Destroy(m);}

        private sealed class Shape
        {
            private readonly Transform root;
            private readonly List<Transform> rig;
            private readonly List<Vector3> vertices=new List<Vector3>();
            private readonly List<Color> colors=new List<Color>();
            private readonly List<int> triangles=new List<int>();
            private readonly List<BoneWeight> weights=new List<BoneWeight>();
            public Shape(Transform r,List<Transform> bones){root=r;rig=bones;}
            private void Vertex(Transform at,int bone,Vector3 v,Color c)
            {
                vertices.Add(root.InverseTransformPoint(at.TransformPoint(v)));
                colors.Add(c);
                if(rig!=null)weights.Add(new BoneWeight{boneIndex0=bone,weight0=1});
            }
            private void Quad(int a,int b,int c,int d)
            {triangles.Add(a);triangles.Add(b);triangles.Add(c);triangles.Add(a);triangles.Add(c);triangles.Add(d);}
            public void Torso(Transform at,int bone,Color color)
            {
                float[] heights={-.015f,.045f,.13f,.22f,.30f,.36f,.40f};
                float[] widths={.125f,.153f,.161f,.187f,.208f,.174f,.072f};
                float[] depths={.089f,.095f,.106f,.119f,.113f,.090f,.064f};
                const int sides=28;int start=vertices.Count;
                for(int j=0;j<heights.Length;j++)for(int i=0;i<sides;i++)
                {
                    float a=i*Mathf.PI*2/sides;
                    float front=Mathf.Sin(a);
                    float accent=j==3&&front>0?.014f*Mathf.Abs(Mathf.Cos(a)):0;
                    Vertex(at,bone,new Vector3(Mathf.Cos(a)*widths[j],heights[j],front*(depths[j]+accent)),color);
                }
                for(int j=0;j<heights.Length-1;j++)for(int i=0;i<sides;i++)
                {
                    int a=start+j*sides+i,b=start+j*sides+(i+1)%sides;Quad(a,a+sides,b+sides,b);
                }
            }
            public void SickleBlade(Transform at,Color steel,Color edge)
            {
                int start=vertices.Count;const int count=25;
                for(int j=0;j<count;j++)
                {
                    float q=j/(float)(count-1),a=Mathf.Lerp(192f,12f,q)*Mathf.Deg2Rad;
                    Vector3 dir=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0),center=new Vector3(.105f,.24f,0);
                    float outer=.127f,inner=outer-Mathf.Lerp(.042f,.002f,Mathf.Pow(q,2));
                    Vertex(at,-1,center+dir*outer+Vector3.forward*.006f,steel);
                    Vertex(at,-1,center+dir*inner+Vector3.forward*.001f,edge);
                    Vertex(at,-1,center+dir*outer-Vector3.forward*.006f,steel);
                    Vertex(at,-1,center+dir*inner-Vector3.forward*.001f,edge);
                }
                for(int j=0;j<count-1;j++)
                {
                    int a=start+j*4,b=a+4;
                    Quad(a,b,b+1,a+1);Quad(a+2,a+3,b+3,b+2);
                    Quad(a,a+2,b+2,b);Quad(a+1,b+1,b+3,a+3);
                }
            }
            public void Oval(Transform at,int bone,Vector3 center,Vector3 scale,Color color,int sides,int rows)
            {
                int start=vertices.Count;
                for(int j=0;j<=rows;j++)
                {
                    float pi=Mathf.PI*j/rows,rad=Mathf.Sin(pi),y=Mathf.Cos(pi);
                    for(int i=0;i<sides;i++)
                    {
                        float a=2*Mathf.PI*i/sides;
                        Vertex(at,bone,center+Vector3.Scale(new Vector3(rad*Mathf.Cos(a),y,rad*Mathf.Sin(a)),scale),color);
                    }
                }
                for(int j=0;j<rows;j++)for(int i=0;i<sides;i++)
                {
                    int a=start+j*sides+i,b=start+j*sides+(i+1)%sides;
                    Quad(a,b,b+sides,a+sides);
                }
            }
            public void Ring(Transform at,int bone,Vector3 bottom,float height,float botX,float botZ,float topX,float topZ,Color color,int sides,bool folds=false)
            {
                int start=vertices.Count;
                for(int j=0;j<4;j++)
                for(int i=0;i<sides;i++)
                {
                    float a=i*2*Mathf.PI/sides,progress=j/3f;
                    float fold=folds?1+.035f*Mathf.Sin(a*10):1f;
                    var v=bottom+new Vector3(Mathf.Cos(a)*Mathf.Lerp(botX,topX,progress)*fold,
                        height*progress,Mathf.Sin(a)*Mathf.Lerp(botZ,topZ,progress)*fold);
                    Color tint=color*(folds?(.92f+.08f*Mathf.Cos(a*10)):1f);tint.a=1;
                    Vertex(at,bone,v,tint);
                }
                for(int j=0;j<3;j++)for(int i=0;i<sides;i++)
                {
                    int a=start+j*sides+i,b=start+j*sides+(i+1)%sides;Quad(a,a+sides,b+sides,b);
                }
            }
            public void Box(Transform at,int bone,Vector3 center,Vector3 size,Color color)
            {
                int start=vertices.Count;size*=.5f;
                for(int z=-1;z<=1;z+=2)for(int y=-1;y<=1;y+=2)for(int x=-1;x<=1;x+=2)
                    Vertex(at,bone,center+Vector3.Scale(new Vector3(x,y,z),size),color);
                Quad(start,start+2,start+3,start+1);Quad(start+4,start+5,start+7,start+6);
                Quad(start,start+1,start+5,start+4);Quad(start+2,start+6,start+7,start+3);
                Quad(start,start+4,start+6,start+2);Quad(start+1,start+3,start+7,start+5);
            }
            public Mesh Finish(string name)
            {
                var m=new Mesh{name=name};m.SetVertices(vertices);m.SetColors(colors);m.SetTriangles(triangles,0);
                m.RecalculateNormals();m.RecalculateBounds();
                if(rig!=null)
                {
                    var binds=new Matrix4x4[rig.Count];
                    for(int i=0;i<rig.Count;i++)binds[i]=rig[i].worldToLocalMatrix*root.localToWorldMatrix;
                    m.bindposes=binds;m.boneWeights=weights.ToArray();
                }
                return m;
            }
        }
    }
}
