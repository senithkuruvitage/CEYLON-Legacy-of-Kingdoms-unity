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
        private float verticalSpeed;
        private readonly System.Collections.Generic.List<Collider> ignoredPickers=new System.Collections.Generic.List<Collider>();
        private const float Gravity=19.6f, JumpHeight=.78f;
        private FreeKingdomVillagerVisual visual;
        private Material material;
        private System.Action beforeEnter;
        private Vector3 strategyPosition;
        private Quaternion strategyRotation;
        private float strategyNear,strategyFov,yaw,pitch,transition;
        private int lastSwitchFrame=-1;
        private bool returning,lookCaptured;
        public bool IsExploring {get;private set;}
        internal bool BlocksStrategyInput=>IsExploring||returning||lastSwitchFrame==Time.frameCount;
        internal bool HasAvatar=>avatar!=null;
        public Vector3 PlayerPosition=>avatar!=null?avatar.position:transform.position;
        internal void Initialize(FreeKingdomInitialSettlement home,FreeKingdomGroundPaths nav,FreeKingdomSetup setup,
            FreeKingdomGameplayHud panel,System.Action prepare)
        {
            view=GetComponent<Camera>();rts=GetComponent<FreeKingdomRTSCamera>();paths=nav;hud=panel;beforeEnter=prepare;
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
            rts.SetPlayerView(this);hud.AddViewToggle(Toggle);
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
                return;
            }
            beforeEnter?.Invoke();strategyPosition=transform.position;strategyRotation=transform.rotation;
            strategyNear=view.nearClipPlane;strategyFov=view.fieldOfView;rts.enabled=false;
            yaw=avatar.eulerAngles.y;pitch=0;IsExploring=true;transition=.22f;
            visual.SetAvatarVisible(false);label.gameObject.SetActive(false);
            view.nearClipPlane=.055f;view.fieldOfView=72;hud.SetExploring(true);Capture(true);
        }
        private void Update()
        {
            if(avatar==null)return;
            if(!Playing){if(lookCaptured)Capture(false);return;}
            float x=0,z=0;bool run=false,toggle=false,escape=false,click=false,jump=false;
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
            }
            if(m!=null){mouseDelta=m.delta.ReadValue()*.13f;pointer=m.position.ReadValue();click=m.leftButton.wasPressedThisFrame;}
#elif ENABLE_LEGACY_INPUT_MANAGER
            x=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
            z=(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.PageUp)||Input.GetKey(KeyCode.UpArrow)?1:0)
                -(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.PageDown)||Input.GetKey(KeyCode.DownArrow)?1:0);
            run=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);toggle=Input.GetKeyDown(KeyCode.V);
            jump=Input.GetKeyDown(KeyCode.Space);escape=Input.GetKeyDown(KeyCode.Escape);click=Input.GetMouseButtonDown(0);pointer=Input.mousePosition;
            mouseDelta=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*2.4f;
#endif
            if(toggle)Toggle();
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
            bool grounded=body.isGrounded;
            if(grounded&&verticalSpeed<0)verticalSpeed=-2;
            if(grounded&&moveAllowed&&jump)verticalSpeed=Mathf.Sqrt(2*Gravity*JumpHeight);
            verticalSpeed=Mathf.Max(-18,verticalSpeed-Gravity*dt);
            Vector3 horizontal=movement*dt;
            if(!paths.CanExplore(avatar.position+horizontal))
            {
                var alongX=new Vector3(horizontal.x,0,0);var alongZ=new Vector3(0,0,horizontal.z);
                horizontal=paths.CanExplore(avatar.position+alongX)?alongX:
                    paths.CanExplore(avatar.position+alongZ)?alongZ:Vector3.zero;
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
                var eye=avatar.position+Vector3.up*1.65f;
                var rotation=Quaternion.Euler(pitch,yaw,0);
                if(transition>0)
                {
                    transition-=Time.unscaledDeltaTime;
                    float blend=1-Mathf.Exp(-Time.unscaledDeltaTime*24);
                    transform.SetPositionAndRotation(Vector3.Lerp(transform.position,eye,blend),Quaternion.Slerp(transform.rotation,rotation,blend));
                }
                else transform.SetPositionAndRotation(eye,rotation);
            }
            if(label.gameObject.activeSelf)label.rotation=transform.rotation;
        }
        private void OnApplicationFocus(bool focus){if(!focus&&lookCaptured)Capture(false);}
        private void OnDisable(){if(lookCaptured)Capture(false);}
        private void OnDestroy(){if(material!=null)Destroy(material);}
    }
}
