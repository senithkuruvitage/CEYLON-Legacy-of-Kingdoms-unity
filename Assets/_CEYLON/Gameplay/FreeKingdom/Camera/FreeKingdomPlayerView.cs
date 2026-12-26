using UnityEngine;
using Ceylon.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent,DefaultExecutionOrder(-30)]
    public sealed class FreeKingdomPlayerView : MonoBehaviour
    {
        private Camera view;
        private FreeKingdomRTSCamera rts;
        private FreeKingdomGroundPaths paths;
        private FreeKingdomGameplayHud hud;
        private Transform avatar,label;
        private CharacterController body;
        private float verticalSpeed,diveDepth;
        private bool swimming,underwater,selectedPlayer;
        private FreeKingdomWaterSystem water;
        private FreeKingdomDayCycle dayCycle;
        private Terrain worldTerrain;
        private LineRenderer selection;
        private Material selectionMaterial;
        private const float StandingHeight=1.75f,SwimmingHeight=1.08f;
        internal bool IsSwimming=>swimming;
        internal bool IsUnderwater=>underwater;
        internal float EyeHeight=>swimming?.96f:1.65f;
        private readonly System.Collections.Generic.List<Collider> ignoredPickers=new System.Collections.Generic.List<Collider>();
        private const float Gravity=19.6f, JumpHeight=.78f;
        private FreeKingdomVillagerVisual visual;
        private Material material;
        private System.Action beforeEnter;
        private Vector3 strategyPosition;
        private Quaternion strategyRotation;
        private float strategyNear,strategyFov,yaw,pitch,transition;
        private int lastSwitchFrame=-1;
        private bool returning,lookCaptured,thirdPerson;
        private float cameraDistance=4.2f;
        public bool IsExploring {get;private set;}
        internal bool BlocksStrategyInput=>IsExploring||returning||lastSwitchFrame==Time.frameCount;
        internal bool HasAvatar=>avatar!=null;
        internal bool CanMapTravel=>Playing&&!returning&&(!IsExploring||!lookCaptured)&&lastSwitchFrame!=Time.frameCount;
        public Vector3 PlayerPosition=>avatar!=null?avatar.position:transform.position;
        internal void Initialize(FreeKingdomInitialSettlement home,FreeKingdomGroundPaths nav,FreeKingdomSetup setup,
            FreeKingdomGameplayHud panel,System.Action prepare)
        {
            view=GetComponent<Camera>();rts=GetComponent<FreeKingdomRTSCamera>();paths=nav;hud=panel;beforeEnter=prepare;
            var world=home.GetComponent<FreeKingdomWorldFoundation>();
            if(world!=null){water=world.WaterSystem;worldTerrain=world.WorldTerrain;dayCycle=world.GetComponent<FreeKingdomDayCycle>();}
            FreeKingdomSlot owner=null;foreach(var slot in setup.kingdoms)if(slot.human){owner=slot;break;}
            if(owner==null||rts==null)return;
            Vector3 spawn=home.Site;bool found=false;
            for(int ring=7;ring<=24&&!found;ring++)
                for(int i=0;i<24;i++)
                {
                    float angle=i*Mathf.PI/12f;
                    Vector3 p=home.Site+new Vector3(Mathf.Sin(angle)*ring,0,-Mathf.Cos(angle)*ring);
                    if(!paths.Walkable(p))continue;
                    spawn=paths.Ground(p);found=true;break;
                }
            if(!found){Debug.LogWarning("[CEYLON] No dry Player spawn near home.");return;}
            var obj=new GameObject("Player");avatar=obj.transform;avatar.SetParent(home.transform,false);
            avatar.position=spawn+Vector3.up*.06f;avatar.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(home.Site-spawn,Vector3.up));
            body=obj.AddComponent<CharacterController>();
            body.height=1.75f;body.radius=.27f;body.center=new Vector3(0,.875f,0);
            body.skinWidth=.035f;body.stepOffset=.38f;body.slopeLimit=48;body.minMoveDistance=0;
            var pick=home.Shelter.GetComponent<BoxCollider>();
            FreeKingdomExplorationGeometry.Attach(home.Shelter,home.Shelter.GetComponent<MeshFilter>().sharedMesh);
            var apron=new GameObject("Home graded earth");apron.transform.SetParent(home.Shelter.transform,false);
            Mesh homeGround=FreeKingdomExplorationGeometry.Grade(home.Shelter.transform,new Vector2(6.8f,5.6f),.75f,paths);
            apron.AddComponent<MeshFilter>().sharedMesh=homeGround;
            FreeKingdomGroundBlend.Apply(apron.AddComponent<MeshRenderer>(),home.Shelter.GetComponent<MeshRenderer>().sharedMaterial);
            apron.AddComponent<FreeKingdomOwnedCollisionMesh>().Initialize(homeGround);
            FreeKingdomExplorationGeometry.Attach(apron,homeGround);
            IgnorePicker(pick);
            home.GetComponent<FreeKingdomMilitarySystem>()?.EnableCampExploration(this);
            // Independent avatar: not counted as a worker, troop or population slot.
            Color team=new Color(.48f,.23f,.10f);
            if(ColorUtility.TryParseHtmlString(owner.colorHex,out Color selected))team=selected;
            material=new Material(Resources.Load<Shader>("FreeKingdom/Settlement/SettlementPrototype"));
            obj.AddComponent<MeshRenderer>().sharedMaterial=material;
            visual=obj.AddComponent<FreeKingdomVillagerVisual>();visual.Initialize(null,team,true);
            var tag=new GameObject("Player name");label=tag.transform;label.SetParent(avatar,false);label.localPosition=Vector3.up*2.05f;
            var text=tag.AddComponent<TextMesh>();text.text="Player";text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;
            text.fontSize=64;text.characterSize=.045f;text.color=new Color(1f,.84f,.45f);
            var ringShader=Resources.Load<Shader>("FreeKingdom/Settlement/SelectionRing");
            if(ringShader!=null)
            {
                selectionMaterial=new Material(ringShader);
                var ring=new GameObject("Player selection ring");ring.transform.SetParent(avatar,false);
                selection=ring.AddComponent<LineRenderer>();selection.sharedMaterial=selectionMaterial;
                selection.useWorldSpace=false;selection.loop=true;selection.positionCount=40;
                selection.startWidth=selection.endWidth=.085f;selection.startColor=selection.endColor=new Color(.97f,.83f,.29f);
                for(int i=0;i<40;i++){float a=i*Mathf.PI*2/40;selection.SetPosition(i,new Vector3(Mathf.Cos(a)*.68f,.055f,Mathf.Sin(a)*.68f));}
                selection.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;selection.enabled=false;
            }
            rts.SetPlayerView(this);hud.AddViewToggle(Toggle);
        }
        internal bool Pick(Ray ray,Vector2 pointer,float limit)
        {
            if(avatar==null||IsExploring||body==null)return false;
            if(body.Raycast(ray,out _,limit))return true;
            Vector3 screen=view.WorldToScreenPoint(avatar.position+Vector3.up*(swimming?.7f:.9f));
            return screen.z>0&&Vector3.Distance(view.transform.position,avatar.position)<limit+2f&&
                (new Vector2(screen.x,screen.y)-pointer).sqrMagnitude<12f*12f;
        }
        internal void Select(bool value)
        {
            selectedPlayer=value;
            if(selection!=null)selection.enabled=value&&!IsExploring;
        }
        internal bool TryTeleport(Vector3 point)
        {
            if(avatar==null||body==null||!CanMapTravel||!paths.InsideWorld(point))return false;
            float surface=0,depth=0;bool wet=water!=null&&water.TrySample(point,out surface,out depth,out _);
            if(!wet&&!paths.Walkable(point))return false;
            if(worldTerrain!=null)
            {
                Vector3 local=point-worldTerrain.transform.position,size=worldTerrain.terrainData.size;
                if(worldTerrain.terrainData.GetSteepness(local.x/size.x,local.z/size.z)>48&&!wet)return false;
            }
            bool swim=wet&&depth>.92f;
            float floor=paths.Ground(point).y;
            Vector3 dest=new Vector3(point.x,swim?Mathf.Max(floor+.08f,surface-.62f):floor+.08f,point.z);
            float h=swim?SwimmingHeight:StandingHeight;
            var overlaps=Physics.OverlapCapsule(dest+Vector3.up*.29f,dest+Vector3.up*(h-.29f),.25f,~0,QueryTriggerInteraction.Ignore);
            foreach(var c in overlaps)
            {
                if(c==null||c==body||c is TerrainCollider||ignoredPickers.Contains(c)||c.transform.IsChildOf(avatar))continue;
                return false;
            }
            body.enabled=false;avatar.position=dest;body.enabled=true;
            foreach(var pick in ignoredPickers)if(pick!=null)Physics.IgnoreCollision(body,pick,true);
            diveDepth=0;verticalSpeed=0;SetSwimming(swim);
            visual?.SetSwimming(swim,0);
            Physics.SyncTransforms();return true;
        }
        private void SetSwimming(bool value)
        {
            if(swimming==value)return;
            swimming=value;
            body.stepOffset=0;
            body.height=value?SwimmingHeight:StandingHeight;
            body.center=Vector3.up*(body.height*.5f);
            if(!value){diveDepth=0;verticalSpeed=0;}
        }
        internal void IgnorePicker(Collider pick)
        {
            if(body!=null&&pick!=null){if(!ignoredPickers.Contains(pick))ignoredPickers.Add(pick);Physics.IgnoreCollision(body,pick,true);}
        }
        private bool Playing=>GameManager.Instance!=null&&GameManager.Instance.CurrentState==GameState.Playing;
        private void Capture(bool capture)
        {
            lookCaptured=capture;Cursor.lockState=capture?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!capture;
        }
        public void Toggle()
        {
            if(avatar==null||returning||!Playing)return;
            lastSwitchFrame=Time.frameCount;
            if(IsExploring)
            {
                IsExploring=false;returning=true;transition=.22f;Capture(false);
                visual.SetAvatarVisible(true);label.gameObject.SetActive(true);hud.SetExploring(false);
                if(selection!=null)selection.enabled=selectedPlayer;
                return;
            }
            beforeEnter?.Invoke();strategyPosition=transform.position;strategyRotation=transform.rotation;
            strategyNear=view.nearClipPlane;strategyFov=view.fieldOfView;rts.enabled=false;
            yaw=avatar.eulerAngles.y;pitch=0;IsExploring=true;transition=.22f;
            visual.SetAvatarVisible(thirdPerson);label.gameObject.SetActive(false);
            if(selection!=null)selection.enabled=false;
            view.nearClipPlane=.055f;view.fieldOfView=72;hud.SetExploring(true);Capture(true);
        }
        private void Update()
        {
            if(avatar==null)return;
            if(!Playing){if(lookCaptured)Capture(false);return;}
            float x=0,z=0;bool run=false,toggle=false,escape=false,click=false,jump=false,ascend=false,dive=false,cameraToggle=false;
            Vector2 mouseDelta=Vector2.zero,pointer=Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var k=Keyboard.current;var m=Mouse.current;
            if(k!=null)
            {
                x=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
                z=(k.wKey.isPressed||k.pageUpKey.isPressed||k.upArrowKey.isPressed?1:0)
                    -(k.sKey.isPressed||k.pageDownKey.isPressed||k.downArrowKey.isPressed?1:0);
                run=k.leftShiftKey.isPressed||k.rightShiftKey.isPressed;
                toggle=k.vKey.wasPressedThisFrame;escape=k.escapeKey.wasPressedThisFrame;jump=k.spaceKey.wasPressedThisFrame;
                cameraToggle=k.cKey.wasPressedThisFrame;
                ascend=k.spaceKey.isPressed;dive=k.leftCtrlKey.isPressed||k.rightCtrlKey.isPressed;
            }
            if(m!=null){mouseDelta=m.delta.ReadValue()*.13f;pointer=m.position.ReadValue();click=m.leftButton.wasPressedThisFrame;}
#elif ENABLE_LEGACY_INPUT_MANAGER
            x=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
            z=(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.PageUp)||Input.GetKey(KeyCode.UpArrow)?1:0)
                -(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.PageDown)||Input.GetKey(KeyCode.DownArrow)?1:0);
            run=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);toggle=Input.GetKeyDown(KeyCode.V);
            cameraToggle=Input.GetKeyDown(KeyCode.C);
            jump=Input.GetKeyDown(KeyCode.Space);ascend=Input.GetKey(KeyCode.Space);dive=Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl);escape=Input.GetKeyDown(KeyCode.Escape);click=Input.GetMouseButtonDown(0);pointer=Input.mousePosition;
            mouseDelta=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*2.4f;
#endif
            if(toggle)Toggle();
            if(cameraToggle&&IsExploring&&lookCaptured){thirdPerson=!thirdPerson;visual.SetAvatarVisible(thirdPerson);}
            bool moveAllowed=IsExploring&&transition<=0&&lookCaptured&&!toggle;
            if(IsExploring&&escape){Capture(!lookCaptured);moveAllowed=false;}
            if(IsExploring&&!lookCaptured&&click&&!hud.IsOverHud(pointer)){Capture(true);moveAllowed=false;}
            float dt=Mathf.Min(Time.deltaTime,.05f);
            if(dt<=0||body==null)return;
            Vector3 movement=Vector3.zero;
            if(moveAllowed)
            {
                yaw=Mathf.Repeat(yaw+mouseDelta.x,360);pitch=Mathf.Clamp(pitch-mouseDelta.y,-79,79);
                avatar.rotation=Quaternion.Euler(0,yaw,0);
                movement=avatar.rotation*Vector3.ClampMagnitude(new Vector3(x,0,z),1f)*(run?5.6f:2.7f);
            }
            float surface=0,depth=0;Vector3 current=Vector3.zero;
            bool wet=water!=null&&water.TrySample(avatar.position,out surface,out depth,out current);
            bool shouldSwim=wet&&depth>(swimming?.70f:.91f)&&avatar.position.y<surface+.12f;
            SetSwimming(shouldSwim);
            if(swimming)
            {
                if(moveAllowed)
                {
                    if(dive)diveDepth+=1.20f*dt;
                    if(ascend)diveDepth-=1.45f*dt;
                }
                diveDepth=Mathf.Clamp(diveDepth,0,Mathf.Max(0,depth-.76f));
                Vector3 travel=Vector3.ClampMagnitude(movement,run?3.2f:2.1f);
                if(IsExploring)travel+=current;
                Vector3 move=travel*dt;
                if(!paths.InsideWorld(avatar.position+move))move=Vector3.zero;
                float target=Mathf.Max(surface-.62f-diveDepth,paths.Ground(avatar.position).y+.04f);
                verticalSpeed=Mathf.Lerp(verticalSpeed,Mathf.Clamp((target-avatar.position.y)*6f,-7f,3.2f),1-Mathf.Exp(-12*dt));
                body.Move(move+Vector3.up*(verticalSpeed*dt));
                visual?.SetSwimming(true,Mathf.Clamp01(travel.magnitude/3f));
                return;
            }
            visual?.SetSwimming(false,0);
            bool grounded=body.isGrounded;
            if(grounded&&verticalSpeed<0)verticalSpeed=-2;
            if(grounded&&moveAllowed&&jump)verticalSpeed=Mathf.Sqrt(2*Gravity*JumpHeight);
            verticalSpeed=Mathf.Max(-18,verticalSpeed-Gravity*dt);
            Vector3 horizontal=movement*dt;
            if(!paths.InsideWorld(avatar.position+horizontal))
            {
                var alongX=new Vector3(horizontal.x,0,0);var alongZ=new Vector3(0,0,horizontal.z);
                horizontal=paths.InsideWorld(avatar.position+alongX)?alongX:
                    paths.InsideWorld(avatar.position+alongZ)?alongZ:Vector3.zero;
            }
            body.stepOffset=grounded&&verticalSpeed<=0?.38f:0;
            CollisionFlags flags=body.Move(horizontal+Vector3.up*(verticalSpeed*dt));
            if((flags&CollisionFlags.Below)!=0&&verticalSpeed<0)verticalSpeed=-2;
            if((flags&CollisionFlags.Above)!=0&&verticalSpeed>0)verticalSpeed=0;
            // Avoid getting permanently stuck under the terrain after an exceptional collision.
            float floor=paths.Ground(avatar.position).y;
            if(avatar.position.y<floor-2f)
            {
                body.enabled=false;avatar.position=new Vector3(avatar.position.x,floor+.15f,avatar.position.z);
                body.enabled=true;foreach(var pick in ignoredPickers)if(pick!=null)Physics.IgnoreCollision(body,pick,true);verticalSpeed=0;
            }
        }
        private void LateUpdate()
        {
            if(avatar==null)return;
            if(returning)
            {
                transition-=Time.unscaledDeltaTime;
                float blend=1-Mathf.Exp(-Time.unscaledDeltaTime*24);
                transform.position=Vector3.Lerp(transform.position,strategyPosition,blend);
                transform.rotation=Quaternion.Slerp(transform.rotation,strategyRotation,blend);
                if(transition<=0){transform.SetPositionAndRotation(strategyPosition,strategyRotation);view.nearClipPlane=strategyNear;view.fieldOfView=strategyFov;returning=false;rts.enabled=true;lastSwitchFrame=Time.frameCount;}
            }
            else if(IsExploring)
            {
                var eye=avatar.position+Vector3.up*EyeHeight;
                var rotation=Quaternion.Euler(pitch,yaw,0);
                if(thirdPerson)
                {
                    Vector3 backward=-(rotation*Vector3.forward);
                    float distance=4.2f;
                    // Ignore the avatar and selection colliders when resolving camera obstructions.
                    foreach(var hit in Physics.SphereCastAll(eye,.18f,backward,distance,~0,QueryTriggerInteraction.Ignore))
                    {
                        if(hit.collider==null||hit.collider==body||hit.collider.transform.IsChildOf(avatar)||ignoredPickers.Contains(hit.collider))continue;
                        distance=Mathf.Min(distance,Mathf.Max(.12f,hit.distance-.12f));
                    }
                    cameraDistance=Mathf.Min(distance,Mathf.Lerp(cameraDistance,distance,1-Mathf.Exp(-Time.unscaledDeltaTime*10)));
                    eye+=backward*cameraDistance;
                }
                if(transition>0)
                {
                    transition-=Time.unscaledDeltaTime;
                    float blend=1-Mathf.Exp(-Time.unscaledDeltaTime*24);
                    transform.SetPositionAndRotation(Vector3.Lerp(transform.position,eye,blend),Quaternion.Slerp(transform.rotation,rotation,blend));
                }
                else transform.SetPositionAndRotation(eye,rotation);
            }
            if(label.gameObject.activeSelf)label.rotation=transform.rotation;
            float surface=0;
            bool submerged=IsExploring&&water!=null&&water.TrySample(view.transform.position,out surface,out _,out _)&&view.transform.position.y<surface-(underwater?.025f:.085f);
            if(underwater!=submerged)
            {
                underwater=submerged;
                view.clearFlags=underwater?CameraClearFlags.SolidColor:CameraClearFlags.Skybox;
                if(!underwater)dayCycle?.RefreshLighting();
            }
            Shader.SetGlobalFloat("_CeylonUnderwater",underwater?1:0);
            if(underwater)
            {
                Color tint=Color.Lerp(new Color(.095f,.25f,.23f),new Color(.018f,.075f,.092f),Mathf.Clamp01((surface-view.transform.position.y)/4));
                float light=Mathf.Lerp(.24f,1f,Shader.GetGlobalFloat("_CeylonDaylight"));
                RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
                RenderSettings.fogDensity=Mathf.Lerp(.055f,.145f,Mathf.Clamp01((surface-view.transform.position.y)/8f));RenderSettings.fogColor=tint*light;view.backgroundColor=tint*light;
            }
            if(IsExploring)hud.SetSwimHint(swimming,underwater);
        }
        private void OnApplicationFocus(bool focus){if(!focus&&lookCaptured)Capture(false);}
        private void OnDisable(){if(lookCaptured)Capture(false);}
        private void OnDestroy()
        {
            Shader.SetGlobalFloat("_CeylonUnderwater",0);
            if(material!=null)Destroy(material);
            if(selectionMaterial!=null)Destroy(selectionMaterial);
        }
    }
}
