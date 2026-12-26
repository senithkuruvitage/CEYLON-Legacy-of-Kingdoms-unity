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
        private Transform visual,pelvis,spine,head,leftArm,rightArm,leftFore,rightFore,leftLeg,rightLeg,leftShin,rightShin,leftFoot,rightFoot,clothHem,leftEye,rightEye;
        private readonly List<Transform> bones=new List<Transform>();
        private readonly List<Mesh> owned=new List<Mesh>();
        private GameObject shoulderTool,handTool,sickle,beltSickle,basket,logs;
        private Quaternion[] lastPose;
        private float gait, walkCycle, actionTime, idleTime, lodTime;
        private int action;
        private Vector3 moveDirection;
        private Camera animationCamera;
        private CharacterController avatarController;
        private FootPlacement footPlacement;
        private SkinnedMeshRenderer bodyRenderer;
        private Material material;
        private FreeKingdomGatherer gatherer;
        private FreeKingdomBuilder builder;
        
        private Vector3 last;
        private float clock;
        private bool working,carrying,walking,playerAvatar,swimming;
        private float swimStrength,swimPhase;
        private float strideVariation=1f, idleVariation=1f;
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
            bool farmer=role==FreeKingdomProfession.Farmer;
            bool monk=role==FreeKingdomProfession.BuddhistMonk;
            bool lumber=role==FreeKingdomProfession.Woodcutter;
            strideVariation=Mathf.Lerp(.94f,1.06f,(id%11)/10f);
            idleVariation=Mathf.Lerp(.85f,1.15f,(id%7)/6f);
            Color hair=farmer?new Color(.48f,.46f,.42f):Hair;
            Color pale=new Color(.80f,.755f,.65f),robe=new Color(.56f,.285f,.105f);
            if(farmer){skin=new Color(.54f,.32f,.205f);cloth=pale;team=pale*.87f;}
            if(lumber){skin=new Color(.60f,.36f,.22f);cloth=new Color(.41f,.33f,.24f);team=cloth*.78f;}
            if(monk){skin=new Color(.63f,.405f,.27f);cloth=robe;team=robe*.82f;}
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

            leftFoot=Bone(leftShin,"Ankle L",new Vector3(0,-.40f,0));
            rightFoot=Bone(rightShin,"Ankle R",new Vector3(0,-.40f,0));
            clothHem=Bone(pelvis,"Cloth drape",new Vector3(0,-.12f,0));
            leftEye=Bone(head,"Eye L",new Vector3(-.041f,.139f,.086f));
            rightEye=Bone(head,"Eye R",new Vector3(.041f,.139f,.086f));
            var b=new Shape(visual,bones);
            // One continuous torso silhouette, with narrower waist, rib cage and shoulders.
            b.Torso(spine,Id(spine),female?team:skin);
            if(!female)
            {
                // Subtle anatomical relief rather than a flat block.
                for(int side=-1;side<=1;side+=2)
                {
                    b.Oval(spine,Id(spine),new Vector3(side*.081f,.252f,.076f),new Vector3(.086f,.057f,.048f),skin,18,10);
                    b.Oval(spine,Id(spine),new Vector3(side*.056f,.105f,.073f),new Vector3(.055f,.086f,.030f),skin*.98f,16,10);
                }
            }
            if(monk)b.Robe(spine,Id(spine),robe);
            if(female)b.Ring(spine,Id(spine),new Vector3(0,.015f,0),.06f,.151f,.10f,.158f,.103f,team,24);
            b.Oval(P(head),Id(head),new Vector3(0,-.027f,0),new Vector3(.064f,.09f,.058f),skin,12,8);
            float faceWidth=Mathf.Lerp(.098f,.112f,(id%7)/6f);
            b.Oval(P(head),Id(head),new Vector3(0,.117f,0),new Vector3(faceWidth,.139f,.096f),skin,28,20);
            b.Oval(P(head),Id(head),new Vector3(0,.071f,.036f),new Vector3(.078f,.075f,.069f),skin,22,15);
            b.Oval(P(head),Id(head),new Vector3(0,.105f,.10f),new Vector3(.017f,.037f,.031f),skin,16,12);
            b.Oval(head,Id(head),new Vector3(0,.085f,.122f),new Vector3(.019f,.013f,.018f),skin,16,10);
            for(int side=-1;side<=1;side+=2)
                b.Oval(head,Id(head),new Vector3(side*.016f,.082f,.115f),new Vector3(.010f,.010f,.014f),skin*.95f,12,8);
            for(int side=-1;side<=1;side+=2)
            {
                b.Oval(P(head),Id(head),new Vector3(side*.102f,.113f,.003f),new Vector3(.021f,.038f,.023f),skin,10,7);
                var eye=side<0?leftEye:rightEye;
                b.Oval(eye,Id(eye),Vector3.zero,new Vector3(.017f,.007f,.007f),new Color(.67f,.59f,.48f),14,9);
                b.Oval(eye,Id(eye),new Vector3(0,0,.006f),new Vector3(.007f,.007f,.004f),new Color(.19f,.12f,.075f),12,8);
                b.Oval(eye,Id(eye),new Vector3(0,0,.009f),new Vector3(.004f,.004f,.0025f),Hair,10,7);
                b.Oval(eye,Id(eye),new Vector3(-.002f,.002f,.011f),new Vector3(.0015f,.0015f,.001f),new Color(.85f,.78f,.69f),8,5);
                b.Oval(P(head),Id(head),new Vector3(side*.041f,.158f,.084f),new Vector3(.023f,.004f,.007f),hair,9,5);
            }
            b.Oval(P(head),Id(head),new Vector3(0,.054f,.09f),new Vector3(.034f,.005f,.008f),new Color(.29f,.13f,.09f),10,5);
            if(!monk)
            {
                b.Oval(head,Id(head),new Vector3(0,.205f,-.012f),new Vector3(.107f,.052f,.097f),hair,28,18);
                for(int j=0;j<9;j++)
                {
                    float a=j*Mathf.PI/8;
                    b.Oval(head,Id(head),new Vector3(Mathf.Cos(a)*.068f,.221f+Mathf.Sin(a)*.014f,-.016f),new Vector3(.034f,.037f,.075f),hair*(.92f+.025f*(j%4)),14,9);
                }
            }
            else b.Oval(head,Id(head),new Vector3(0,.207f,-.008f),new Vector3(.098f,.041f,.09f),skin*.94f,24,12);
            if(lumber||farmer)
            {
                // Jawline, beard and moustache in distinct shades.
                b.Oval(head,Id(head),new Vector3(0,.037f,.054f),new Vector3(.072f,.052f,.055f),hair,24,14);
                for(int side=-1;side<=1;side+=2)
                {
                    b.Oval(head,Id(head),new Vector3(side*.068f,.079f,.035f),new Vector3(.025f,.051f,.048f),hair,18,12);
                    b.Oval(head,Id(head),new Vector3(side*.020f,.066f,.098f),new Vector3(.025f,.010f,.011f),hair*.90f,16,8);
                    if(farmer)
                    {
                        b.Oval(head,Id(head),new Vector3(side*.042f,.122f,.085f),new Vector3(.026f,.008f,.009f),skin*.81f,14,8);
                        b.Oval(head,Id(head),new Vector3(side*.055f,.177f,.077f),new Vector3(.036f,.003f,.006f),skin*.87f,14,8);
                    }
                }
            }
            if(female)
            {
                b.Oval(P(head),Id(head),new Vector3(0,.12f,-.077f),new Vector3(.106f,.126f,.06f),Hair,14,10);
                b.Oval(P(head),Id(head),new Vector3(0,.09f,-.144f),new Vector3(.066f,.067f,.055f),Hair,14,9);
            }
            else if(!monk&&!farmer&&!lumber&&id%3==0)
                b.Oval(P(head),Id(head),new Vector3(0,.065f,.033f),new Vector3(.084f,.053f,.059f),Hair,12,8);
            if(!female&&!monk&&!lumber&&(id%2==0||farmer))
            {
                if(farmer)
                {
                    b.Headwrap(head,Id(head),pale);
                    b.Oval(head,Id(head),new Vector3(0,.161f,-.112f),new Vector3(.049f,.034f,.031f),pale*.92f,20,12);
                    b.Oval(head,Id(head),new Vector3(-.027f,.103f,-.107f),new Vector3(.029f,.077f,.018f),pale,16,12);
                    b.Oval(head,Id(head),new Vector3(.036f,.092f,-.11f),new Vector3(.026f,.065f,.017f),pale*.9f,16,12);
                }
                else
                {
                    b.Ring(head,Id(head),new Vector3(0,.19f,0),.035f,.117f,.107f,.113f,.103f,team,18);
                    b.Box(head,Id(head),new Vector3(-.105f,.13f,-.025f),new Vector3(.035f,.13f,.07f),team);
                }
            }

            // A folded waist wrap, not trousers. Team-coloured sash/hem.
            if(farmer)
            {
                // Separate gathered thigh fabric and the central tucked amudaya.
                foreach(var leg in new[]{leftLeg,rightLeg})
                {
                    b.Ring(leg,Id(leg),new Vector3(0,-.26f,0),.30f,.112f,.115f,.125f,.122f,pale,32,true);
                    b.Oval(leg,Id(leg),new Vector3(0,-.14f,.012f),new Vector3(.121f,.159f,.121f),pale*.98f,24,16);
                }
                b.Oval(pelvis,Id(pelvis),new Vector3(0,-.135f,.108f),new Vector3(.086f,.198f,.054f),pale,24,16);
                b.Oval(pelvis,Id(pelvis),new Vector3(0,-.12f,-.104f),new Vector3(.078f,.15f,.036f),pale*.91f,20,12);
                b.Ring(pelvis,Id(pelvis),new Vector3(0,.035f,0),.075f,.169f,.124f,.161f,.118f,pale*.91f,32,true);
            }
            else
            {
                float hem=monk?-.72f:female?-.58f:-.39f;
                b.Ring(pelvis,Id(pelvis),new Vector3(0,hem,0),-hem+.10f,monk?.27f:.225f,monk?.20f:.159f,.165f,.12f,cloth,40,true,Id(clothHem));
                b.Ring(pelvis,Id(pelvis),new Vector3(0,hem,0),.035f,monk?.271f:.228f,monk?.201f:.161f,monk?.269f:.225f,monk?.199f:.158f,cloth*.88f,40,true,Id(clothHem),true);
                b.Ring(pelvis,Id(pelvis),new Vector3(0,.055f,0),.065f,.172f,.124f,.162f,.116f,monk?robe:team,28,true);
                b.Oval(pelvis,Id(pelvis),new Vector3(.055f,hem*.42f,.139f),new Vector3(.044f,-hem*.43f,.025f),cloth*.92f,18,14);
            }

            foreach(var arm in new[]{leftArm,rightArm})
            {
                Transform fore=arm==leftArm?leftFore:rightFore;
                b.Limb(arm,Id(arm),Id(fore),.28f,
                    new[]{.06f,0f,-.09f,-.19f,-.25f,-.28f,-.31f,-.39f,-.48f,-.55f},
                    new[]{.028f,.059f,.063f,.052f,.039f,.038f,.040f,.047f,.035f,.025f},skin,24);
                if(monk&&arm==leftArm)b.Oval(arm,Id(arm),new Vector3(0,-.07f,0),new Vector3(.087f,.13f,.088f),robe,24,16);
                if(female)b.Oval(P(arm),Id(arm),new Vector3(0,-.04f,0),new Vector3(.068f,.092f,.069f),team,12,8);
            }
            foreach(var fore in new[]{leftFore,rightFore})
            {

                b.Oval(P(fore),Id(fore),new Vector3(0,-.276f,.014f),new Vector3(.041f,.060f,.029f),skin,16,10);
                b.Oval(P(fore),Id(fore),new Vector3(.037f,-.252f,.034f),new Vector3(.014f,.039f,.017f),skin,12,8);
                for(int finger=0;finger<4;finger++)
                    b.Oval(fore,Id(fore),new Vector3(-.027f+finger*.017f,-.320f+(finger==3?.012f:0),.019f),new Vector3(.009f,.032f,.012f),skin,10,7);
            }
            foreach(var leg in new[]{leftLeg,rightLeg})
            {
                Transform shin=leg==leftLeg?leftShin:rightShin;
                b.Limb(leg,Id(leg),Id(shin),.445f,
                    new[]{.045f,0f,-.10f,-.23f,-.36f,-.41f,-.445f,-.48f,-.57f,-.69f,-.80f,-.845f},
                    new[]{.048f,.081f,.083f,.070f,.052f,.048f,.047f,.047f,.063f,.049f,.027f,.026f},skin,26);
            }
            foreach(var foot in new[]{leftFoot,rightFoot})
            {
                b.Oval(foot,Id(foot),new Vector3(0,.013f,.045f),new Vector3(.058f,.049f,.103f),skin,24,16);
                for(int toe=0;toe<5;toe++)
                    b.Oval(foot,Id(foot),new Vector3((toe-2)*.021f,-.004f,.126f-toe*.007f),new Vector3(.013f,.021f,.038f-toe*.003f),skin,12,8);
            }
            Mesh mesh=b.Finish(playerAvatar?"CEYLON Player":"CEYLON articulated "+role);owned.Add(mesh);
            var renderer=visual.gameObject.AddComponent<SkinnedMeshRenderer>();bodyRenderer=renderer;
                renderer.sharedMesh=mesh;renderer.sharedMaterial=material;renderer.bones=bones.ToArray();renderer.rootBone=pelvis;
            renderer.localBounds=new Bounds(Vector3.up*.9f,new Vector3(2.4f,2.7f,2.4f));
            renderer.updateWhenOffscreen=playerAvatar;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            old.enabled=false;
            if(!playerAvatar&&identity!=null)BuildEquipment();
            last=transform.position;lastPose=new Quaternion[bones.Count];
            avatarController=playerAvatar?GetComponent<CharacterController>():null;
            var foundation=GetComponentInParent<FreeKingdomWorldFoundation>();
            footPlacement=new FootPlacement(transform,foundation!=null?foundation.WorldTerrain:Terrain.activeTerrain);
            idleTime=id*.731f;
            walkCycle=(id%7)/7f;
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
                s.Axe(t,y,iron);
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
                s.Hoe(t,y,iron);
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
            if(identity.Profession==FreeKingdomProfession.BuddhistMonk)return;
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
            if(identity.Profession==FreeKingdomProfession.Woodcutter)
            {
                logs=Joint(spine,"Three visible carried logs",new Vector3(0,-.04f,.34f)).gameObject;
                var mesh=FreeKingdomTimberMesh.CreatePile(true);owned.Add(mesh);
                logs.AddComponent<MeshFilter>().sharedMesh=mesh;
                logs.AddComponent<MeshRenderer>().sharedMaterial=material;logs.SetActive(false);
            }
        }
        private static void Active(GameObject obj,bool value)
        {
            if(obj!=null&&obj.activeSelf!=value)obj.SetActive(value);
        }
        private static float Smooth(float t)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(t));

        internal void SetSwimming(bool value,float strength){swimming=value;swimStrength=strength;}
        private void SwimPose(float dt)
        {
            swimPhase+=dt*Mathf.Lerp(2.4f,5.7f,swimStrength);
            float k=1-Mathf.Exp(-12*dt),s=Mathf.Sin(swimPhase);
            visual.localRotation=Quaternion.Slerp(visual.localRotation,Quaternion.Euler(79,0,0),k);
            visual.localPosition=Vector3.Lerp(visual.localPosition,new Vector3(0,.48f,-.83f),k);
            pelvis.localPosition=new Vector3(0,.91f,0);pelvis.localRotation=Quaternion.identity;
            spine.localRotation=Quaternion.Euler(0,0,s*9*swimStrength);
            head.localRotation=Quaternion.Euler(-18,0,0);
            leftArm.localRotation=Quaternion.Euler(-90+s*64,0,22);
            rightArm.localRotation=Quaternion.Euler(-90-s*64,0,-22);
            leftFore.localRotation=Quaternion.Euler(-32-Mathf.Max(0,s)*38,0,0);
            rightFore.localRotation=Quaternion.Euler(-32-Mathf.Max(0,-s)*38,0,0);
            leftLeg.localRotation=Quaternion.Euler(s*16,0,0);rightLeg.localRotation=Quaternion.Euler(-s*16,0,0);
            leftShin.localRotation=Quaternion.Euler(Mathf.Max(0,s)*24,0,0);rightShin.localRotation=Quaternion.Euler(Mathf.Max(0,-s)*24,0,0);
            leftFoot.localRotation=rightFoot.localRotation=Quaternion.Euler(-18,0,0);
            clothHem.localRotation=Quaternion.Euler(s*9,0,0);footPlacement.Reset();
        }
        private void LateUpdate()
        {
            if(visual==null||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return;
            float dt=Time.deltaTime;if(dt<=0)return;
            if(playerAvatar&&swimming){last=transform.position;SwimPose(dt);return;}
            if(playerAvatar)
            {
                float upright=1-Mathf.Exp(-15*dt);
                visual.localRotation=Quaternion.Slerp(visual.localRotation,Quaternion.identity,upright);
                visual.localPosition=Vector3.Lerp(visual.localPosition,Vector3.zero,upright);
            }
            Vector3 delta=transform.position-last;delta.y=0;last=transform.position;
            float speed=delta.magnitude/dt;
            if(delta.sqrMagnitude>4){footPlacement.Reset();speed=0;}
            if(!playerAvatar&&identity==null)return;
            if(!playerAvatar&&bodyRenderer!=null&&!bodyRenderer.isVisible)
            {footPlacement.Reset();lodTime=0;return;}
            if(animationCamera==null)animationCamera=Camera.main;
            float distance=animationCamera!=null?(animationCamera.transform.position-transform.position).sqrMagnitude:0;
            bool close=distance<42*42||playerAvatar;
            float locomotion=1-Mathf.Exp(-12*dt);
            gait=Mathf.Lerp(gait,Mathf.Clamp01(speed/.9f),locomotion);
            walking=speed>.09f;
            if(walking&&delta.sqrMagnitude>.000001f)
                moveDirection=Vector3.Lerp(moveDirection,delta.normalized,locomotion);
            else moveDirection=Vector3.Lerp(moveDirection,Vector3.zero,locomotion);
            bool monk=!playerAvatar&&identity.Profession==FreeKingdomProfession.BuddhistMonk;
            bool farmer=!playerAvatar&&identity.Profession==FreeKingdomProfession.Farmer;
            float run=Mathf.InverseLerp(2.6f,5.8f,speed);
            // Distance-driven gait; no rapid cycling while waiting at a tree or building.
            float stride=(monk?.93f:Mathf.Lerp(1.16f,1.70f,run))*strideVariation;
            if(walking)walkCycle=Mathf.Repeat(walkCycle+Mathf.Min(delta.magnitude/stride,dt*2.7f),1);
            idleTime+=dt;
            lodTime+=dt;
            if(!close&&lodTime<.052f)return;
            float poseDt=Mathf.Min(lodTime,.12f);lodTime=0;
            for(int i=0;i<bones.Count;i++)lastPose[i]=bones[i].localRotation;
            Vector3 oldPelvis=pelvis.localPosition;
            Vector3 localMove=transform.InverseTransformDirection(moveDirection);
            if(!playerAvatar)
            {
                if(gatherer==null)gatherer=GetComponent<FreeKingdomGatherer>();
                if(builder==null&&identity.Profession==FreeKingdomProfession.Builder)builder=GetComponent<FreeKingdomBuilder>();
                clock-=poseDt;
                if(clock<=0)
                {
                    clock=.08f;
                    working=(gatherer!=null&&gatherer.Working)||(builder!=null&&builder.Working);
                    carrying=gatherer!=null&&gatherer.Carrying;
                    riceStage=gatherer!=null?gatherer.RiceStage:FreeKingdomRiceStage.Fallow;
                }
            }
            bool falling=gatherer!=null&&gatherer.Target!=null&&gatherer.Target.TreeFalling;
            bool chopping=gatherer!=null&&gatherer.Chopping&&!falling;
            bool picking=gatherer!=null&&gatherer.PickingLogs;
            bool timber=gatherer!=null&&gatherer.CarryingWood;
            bool plough=farmer&&working&&riceStage==FreeKingdomRiceStage.Ploughing&&!carrying;
            bool harvest=farmer&&working&&riceStage==FreeKingdomRiceStage.Ripe&&!carrying;
            bool sow=farmer&&working&&riceStage==FreeKingdomRiceStage.Sowing&&!carrying;
            bool task=working&&!falling&&!walking&&!carrying;
            bool airborne=avatarController!=null&&!avatarController.isGrounded;
            int nextAction=timber?1:picking?2:chopping?3:falling?4:plough?5:harvest?6:sow?7:carrying?8:task?9:monk?10:0;
            if(nextAction!=action){action=nextAction;actionTime=0;}
            actionTime+=poseDt;
            float cycle=walkCycle*2*Mathf.PI,wave=Mathf.Sin(cycle),opp=-wave;
            float swing=(monk?14f:Mathf.Lerp(31f,42f,run))*gait;
            float breathe=Mathf.Sin(idleTime*2.0f*idleVariation);
            float height=.905f-.025f*gait-.012f*run;
            pelvis.localPosition=new Vector3(0,height+Mathf.Abs(wave)*.012f*gait+breathe*.004f,0);
            pelvis.localRotation=Quaternion.Euler(0,wave*3*gait,-wave*2*gait);
            spine.localRotation=Quaternion.Euler(gait*Mathf.Lerp(4,12,run),-wave*5*gait,wave*2*gait+breathe*.7f);
            float idleLook=Mathf.Sin(idleTime*.61f)*8f*(1-gait);
            head.localRotation=Quaternion.Euler(-gait*3+breathe*(1-gait)*1.5f,idleLook,0);
            leftLeg.localRotation=Quaternion.Euler(wave*swing*localMove.z,0,wave*swing*.55f*localMove.x);
            rightLeg.localRotation=Quaternion.Euler(opp*swing*localMove.z,0,opp*swing*.55f*localMove.x);
            leftShin.localRotation=Quaternion.Euler(Mathf.Max(0,-wave)*swing,0,0);
            rightShin.localRotation=Quaternion.Euler(Mathf.Max(0,wave)*swing,0,0);
            leftFoot.localRotation=rightFoot.localRotation=Quaternion.identity;
            float armSwing=Mathf.Lerp(.75f,.92f,run);
            leftArm.localRotation=Quaternion.Euler(-wave*swing*armSwing,breathe,9);
            rightArm.localRotation=Quaternion.Euler(wave*swing*armSwing,-breathe,-9);
            leftFore.localRotation=rightFore.localRotation=Quaternion.Euler(-13f-run*45f,0,0);
            clothHem.localRotation=Quaternion.Euler(-wave*gait*(monk?5f:9f),wave*3*gait,wave*3*gait);
            float pose=Mathf.Repeat(actionTime,1f),pulse=Mathf.Sin(actionTime*5f);
            if(action==1)
            {
                spine.localRotation=Quaternion.Euler(7,wave*2*gait,0);
                leftArm.localRotation=Quaternion.Euler(-34,0,-6);rightArm.localRotation=Quaternion.Euler(-34,0,6);
                leftFore.localRotation=rightFore.localRotation=Quaternion.Euler(-75,0,0);
            }
            else if(action==2)
            {
                float bend=Smooth(actionTime/.43f);
                pelvis.localPosition+=Vector3.down*.24f*bend;
                spine.localRotation=Quaternion.Euler(51*bend,0,0);
                leftLeg.localRotation=rightLeg.localRotation=Quaternion.Euler(-31*bend,0,0);
                leftShin.localRotation=rightShin.localRotation=Quaternion.Euler(61*bend,0,0);
                leftArm.localRotation=Quaternion.Euler(-16,0,7);rightArm.localRotation=Quaternion.Euler(-16,0,-7);
                leftFore.localRotation=rightFore.localRotation=Quaternion.Euler(-26,0,0);
                head.localRotation=Quaternion.Euler(18,0,0);
            }
            else if(action==3)
            {
                // Slow wind-up, quick strike, brief follow-through and recovery.
                float strike=pose<.40f?Mathf.Lerp(.6f,0,Smooth(pose/.40f)):
                    pose<.61f?Smooth((pose-.40f)/.21f):Mathf.Lerp(1,.6f,Smooth((pose-.61f)/.39f));
                pelvis.localRotation=Quaternion.Euler(0,Mathf.Lerp(-17,14,strike),0);
                spine.localRotation=Quaternion.Euler(5+21*strike,-39+76*strike,0);
                rightArm.localRotation=Quaternion.Euler(-118+71*strike,-16,-17);
                rightFore.localRotation=Quaternion.Euler(-55+34*strike,0,0);
                leftArm.localRotation=Quaternion.Euler(-68+26*strike,0,10);
                leftFore.localRotation=Quaternion.Euler(-59,0,0);
                head.localRotation=Quaternion.Euler(3,-Mathf.Lerp(-17,14,strike),0);
            }
            else if(action==4)
            {
                spine.localRotation=Quaternion.Euler(-5,0,0);
                head.localRotation=Quaternion.Euler(-18,0,0);
                rightArm.localRotation=Quaternion.Euler(-18,0,-16);
                rightFore.localRotation=Quaternion.Euler(-65,0,0);
            }
            else if(action==5)
            {
                pelvis.localPosition+=Vector3.down*.075f;
                spine.localRotation=Quaternion.Euler(28+pulse*8,0,0);
                leftArm.localRotation=Quaternion.Euler(-46-pulse*13,0,12);
                rightArm.localRotation=Quaternion.Euler(-78-pulse*29,0,-13);
                leftFore.localRotation=Quaternion.Euler(-40,0,0);
                rightFore.localRotation=Quaternion.Euler(-40-pulse*21,0,0);
                head.localRotation=Quaternion.Euler(11,0,0);
            }
            else if(action==6||action==7)
            {
                bool reaping=action==6;
                pelvis.localPosition+=Vector3.down*(reaping?.13f:.055f);
                spine.localRotation=Quaternion.Euler(reaping?41+pulse*5:15, pulse*(reaping?13:17),0);
                rightArm.localRotation=Quaternion.Euler(reaping?-45:-67,18+pulse*27,-12);
                rightFore.localRotation=Quaternion.Euler(reaping?-38-pulse*20:-40-pulse*21,0,0);
                leftArm.localRotation=Quaternion.Euler(-27,0,10);
                leftFore.localRotation=Quaternion.Euler(reaping?-26:-76,0,0);
                head.localRotation=Quaternion.Euler(10,0,0);
            }
            else if(action==8)
            {
                leftArm.localRotation=Quaternion.Euler(-32,0,10);
                leftFore.localRotation=Quaternion.Euler(-70,0,0);
            }
            else if(action==9)
            {
                bool gather=identity.Profession==FreeKingdomProfession.FruitGatherer;
                bool fish=identity.Profession==FreeKingdomProfession.Fisherman;
                spine.localRotation=Quaternion.Euler(gather?8:fish?5:14+pulse*9,0,0);
                rightArm.localRotation=Quaternion.Euler(gather?-85-pulse*18:fish?-40-pulse*9:-65-pulse*42,0,-11);
                leftArm.localRotation=Quaternion.Euler(gather?-35:-48,0,9);
                rightFore.localRotation=Quaternion.Euler(-42-pulse*20,0,0);
                leftFore.localRotation=Quaternion.Euler(-48,0,0);
            }
            else if(action==10)
            {
                // Restrained monastic walking posture; no tools or work poses.
                spine.localRotation=Quaternion.Euler(3,0,0);
                leftArm.localRotation=Quaternion.Euler(-21,0,-8);
                rightArm.localRotation=Quaternion.Euler(-21,0,8);
                leftFore.localRotation=Quaternion.Euler(-68,0,-12);
                rightFore.localRotation=Quaternion.Euler(-68,0,12);
            }
            else if(shoulderTool!=null)
            {
                rightArm.localRotation=Quaternion.Euler(-22,0,-16);
                rightFore.localRotation=Quaternion.Euler(-95,0,0);
            }
            if(airborne)
            {
                leftLeg.localRotation=Quaternion.Euler(-18,0,0);
                rightLeg.localRotation=Quaternion.Euler(12,0,0);
                leftShin.localRotation=Quaternion.Euler(31,0,0);
                rightShin.localRotation=Quaternion.Euler(19,0,0);
                pelvis.localPosition=new Vector3(0,.91f,0);
            }
            bool harvestTool=action==6,sowBasket=action==7;
            Active(logs,timber);
            Active(handTool,(action==3||action==5||action==9)&&!playerAvatar);
            Active(shoulderTool,action==0||action==4);
            Active(sickle,harvestTool);Active(beltSickle,!harvestTool);
            Active(basket,!playerAvatar&&((carrying&&!timber)||identity.Profession==FreeKingdomProfession.FruitGatherer||sowBasket));
            float blend=1-Mathf.Exp(-18f*poseDt);
            for(int i=0;i<bones.Count;i++)bones[i].localRotation=Quaternion.Slerp(lastPose[i],bones[i].localRotation,blend);
            pelvis.localPosition=Vector3.Lerp(oldPelvis,pelvis.localPosition,blend);
            // Left hand follows the actual handle during two-handed axe and hoe poses.
            if(close&&handTool!=null&&handTool.activeSelf&&(action==3||action==5))
                GripHandle(leftArm,leftFore,handTool.transform.TransformPoint(new Vector3(0,.15f,0)),Smooth(actionTime/.24f));
            float blinkPeriod=4.1f+(identity!=null?identity.UnitId%5*.32f:.31f);
            float blink=Mathf.Abs(Mathf.Repeat(idleTime,blinkPeriod)-blinkPeriod*.8f);
            float eyeOpen=Mathf.Lerp(.09f,1,Smooth(blink/.105f));
            leftEye.localScale=rightEye.localScale=new Vector3(1,eyeOpen,1);
            if(close&&!airborne)
                footPlacement.Apply(leftLeg,leftShin,leftFoot,rightLeg,rightShin,rightFoot,walkCycle,gait,
                    moveDirection,walking,monk,run,poseDt);
            else footPlacement.Reset();
        }

        private void GripHandle(Transform upper,Transform fore,Vector3 target,float weight)
        {
            Vector3 d=target-upper.position;
            if(d.sqrMagnitude<.001f)return;
            float a=Vector3.Distance(upper.position,fore.position),b=.276f;
            float len=Mathf.Clamp(d.magnitude,.09f,a+b-.015f);
            Vector3 dir=d.normalized;
            Vector3 pole=Vector3.ProjectOnPlane(-transform.right-transform.up*.55f,dir).normalized;
            if(pole.sqrMagnitude<.1f)return;
            float adjacent=(a*a-b*b+len*len)/(2*len);
            Vector3 elbow=upper.position+dir*adjacent+pole*Mathf.Sqrt(Mathf.Max(0,a*a-adjacent*adjacent));
            Vector3 wrist=upper.position+dir*len;
            Quaternion upperGoal=Quaternion.FromToRotation(upper.TransformDirection(Vector3.down),(elbow-upper.position).normalized)*upper.rotation;
            upper.rotation=Quaternion.Slerp(upper.rotation,upperGoal,weight);
            Quaternion lowerGoal=Quaternion.FromToRotation(fore.TransformDirection(Vector3.down),(wrist-fore.position).normalized)*fore.rotation;
            fore.rotation=Quaternion.Slerp(fore.rotation,lowerGoal,weight);
        }

        // Presentation-only ground contacts: never changes navigation or the actor's collider.
        private sealed class FootPlacement
        {
            private sealed class Contact { public bool valid,stance; public Vector3 anchor,release; }
            private readonly Transform actor;
            private readonly Terrain terrain;
            private readonly RaycastHit[] hits=new RaycastHit[12];
            private readonly Contact left=new Contact(),right=new Contact();
            internal FootPlacement(Transform owner,Terrain ground){actor=owner;terrain=ground;}
            internal void Reset(){left.valid=right.valid=false;}
            private Vector3 Ground(Vector3 point,out Vector3 normal)
            {
                normal=Vector3.up;
                float y=actor.position.y;
                if(terrain!=null)
                {
                    Vector3 origin=terrain.transform.position,size=terrain.terrainData.size;
                    float u=(point.x-origin.x)/size.x,v=(point.z-origin.z)/size.z;
                    if(u>=0&&u<=1&&v>=0&&v<=1)
                    {
                        y=terrain.SampleHeight(point)+origin.y;
                        normal=terrain.terrainData.GetInterpolatedNormal(u,v);
                    }
                }
                // Only the terrain and actual exploration meshes, never selection boxes or actors.
                float top=actor.position.y+.48f;
                int count=Physics.RaycastNonAlloc(new Vector3(point.x,top,point.z),Vector3.down,hits,1.12f,
                    ~0,QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++)
                {
                    RaycastHit hit=hits[i];
                    if(!(hit.collider is TerrainCollider)&&!(hit.collider is MeshCollider))continue;
                    if(hit.normal.y<.5f||hit.point.y<actor.position.y-.52f||hit.point.y>actor.position.y+.34f)continue;
                    if(hit.point.y>=y-.015f){y=hit.point.y;normal=hit.normal;}
                }
                point.y=y+.045f;return point;
            }
            private void Leg(Contact c,Transform thigh,Transform shin,Transform foot,float phase,float gait,
                Vector3 direction,bool walking,bool monk,float run,float dt,float side)
            {
                Vector3 center=actor.position+actor.right*(side*.112f)+actor.forward*.025f;
                float reach=monk?.19f:Mathf.Lerp(.26f,.34f,run);
                bool stance=!walking||phase<.56f;
                Vector3 desired=center+direction*reach;
                if(!c.valid)
                {
                    c.valid=true;c.stance=stance;
                    c.anchor=center+direction*(stance?Mathf.Lerp(reach,-reach,phase/.56f):-reach);
                    c.release=c.anchor;
                }
                if(stance&&!c.stance)c.anchor=desired;
                if(!stance&&c.stance)c.release=c.anchor;
                c.stance=stance;
                if(!walking)c.anchor=Vector3.Lerp(c.anchor,center,1-Mathf.Exp(-14f*dt));
                Vector3 target;
                if(stance)
                {
                    target=c.anchor;Vector3 offset=target-center;offset.y=0;
                    if(offset.magnitude>reach+.07f)
                    {
                        c.anchor=center+offset.normalized*(reach+.07f);target=c.anchor;
                    }
                }
                else
                {
                    float t=Mathf.InverseLerp(.56f,1,phase);
                    target=Vector3.Lerp(c.release,desired,Smooth(t));
                    c.anchor=target;
                }
                target=Ground(target,out Vector3 normal);
                if(!stance)target.y+=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.56f,1,phase))*(monk?.075f:.12f+run*.07f)*gait;
                Solve(thigh,shin,foot,target,normal,actor.forward);
            }
            private static void Solve(Transform thigh,Transform shin,Transform foot,Vector3 target,Vector3 normal,Vector3 facing)
            {
                Vector3 delta=target-thigh.position;
                float upper=Vector3.Distance(thigh.position,shin.position),lower=Vector3.Distance(shin.position,foot.position);
                if(delta.sqrMagnitude<.00001f||upper<.01f||lower<.01f)return;
                float dist=Mathf.Clamp(delta.magnitude,Mathf.Abs(upper-lower)+.015f,upper+lower-.012f);
                Vector3 along=delta.normalized,pole=Vector3.ProjectOnPlane(facing,along).normalized;
                if(pole.sqrMagnitude<.1f)pole=Vector3.ProjectOnPlane(Vector3.up,along).normalized;
                if(pole.sqrMagnitude<.1f)return;
                float adjacent=(upper*upper-lower*lower+dist*dist)/(2*dist);
                float rise=Mathf.Sqrt(Mathf.Max(0,upper*upper-adjacent*adjacent));
                Vector3 knee=thigh.position+along*adjacent+pole*rise;
                Vector3 ankle=thigh.position+along*dist;
                thigh.rotation=Quaternion.FromToRotation(thigh.TransformDirection(Vector3.down),(knee-thigh.position).normalized)*thigh.rotation;
                shin.rotation=Quaternion.FromToRotation(shin.TransformDirection(Vector3.down),(ankle-shin.position).normalized)*shin.rotation;
                Vector3 forward=Vector3.ProjectOnPlane(facing,normal);
                if(forward.sqrMagnitude>.001f)foot.rotation=Quaternion.LookRotation(forward,normal);
            }
            internal void Apply(Transform lt,Transform ls,Transform lf,Transform rt,Transform rs,Transform rf,
                float phase,float gait,Vector3 direction,bool walking,bool monk,float run,float dt)
            {
                Leg(left,lt,ls,lf,phase,gait,direction,walking,monk,run,dt,-1);
                Leg(right,rt,rs,rf,Mathf.Repeat(phase+.5f,1),gait,direction,walking,monk,run,dt,1);
            }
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
            private void Vertex(Transform at,int bone,Vector3 v,Color c,int secondary=-1,float amount=0)
            {
                vertices.Add(root.InverseTransformPoint(at.TransformPoint(v)));
                colors.Add(c);
                if(rig!=null)
                {
                    amount=secondary<0?0:Mathf.Clamp01(amount);
                    // Unity expects non-increasing weights.
                    if(amount>.5f)weights.Add(new BoneWeight{boneIndex0=secondary,weight0=amount,boneIndex1=bone,weight1=1-amount});
                    else weights.Add(new BoneWeight{boneIndex0=bone,weight0=1-amount,boneIndex1=secondary<0?bone:secondary,weight1=amount});
                }
            }
            private void Quad(int a,int b,int c,int d)
            {triangles.Add(a);triangles.Add(b);triangles.Add(c);triangles.Add(a);triangles.Add(c);triangles.Add(d);}
            public void Headwrap(Transform at,int bone,Color color)
            {
                const int sides=48,rows=14;int start=vertices.Count;
                for(int j=0;j<=rows;j++)for(int i=0;i<sides;i++)
                {
                    float a=i*2*Mathf.PI/sides,t=j/(float)rows;
                    float fold=.0025f*Mathf.Sin(t*32+a*2);
                    float y=.158f+t*.073f+.013f*Mathf.Cos(a);
                    float x=.112f+fold-.003f*t,z=.104f+fold-.004f*t;
                    Vertex(at,bone,new Vector3(Mathf.Cos(a)*x,y,Mathf.Sin(a)*z),color*(.94f+.06f*Mathf.Sin(t*32+a*2)));
                }
                for(int j=0;j<rows;j++)for(int i=0;i<sides;i++){int a=start+j*sides+i,b=start+j*sides+(i+1)%sides;Quad(a,a+sides,b+sides,b);}
            }
            public void Robe(Transform at,int bone,Color color)
            {
                const int sides=48,rows=20;int start=vertices.Count;
                for(int j=0;j<=rows;j++)for(int i=0;i<sides;i++)
                {
                    float a=i*Mathf.PI*2/sides,t=j/(float)rows;
                    float shoulder=(1-Mathf.Cos(a))*.5f;
                    float y=Mathf.Lerp(-.018f,.17f+.245f*shoulder,t);
                    float width=Mathf.Lerp(.162f,.211f,Mathf.Sin(t*Mathf.PI*.7f));
                    if(t>.85f&&shoulder>.75f)width*=1-.33f*Mathf.InverseLerp(.85f,1,t);
                    float depth=.125f+.011f*Mathf.Sin(t*Mathf.PI);
                    float phase=a*8+y*35,fold=.006f*Mathf.Sin(phase);
                    Vertex(at,bone,new Vector3(Mathf.Cos(a)*(width+fold),y,Mathf.Sin(a)*(depth+fold)),color*(.91f+.09f*Mathf.Cos(phase)));
                }
                for(int j=0;j<rows;j++)for(int i=0;i<sides;i++){int a=start+j*sides+i,b=start+j*sides+(i+1)%sides;Quad(a,a+sides,b+sides,b);}
            }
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
            public void Hoe(Transform at,float y,Color steel)
            {
                int start=vertices.Count;
                Vector2[] points={new Vector2(-.063f,-.02f),new Vector2(.065f,-.02f),new Vector2(.112f,-.18f),new Vector2(-.105f,-.18f)};
                for(int side=0;side<2;side++)foreach(var q in points)
                    Vertex(at,-1,new Vector3(q.x,y+q.y,(side==0?-1:1)*(q.y<-.15f?.006f:.021f)+Mathf.Abs(q.y)*.44f),steel);
                Quad(start,start+1,start+2,start+3);Quad(start+7,start+6,start+5,start+4);
                for(int j=0;j<4;j++){int n=(j+1)%4;Quad(start+j,start+j+4,start+n+4,start+n);}
            }
            public void Axe(Transform at,float y,Color steel)
            {
                int start=vertices.Count;
                Vector2[] outline={new Vector2(-.034f,-.04f),new Vector2(.045f,-.055f),new Vector2(.17f,-.105f),new Vector2(.195f,.10f),new Vector2(.055f,.067f),new Vector2(-.035f,.04f)};
                for(int side=0;side<2;side++)foreach(var q in outline)
                    Vertex(at,-1,new Vector3(q.x,y+q.y,(side==0?-1:1)*(q.x>.16f?.004f:.022f)),steel);
                for(int i=1;i<outline.Length-1;i++){triangles.AddRange(new[]{start,start+i+1,start+i,start+6,start+6+i,start+6+i+1});}
                for(int i=0;i<6;i++){int n=(i+1)%6;Quad(start+i,start+n,start+n+6,start+i+6);}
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
            // Continuous surface across elbow or knee instead of disconnected oval segments.
            public void Limb(Transform at,int upper,int lower,float joint,float[] heights,float[] radii,Color color,int sides)
            {
                int start=vertices.Count;
                for(int j=0;j<heights.Length;j++)
                {
                    float y=heights[j],radius=radii[j];
                    float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-joint+.075f,-joint-.075f,y));
                    for(int i=0;i<sides;i++)
                    {
                        float a=i*2*Mathf.PI/sides;
                        Vertex(at,upper,new Vector3(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius*.94f),
                            color*(.97f+.03f*Mathf.Cos(a)),lower,blend);
                    }
                }
                for(int j=0;j<heights.Length-1;j++)
                    for(int i=0;i<sides;i++)
                    {
                        int a=start+j*sides+i,b=start+j*sides+(i+1)%sides;
                        Quad(a,b,b+sides,a+sides);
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
                        Color tone=color*(.97f+.025f*Mathf.Sin(a*3+pi*2)+.012f*Mathf.Cos(a*7-pi*5));tone.a=1;
                        Vertex(at,bone,center+Vector3.Scale(new Vector3(rad*Mathf.Cos(a),y,rad*Mathf.Sin(a)),scale),tone);
                    }
                }
                for(int j=0;j<rows;j++)for(int i=0;i<sides;i++)
                {
                    int a=start+j*sides+i,b=start+j*sides+(i+1)%sides;
                    Quad(a,b,b+sides,a+sides);
                }
            }
            public void Ring(Transform at,int bone,Vector3 bottom,float height,float botX,float botZ,float topX,float topZ,Color color,int sides,bool folds=false,int hemBone=-1,bool hemOnly=false)
            {
                int start=vertices.Count;
                int rows=folds?12:3;
                for(int j=0;j<=rows;j++)
                for(int i=0;i<sides;i++)
                {
                    float a=i*2*Mathf.PI/sides,progress=j/(float)rows;
                    float fold=folds?1+.035f*Mathf.Sin(a*10+progress*3)+.017f*Mathf.Sin(a*17-progress*5):1f;
                    var v=bottom+new Vector3(Mathf.Cos(a)*Mathf.Lerp(botX,topX,progress)*fold,
                        height*progress,Mathf.Sin(a)*Mathf.Lerp(botZ,topZ,progress)*fold);
                    Color tint=color*(folds?(.92f+.08f*Mathf.Cos(a*10)):1f);tint.a=1;
                    Vertex(at,bone,v,tint,hemBone,hemOnly?1:Mathf.SmoothStep(1,0,progress));
                }
                for(int j=0;j<rows;j++)for(int i=0;i<sides;i++)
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
