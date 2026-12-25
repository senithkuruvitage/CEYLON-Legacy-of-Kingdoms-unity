using Ceylon.Core;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    public sealed class FreeKingdomRTSCamera : MonoBehaviour
    {
        private Terrain terrain;
        private Vector3 focus,home;
        private FreeKingdomSriLankanLandscape landscape;
        private int landmarkIndex;
        private FreeKingdomPlayerView playerView;
        public Vector3 FocusPoint => playerView!=null&&playerView.IsExploring?playerView.PlayerPosition:focus;
        internal void SetPlayerView(FreeKingdomPlayerView value)=>playerView=value;
        private float yaw=0, distance=75, maxDistance=160;
        private const float Pitch=58f, MinDistance=22f;

        public void Initialize(Terrain worldTerrain,Vector3 start)
        {
            terrain=worldTerrain;
            focus=home=start;
            landscape=terrain.GetComponentInParent<FreeKingdomSriLankanLandscape>();
            maxDistance=terrain.terrainData.size.x*.44f;
            distance=Mathf.Min(75,maxDistance);
            ApplyPose();
        }

        private void Update()
        {
            if(terrain==null || GameManager.Instance==null ||
               GameManager.Instance.CurrentState!=GameState.Playing) return;

            float x=0,z=0,turn=0,wheel=0;
            bool nextLandmark=false,returnHome=false;
            Vector2 drag=Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var keyboard=Keyboard.current;
            if(keyboard!=null)
            {
                x=(keyboard.dKey.isPressed||keyboard.rightArrowKey.isPressed?1:0)
                    -(keyboard.aKey.isPressed||keyboard.leftArrowKey.isPressed?1:0);
                z=(keyboard.wKey.isPressed||keyboard.upArrowKey.isPressed?1:0)
                    -(keyboard.sKey.isPressed||keyboard.downArrowKey.isPressed?1:0);
                turn=(keyboard.eKey.isPressed?1:0)-(keyboard.qKey.isPressed?1:0);
                nextLandmark=keyboard.f6Key.wasPressedThisFrame;returnHome=keyboard.f7Key.wasPressedThisFrame;
            }
            var mouse=Mouse.current;
            if(mouse!=null)
            {
                wheel=mouse.scroll.ReadValue().y;
                if(mouse.middleButton.isPressed) drag=mouse.delta.ReadValue();
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            x=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)
                -(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
            z=(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)
                -(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0);
            turn=(Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0);
            nextLandmark=Input.GetKeyDown(KeyCode.F6);returnHome=Input.GetKeyDown(KeyCode.F7);
            wheel=Input.mouseScrollDelta.y;
            if(Input.GetMouseButton(2))
                drag=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*12;
#endif
            if(landscape!=null&&(nextLandmark||returnHome))
            {
                if(returnHome){distance=Mathf.Min(75,maxDistance);FocusOn(home);return;}
                Vector3 point=landscape.Landmark(landmarkIndex++%7,out string label);
                distance=Mathf.Min(label=="Central highlands"?270:130,maxDistance);
                FocusOn(point);Debug.Log("[CEYLON] Landmark: "+label);return;
            }
            // Unscaled movement, capped to prevent jumps after an editor hiccup.
            float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
            yaw=Mathf.Repeat(yaw+turn*85f*dt,360f);
            distance=Mathf.Clamp(distance-Mathf.Clamp(wheel,-1,1)*distance*.11f,MinDistance,maxDistance);
            Quaternion heading=Quaternion.Euler(0,yaw,0);
            Vector3 movement=new Vector3(x,0,z);
            if(movement.sqrMagnitude>1) movement.Normalize();
            focus+=heading*movement*(distance*.75f)*dt;
            focus-=heading*new Vector3(drag.x,0,drag.y)*(distance*.0018f);
            Vector3 origin=terrain.transform.position, size=terrain.terrainData.size;
            focus.x=Mathf.Clamp(focus.x,origin.x+5,origin.x+size.x-5);
            focus.z=Mathf.Clamp(focus.z,origin.z+5,origin.z+size.z-5);
            focus.y=terrain.SampleHeight(focus)+origin.y;
            ApplyPose();
        }

        public void FocusOn(Vector3 point)
        {
            if(terrain==null)return;
            Vector3 origin=terrain.transform.position,size=terrain.terrainData.size;
            point.x=Mathf.Clamp(point.x,origin.x+5,origin.x+size.x-5);
            point.z=Mathf.Clamp(point.z,origin.z+5,origin.z+size.z-5);
            point.y=terrain.SampleHeight(point)+origin.y;
            focus=point;ApplyPose();
        }
        private void ApplyPose()
        {
            Quaternion rotation=Quaternion.Euler(Pitch,yaw,0);
            Vector3 position=focus-rotation*Vector3.forward*distance;
            // Keep the camera above even the highest generated terrain.
            position.y=Mathf.Max(position.y,terrain.transform.position.y+terrain.SampleHeight(position)+3f);
            transform.SetPositionAndRotation(position,Quaternion.LookRotation(focus-position,Vector3.up));
        }
    }
}
