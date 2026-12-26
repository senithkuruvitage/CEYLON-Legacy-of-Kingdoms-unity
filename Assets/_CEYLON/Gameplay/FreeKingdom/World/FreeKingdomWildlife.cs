using System;
using System.Collections.Generic;
using Ceylon.Core;
using UnityEngine;
using UnityEngine.Rendering;
using Kind= Ceylon.Gameplay.FreeKingdom.FreeKingdomFaunaMeshes.Kind;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Visual-only wildlife, maintained in a bounded area around the active view.
    internal sealed class FreeKingdomWildlife : MonoBehaviour
    {
        private sealed class Actor
        {
            internal Kind Kind; internal Vector3 Pos,Target; internal float Yaw,Scale,Phase,Timer,Speed; internal float CurrentSpeed; internal bool Moving, IsCalf; internal Actor Companion; internal GameObject Visual;
        }
        private GameObject elephantModel, calfModel; private Material tuskerMaterial, calfMaterial;
        private Terrain terrain; private FreeKingdomWaterSystem water; private Camera view;
        private FreeKingdomRTSCamera rts; private FreeKingdomPlayerView player; private FreeKingdomGroundPaths paths;
        private Vector3 home,anchor; private float refresh; private Material material; private Mesh fan;
        private readonly Mesh[] body=new Mesh[9],limb=new Mesh[7];
        private readonly List<Matrix4x4>[] bodies=new List<Matrix4x4>[9],limbs=new List<Matrix4x4>[7];
        private readonly List<Matrix4x4> fans=new List<Matrix4x4>(8);
        private readonly List<Actor> land=new List<Actor>(),fish=new List<Actor>(),birds=new List<Actor>(),bed=new List<Actor>();
        private readonly System.Random rng=new System.Random(18497);
        private float R(float min,float max)=>Mathf.Lerp(min,max,(float)rng.NextDouble());
        private Vector3 Offset(float min,float max){float a=R(0,Mathf.PI*2);return new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*R(min,max);}
        private int Quality=>SettingsManager.Instance==null?0:(int)SettingsManager.Instance.Settings.graphicsPreset;
        internal void Initialize(Terrain ground,FreeKingdomWaterSystem wet,Camera camera,FreeKingdomRTSCamera controller,
            FreeKingdomPlayerView avatar,FreeKingdomGroundPaths navigation,Vector3 settlement)
        {
            elephantModel=Resources.Load<GameObject>("FreeKingdom/Wildlife/Adult_Male_Tusker");
            calfModel=Resources.Load<GameObject>("FreeKingdom/Wildlife/Elephant_Calf");
            terrain=ground;water=wet;view=camera;rts=controller;player=avatar;paths=navigation;home=settlement;
            Shader shader=Resources.Load<Shader>("FreeKingdom/Wildlife/Fauna");
            if(!SystemInfo.supportsInstancing||shader==null||!shader.isSupported){enabled=false;return;}
            material=new Material(shader){name="CEYLON wildlife",enableInstancing=true};
            for(int i=0;i<body.Length;i++){body[i]=FreeKingdomFaunaMeshes.Body((Kind)i);bodies[i]=new List<Matrix4x4>(80);}
            for(int i=0;i<limb.Length;i++){limb[i]=FreeKingdomFaunaMeshes.Limb((Kind)i);limbs[i]=new List<Matrix4x4>(80);}
            fan=FreeKingdomFaunaMeshes.Fan();anchor=new Vector3(float.MaxValue,0,float.MaxValue);
        }
        private float Ground(Vector3 p)=>terrain.SampleHeight(p)+terrain.transform.position.y;
        private bool Dry(Vector3 p)
        {
            if(!paths.InsideWorld(p)||!paths.Walkable(p))return false;
            Vector3 local=p-terrain.transform.position,s=terrain.terrainData.size;
            return terrain.terrainData.GetSteepness(local.x/s.x,local.z/s.z)<26;
        }
        private Actor Make(Kind k,Vector3 p,float scale,float speed)=>new Actor
            {Kind=k,Pos=p,Target=p,Yaw=R(0,360),Scale=scale,Phase=R(0,6.28f),Timer=R(.3f,2.6f),Speed=speed};
        private void Populate(Vector3 focus)
        {
            anchor=focus;
            land.RemoveAll(a=>{if((a.Pos-focus).sqrMagnitude<=210*210)return false; if(a.Visual!=null)Destroy(a.Visual); return true;});
            birds.RemoveAll(a=>(a.Pos-focus).sqrMagnitude>210*210);
            fish.RemoveAll(a=>(a.Pos-focus).sqrMagnitude>110*110);
            bed.RemoveAll(a=>(a.Pos-focus).sqrMagnitude>110*110);
            int landLimit=Quality==0?8:12,birdLimit=Quality==0?5:10;
            bool nearby=water.NearestWater(focus,out Vector3 wet)&&(new Vector2(wet.x-focus.x,wet.z-focus.z)).sqrMagnitude<150*150;
            for(int i=0;i<80&&land.Count<landLimit;i++)
            {
                var k=(Kind)(i%5);bool croc=k==Kind.Crocodile;
                if(k==Kind.Elephant&&elephantModel!=null&&land.Exists(a=>a.Kind==Kind.Elephant&&!a.IsCalf))continue;
                Vector3 p=croc&&nearby?wet+Offset(5,23):focus+Offset(22,120);
                float level=0,depth=0;bool floating=croc&&nearby&&water.TrySample(p,out level,out depth,out _)&&depth>.42f;
                if(croc&&!nearby)continue;
                if((p-home).sqrMagnitude<42*42||(!floating&&!Dry(p)))continue;
                if(floating){water.TrySample(p,out level,out _,out _);p.y=level-.25f;}else p.y=Ground(p);
                land.Add(Make(k,p,k==Kind.Elephant?R(.72f,1.05f):R(.8f,1.2f),k==Kind.Elephant?.85f:k==Kind.Crocodile?.75f:1.55f));
            }
            if(calfModel!=null&&!land.Exists(a=>a.IsCalf))
            {
                var adult=land.Find(a=>a.Kind==Kind.Elephant&&!a.IsCalf);
                if(adult!=null)for(int i=0;i<24;i++)
                {
                    Vector3 p=adult.Pos+Offset(3,6);if(!Dry(p))continue;
                    p.y=Ground(p);var calf=Make(Kind.Elephant,p,1f,1.25f);
                    calf.IsCalf=true;calf.Companion=adult;land.Add(calf);break;
                }
            }
            for(int i=0;i<40&&birds.Count<birdLimit;i++)
            {
                Vector3 p=focus+Offset(15,110);if(!paths.InsideWorld(p))continue;
                p.y=Ground(p)+R(12,24);birds.Add(Make(Kind.Bird,p,R(.55f,1.1f),R(4,7)));
            }
            if(!nearby)return;
            int fishLimit=Quality==0?18:36,bedLimit=Quality==0?25:48;
            for(int i=0;i<120&&(fish.Count<fishLimit||bed.Count<bedLimit);i++)
            {
                Vector3 p=wet+Offset(0,48);
                if(!paths.InsideWorld(p)||!water.TrySample(p,out float level,out float depth,out _)||depth<.8f)continue;
                if(fish.Count<fishLimit){p.y=level-R(.35f,Mathf.Max(.36f,depth-.25f));fish.Add(Make(Kind.Fish,p,R(.55f,1.4f),R(.45f,1.3f)));}
                if(bed.Count<bedLimit)
                {
                    p=wet+Offset(0,44);if(!water.TrySample(p,out level,out depth,out _)||depth<.55f)continue;
                    p.y=level-depth+.025f;bed.Add(Make(i%3==0?Kind.Stone:Kind.WaterPlant,p,R(.55f,1.25f),0));
                }
            }
        }
        private void Update()
        {
            if(material==null||rts==null||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return;
            Vector3 focus=player!=null&&player.IsExploring?player.PlayerPosition:rts.FocusPoint;
            float dt=Mathf.Min(Time.deltaTime,.1f);
            refresh-=dt;if(refresh<=0){refresh=3;if((focus-anchor).sqrMagnitude>22*22||land.Count<3||fish.Count==0)Populate(focus);}
            foreach(var a in land)
            {
                a.Timer-=dt;bool croc=a.Kind==Kind.Crocodile;
                if(a.Timer<=0)
                {
                    a.Timer=R(2,6);a.Moving=rng.NextDouble()>.31;
                    a.Target=a.Pos+Offset(4,18);
                    if(a.Kind==Kind.Deer&&player!=null&&(a.Pos-player.PlayerPosition).sqrMagnitude<17*17)
                    {a.Target=a.Pos+(a.Pos-player.PlayerPosition).normalized*17;a.Moving=true;}
                }
                if(a.IsCalf&&a.Companion!=null&&land.Contains(a.Companion))
                {
                    Vector3 behind=a.Companion.Pos-Quaternion.Euler(0,a.Companion.Yaw,0)*Vector3.forward*3.5f;
                    a.Target=behind;a.Moving=Vector3.Distance(a.Pos,behind)>1.2f;
                }
                Vector3 d=a.Target-a.Pos;d.y=0;
                if(a.Kind==Kind.Elephant)
                {
                    if(d.sqrMagnitude<.5f)a.Moving=false;
                    if(a.Moving)a.Yaw=Mathf.MoveTowardsAngle(a.Yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,32f*dt);
                    a.CurrentSpeed=Mathf.MoveTowards(a.CurrentSpeed,a.Moving?a.Speed:0f,dt*.65f);
                    if(a.CurrentSpeed<.001f)continue;
                    Vector3 next=a.Pos+Quaternion.Euler(0,a.Yaw,0)*Vector3.forward*a.CurrentSpeed*dt;
                    if(!Dry(next)){a.CurrentSpeed=0;a.Timer=0;continue;}
                    next.y=Ground(next);a.Pos=next;a.Phase+=dt*a.CurrentSpeed*3f;continue;
                }
                if(!a.Moving||d.sqrMagnitude<.3f){a.Moving=false;continue;}
                a.Yaw=Mathf.MoveTowardsAngle(a.Yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,110*dt);
                Vector3 p=a.Pos+Quaternion.Euler(0,a.Yaw,0)*Vector3.forward*a.Speed*dt;
                if(croc&&water.TrySample(p,out float h,out float depth,out _)&&depth>.4f){p.y=h-.25f;}
                else if(Dry(p)){p.y=Ground(p);}
                else{a.Timer=0;continue;}
                a.Pos=p;a.Phase+=dt*a.Speed*5;
            }
            foreach(var a in birds)
            {
                a.Yaw+=dt*R(11,19);Vector3 p=a.Pos+Quaternion.Euler(0,a.Yaw,0)*Vector3.forward*a.Speed*dt;
                if(!paths.InsideWorld(p)){a.Yaw+=180;continue;}
                a.Phase+=dt*5;p.y=Mathf.Lerp(p.y,Ground(p)+17+Mathf.Sin(a.Phase*.2f)*3,dt*.8f);a.Pos=p;
            }
            foreach(var a in fish)
            {
                a.Timer-=dt;if(a.Timer<=0){a.Timer=R(1,3);a.Yaw+=R(-55,55);}
                if(!water.TrySample(a.Pos,out float h,out float depth,out Vector3 current)||depth<.65f){a.Timer=0;continue;}
                Vector3 p=a.Pos+(Quaternion.Euler(0,a.Yaw,0)*Vector3.forward*a.Speed+current*.22f)*dt;
                if(!water.TrySample(p,out h,out depth,out _)||depth<.65f){a.Yaw+=R(115,210);a.Timer=R(.5f,1.2f);continue;}
                a.Phase+=dt*7;p.y=Mathf.Clamp(a.Pos.y+Mathf.Sin(a.Phase*.4f)*dt*.15f,h-depth+.22f,h-.23f);a.Pos=p;
            }
        }
        private void LateUpdate()
        {
            if(material==null||view==null)return;
            foreach(var m in bodies)m.Clear();foreach(var m in limbs)m.Clear();fans.Clear();
            foreach(var a in land)
            {
                Vector3 p=a.Pos;if(a.Kind==Kind.Monkey&&a.Moving)p.y+=Mathf.Abs(Mathf.Sin(a.Phase))*.13f;
                var m=Matrix4x4.TRS(p,Quaternion.Euler(0,a.Yaw,0),Vector3.one*a.Scale);
                if(a.Kind==Kind.Elephant&&(a.IsCalf?calfModel:elephantModel)!=null)
                {
                    if(a.Visual==null) a.Visual=CreateElephant(a.IsCalf);
                    if(a.Visual!=null)
                    {
                        a.Visual.transform.SetPositionAndRotation(p,Quaternion.Euler(0,a.Yaw,0));
                        continue;
                    }
                }
                bodies[(int)a.Kind].Add(m);
                float x=.21f,y=.92f,z=.53f;
                switch(a.Kind){case Kind.Elephant:x=.47f;y=1.5f;z=.78f;break;case Kind.Monkey:x=.16f;y=.48f;z=.18f;break;case Kind.Peacock:x=.12f;y=.49f;z=0;break;case Kind.Crocodile:x=.29f;y=.20f;z=.45f;break;}
                for(int side=-1;side<=1;side+=2)
                for(int front=-1;front<=1;front+=2)
                {
                    if(a.Kind==Kind.Peacock&&front<0)continue;
                    float angle=a.Moving?Mathf.Sin(a.Phase+side*front*1.57f)*23:0;
                    Vector3 s=a.Kind==Kind.Crocodile?new Vector3(side,1,1):Vector3.one;
                    limbs[(int)a.Kind].Add(m*Matrix4x4.TRS(new Vector3(side*x,y,z*front),Quaternion.Euler(angle,0,0),s));
                }
                if(a.Kind==Kind.Peacock&&!a.Moving)fans.Add(m*Matrix4x4.Translate(new Vector3(0,.64f,-.24f)));
            }
            foreach(var a in birds)
            {
                var m=Matrix4x4.TRS(a.Pos,Quaternion.Euler(0,a.Yaw,0),Vector3.one*a.Scale);
                bodies[(int)Kind.Bird].Add(m);
                for(int side=-1;side<=1;side+=2)
                    limbs[(int)Kind.Bird].Add(m*Matrix4x4.TRS(new Vector3(side*.10f,0,0),Quaternion.Euler(0,0,side*Mathf.Sin(a.Phase)*48),new Vector3(side,1,1)));
            }
            foreach(var a in fish)
            {
                var m=Matrix4x4.TRS(a.Pos,Quaternion.Euler(0,a.Yaw,0),Vector3.one*a.Scale);
                bodies[(int)Kind.Fish].Add(m);
                limbs[(int)Kind.Fish].Add(m*Matrix4x4.TRS(new Vector3(0,0,-.32f),Quaternion.Euler(0,Mathf.Sin(a.Phase)*28,0),Vector3.one));
            }
            foreach(var a in bed)bodies[(int)a.Kind].Add(Matrix4x4.TRS(a.Pos,Quaternion.Euler(0,a.Yaw,0),Vector3.one*a.Scale));
            var rp=new RenderParams(material){camera=view,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
            for(int i=0;i<body.Length;i++)if(bodies[i].Count>0)Graphics.RenderMeshInstanced(rp,body[i],0,bodies[i],bodies[i].Count,0);
            for(int i=0;i<limb.Length;i++)if(limbs[i].Count>0)Graphics.RenderMeshInstanced(rp,limb[i],0,limbs[i],limbs[i].Count,0);
            if(fans.Count>0)Graphics.RenderMeshInstanced(rp,fan,0,fans,fans.Count,0);
        }
        private GameObject CreateElephant(bool calf)
        {
            var root=new GameObject(calf?"Sri Lankan Elephant Calf":"Sri Lankan Tusker");
            root.transform.SetParent(transform,false);
            var model=Instantiate(calf?calfModel:elephantModel,root.transform,false);
            var renderers=model.GetComponentsInChildren<Renderer>();
            if(renderers.Length==0){Destroy(root);return null;}
            Material chosen=calf?calfMaterial:tuskerMaterial;
            string maps=calf?"CalfMaps":"TuskerMaps";
            if(chosen==null)
            {
                var shader=Shader.Find("Universal Render Pipeline/Lit");
                var tex=Resources.Load<Texture2D>("FreeKingdom/Wildlife/"+maps+"/BaseColor");
                if(shader!=null&&tex!=null){chosen=new Material(shader);chosen.SetTexture("_BaseMap",tex);chosen.SetFloat("_Smoothness",.18f);chosen.SetFloat("_Metallic",0f);var normal=Resources.Load<Texture2D>("FreeKingdom/Wildlife/"+maps+"/Normal");if(normal!=null){chosen.SetTexture("_BumpMap",normal);chosen.EnableKeyword("_NORMALMAP");}}
            }
            if(calf)calfMaterial=chosen;else tuskerMaterial=chosen;
            if(chosen!=null)foreach(var renderer in renderers){var mats=renderer.sharedMaterials;for(int i=0;i<mats.Length;i++)mats[i]=chosen;renderer.sharedMaterials=mats;}
            Bounds bounds=renderers[0].bounds;
            foreach(var renderer in renderers){bounds.Encapsulate(renderer.bounds);renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;}
            if(bounds.size.y<0.001f){Destroy(root);return null;}
            float scale=(calf?1.1f:3.1f)/bounds.size.y;
            Vector3 center=root.transform.InverseTransformPoint(bounds.center);
            Vector3 bottom=root.transform.InverseTransformPoint(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z));
            model.transform.localScale*=scale;
            model.transform.localPosition=(model.transform.localPosition-new Vector3(center.x,bottom.y,center.z))*scale;
            return root;
        }
        private void OnDestroy()
        {
            foreach(var a in land)if(a.Visual!=null)Destroy(a.Visual);
            if(calfMaterial!=null)Destroy(calfMaterial);if(tuskerMaterial!=null)Destroy(tuskerMaterial);if(material!=null)Destroy(material);if(fan!=null)Destroy(fan);
            foreach(var m in body)if(m!=null)Destroy(m);foreach(var m in limb)if(m!=null)Destroy(m);
        }
    }
}
