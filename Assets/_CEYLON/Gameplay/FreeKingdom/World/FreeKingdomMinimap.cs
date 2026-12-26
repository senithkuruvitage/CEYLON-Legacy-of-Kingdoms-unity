using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Ceylon.Core;

namespace Ceylon.Gameplay.FreeKingdom
{
    // A single CPU topographic texture, no second world camera or RenderTexture.
    internal sealed class FreeKingdomMinimap : MonoBehaviour
    {
        private const int Atlas=512,Pixels=224;
        private readonly Color32[] atlas=new Color32[Atlas*Atlas];
        private readonly Color32[] frame=new Color32[Pixels*Pixels];
        private Texture2D output;
        private Terrain terrain;
        private FreeKingdomWaterSystem water;
        private FreeKingdomRTSCamera cameraController;
        private FreeKingdomPlayerView player;
        private IReadOnlyList<FreeKingdomUnitMotor> units;
        private FreeKingdomGameplayHud hud;
        private Func<bool> selected;
        private Action<Vector3> teleport;
        private Vector3 origin,home,center;
        private float worldSize,span,refresh;
        private bool local=true,followPlayer=true;
        private Label scale;
        private Image image;
        private VisualElement mapPanel;
        private bool expanded;
        internal void Initialize(Terrain ground,FreeKingdomWaterSystem wet,FreeKingdomRTSCamera camera,
            FreeKingdomPlayerView avatar,FreeKingdomGameplayHud panel,Vector3 settlement,IReadOnlyList<FreeKingdomUnitMotor> workers,
            Func<bool> isSelected,Action<Vector3> movePlayer)
        {
            terrain=ground;water=wet;cameraController=camera;player=avatar;hud=panel;home=settlement;units=workers;
            selected=isSelected;teleport=movePlayer;
            origin=ground.transform.position;worldSize=ground.terrainData.size.x;
            output=new Texture2D(Pixels,Pixels,TextureFormat.RGBA32,false){name="CEYLON topographic minimap",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            Bake();
            var container=new VisualElement();mapPanel=container;
            container.style.position=Position.Absolute;container.style.right=10;container.style.bottom=10;container.style.width=230;
            container.style.paddingLeft=4;container.style.paddingRight=4;container.style.paddingTop=3;container.style.paddingBottom=4;
            var header=new VisualElement();header.style.flexDirection=FlexDirection.Row;header.style.justifyContent=Justify.SpaceBetween;
            var north=new Label("↑ N"){pickingMode=PickingMode.Ignore};north.style.color=new Color(.94f,.84f,.55f);
            north.style.unityFontStyleAndWeight=FontStyle.Bold;header.Add(north);
            scale=new Label("LOCAL"){pickingMode=PickingMode.Ignore};scale.style.color=new Color(.92f,.86f,.66f);header.Add(scale);
            var button=new Button(()=>{local=!local;refresh=0;RenderMap();}){text="Local / World",tooltip="Toggle map scale"};
            button.style.fontSize=10;button.style.marginTop=0;button.style.marginBottom=0;header.Add(button);container.Add(header);
            var follow=new Button(()=>{followPlayer=!followPlayer;local=true;refresh=0;RenderMap();}){text="Toggle player tracking",tooltip="Switch local map focus between player and camera"};
            follow.style.fontSize=10;container.Add(follow);
            var expand=new Button(ToggleExpanded){text="Expand / Close map (M)"};expand.style.fontSize=10;container.Add(expand);
            image=new Image{image=output,scaleMode=ScaleMode.StretchToFill,pickingMode=PickingMode.Position};
            image.style.height=218;image.style.width=Length.Percent(100);
            image.tooltip="Right click: instant Player travel. Left click: camera (RTS) or travel (Player view).";
            image.RegisterCallback<PointerDownEvent>(OnMapClick);container.Add(image);
            var legend=new Label("◆ Player    ■ Home    • Units"){pickingMode=PickingMode.Ignore};
            legend.style.fontSize=10;legend.style.color=new Color(.94f,.86f,.64f);
            legend.style.unityTextAlign=TextAnchor.MiddleCenter;container.Add(legend);
            hud.AttachMinimap(container);RenderMap();
        }
        private void Bake()
        {
            TerrainData d=terrain.terrainData;
            for(int y=0;y<Atlas;y++)for(int x=0;x<Atlas;x++)
            {
                float u=(x+.5f)/Atlas,v=(y+.5f)/Atlas;
                Vector3 p=origin+new Vector3(u*worldSize,0,v*worldSize);
                float h=d.GetInterpolatedHeight(u,v),s=d.GetSteepness(u,v);
                Color c=Color.Lerp(new Color(.20f,.32f,.16f),new Color(.54f,.55f,.40f),Mathf.InverseLerp(20,260,h));
                c=Color.Lerp(c,new Color(.47f,.43f,.34f),Mathf.InverseLerp(18,45,s));
                float contour=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,1.6f,Mathf.Repeat(h,15f)));
                c*=1-contour*.12f;
                if(water!=null&&water.IsWaterAt(p))c=new Color(.13f,.43f,.59f);
                atlas[y*Atlas+x]=(Color32)c;
            }
        }
        private bool TryMapPosition(Vector3 p,out int x,out int y)
        {
            x=Mathf.RoundToInt((p.x-center.x+span*.5f)/span*(Pixels-1));
            y=Mathf.RoundToInt((p.z-center.z+span*.5f)/span*(Pixels-1));
            return (uint)x<Pixels&&(uint)y<Pixels;
        }
        private void Dot(int x,int y,int r,Color32 color,bool diamond=false)
        {
            for(int j=-r;j<=r;j++)for(int i=-r;i<=r;i++)
            {
                int a=x+i,b=y+j;if((uint)a>=Pixels||(uint)b>=Pixels)continue;
                if(diamond&&Mathf.Abs(i)+Mathf.Abs(j)>r)continue;
                frame[b*Pixels+a]=color;
            }
        }
        private void Mark(Vector3 pos,int r,Color32 color,bool diamond=false)
        {if(TryMapPosition(pos,out int x,out int y))Dot(x,y,r,color,diamond);}
        private void RenderMap()
        {
            if(output==null||cameraController==null)return;
            span=local?Mathf.Min(worldSize,720):worldSize;
            Vector3 focus=cameraController.FocusPoint;
            Vector3 mapFocus=followPlayer&&player!=null&&player.HasAvatar?player.PlayerPosition:focus;
            center=local?new Vector3(Mathf.Clamp(mapFocus.x,origin.x+span*.5f,origin.x+worldSize-span*.5f),0,
                Mathf.Clamp(mapFocus.z,origin.z+span*.5f,origin.z+worldSize-span*.5f)):origin+new Vector3(worldSize*.5f,0,worldSize*.5f);
            for(int y=0;y<Pixels;y++)for(int x=0;x<Pixels;x++)
            {
                float px=center.x+((x+.5f)/Pixels-.5f)*span,pz=center.z+((y+.5f)/Pixels-.5f)*span;
                int a=Mathf.Clamp((int)((px-origin.x)/worldSize*Atlas),0,Atlas-1);
                int b=Mathf.Clamp((int)((pz-origin.z)/worldSize*Atlas),0,Atlas-1);
                frame[y*Pixels+x]=atlas[b*Atlas+a];
            }
            if(units!=null)foreach(var u in units)if(u!=null)Mark(u.transform.position,1,new Color32(239,232,180,255));
            Mark(home,3,new Color32(174,100,43,255));Mark(home,2,new Color32(250,193,91,255));
            if(TryMapPosition(focus,out int fx,out int fy))
            {
                var c=new Color32(241,241,226,255);
                for(int i=-5;i<=5;i++){Dot(fx+i,fy-5,0,c);Dot(fx+i,fy+5,0,c);Dot(fx-5,fy+i,0,c);Dot(fx+5,fy+i,0,c);}
            }
            if(player!=null&&player.HasAvatar){Mark(player.PlayerPosition,5,new Color32(35,28,15,255),true);Mark(player.PlayerPosition,4,new Color32(255,220,50,255),true);}
            output.SetPixels32(frame);output.Apply(false,false);
            scale.text=(local?(followPlayer?"PLAYER ":"LOCAL "):"WORLD ")+(span>=1000?(span/1000f).ToString("0.#")+" km":span.ToString("0")+" m");
        }
        private void OnMapClick(PointerDownEvent e)
        {
            if(GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing||cameraController==null||player==null||!player.CanMapTravel)return;
            Rect r=image.contentRect;if(r.width<1||r.height<1)return;
            Vector2 pos=e.localPosition;
            float u=Mathf.Clamp01((pos.x-r.x)/r.width),v=1-Mathf.Clamp01((pos.y-r.y)/r.height);
            Vector3 p=center+new Vector3((u-.5f)*span,0,(v-.5f)*span);
            p.y=origin.y+terrain.SampleHeight(p);
            if(e.button==1||(e.button==0&&player.IsExploring)){teleport?.Invoke(p);refresh=0;}
            else if(e.button==0){cameraController.FocusOn(p);refresh=0;}
            e.StopPropagation();
        }
        private void ToggleExpanded()
        {
            expanded=!expanded;
            mapPanel.style.width=expanded?520:230;
            image.style.height=expanded?460:218;
            if(expanded)local=false;
            refresh=0;RenderMap();
        }
        private void Update()
        {
            if(output==null)return;
            if(player!=null&&player.CanMapTravel)
            {
#if ENABLE_INPUT_SYSTEM
                if(UnityEngine.InputSystem.Keyboard.current!=null&&UnityEngine.InputSystem.Keyboard.current.mKey.wasPressedThisFrame)ToggleExpanded();
#elif ENABLE_LEGACY_INPUT_MANAGER
                if(Input.GetKeyDown(KeyCode.M))ToggleExpanded();
#endif
            }
            refresh-=Time.unscaledDeltaTime;if(refresh>0)return;refresh=.23f;RenderMap();
        }
        private void OnDestroy(){if(output!=null)Destroy(output);}
    }
}
