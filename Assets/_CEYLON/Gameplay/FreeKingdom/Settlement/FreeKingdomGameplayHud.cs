using UnityEngine;
using UnityEngine.UIElements;

namespace Ceylon.Gameplay.FreeKingdom
{
    internal sealed class FreeKingdomGameplayHud : System.IDisposable
    {
        private readonly GameObject host;
        private readonly PanelSettings settings;
        private readonly FreeKingdomInventory inventory;
        private readonly Label food,wood,stone,gold,pop,selected,status;
        // CEYLON_ROYAL_HUD_V1 — original stone/bronze interface.
        private readonly VisualElement dragBox;
        private Label villagerCount,ageTitle,ageLevel;
        private VisualElement ageFill;
        private Image selectionArt;
        private readonly VisualElement rootElement;
        private readonly System.Collections.Generic.List<VisualElement> inputPanels=new System.Collections.Generic.List<VisualElement>();
        private Label warStatus,progressionStatus;
        private VisualElement selectionPanel, explorationHint;
        private VisualElement quickPanel,minimapPanel;
        private Label explorationText;
        private int swimHintState=-1;
        private Button viewButton;
        private Label worldTime,weatherLabel;
        private Label commandStatus;
        private System.Action showCategories,showRecruitment,showMilitaryRecruitment;
        private System.Action<FreeKingdomBuildingKind,bool,System.Action> showMonastery;
        private System.Action<bool> showUnitCommands;
        private System.Action<FreeKingdomBuildingKind> showBuilding;
        private const string MenuPath="FreeKingdom/BuildMenu/";
        private static readonly Color Ivory=new Color(.94f,.87f,.71f);
        private static readonly Color GoldColor=new Color(.72f,.52f,.26f);
        private static readonly Color Dark=new Color(.09f,.075f,.05f,.94f);
        public FreeKingdomGameplayHud(Transform parent,FreeKingdomSetup setup,FreeKingdomInventory resources)
        {
            inventory=resources;
            var source=UnityEngine.Object.FindAnyObjectByType<UIDocument>();
            settings=source!=null&&source.panelSettings!=null?
                UnityEngine.Object.Instantiate(source.panelSettings):ScriptableObject.CreateInstance<PanelSettings>();
            settings.name="CEYLON Gameplay HUD";
            settings.sortingOrder=10;settings.targetTexture=null;
            settings.scaleMode=PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution=new Vector2Int(1280,720);
            host=new GameObject("[CEYLON Gameplay HUD]");
            host.SetActive(false);host.transform.SetParent(parent,false);
            var document=host.AddComponent<UIDocument>();document.panelSettings=settings;
            host.SetActive(true);
            var root=document.rootVisualElement;rootElement=root;
            root.pickingMode=PickingMode.Ignore;
            root.style.position=Position.Absolute;
            root.style.left=root.style.top=root.style.right=root.style.bottom=0;
            // Resources in one compact band; the rest of the world stays unobstructed.
            var bar=new VisualElement{pickingMode=PickingMode.Ignore};
            bar.style.position=Position.Absolute;bar.style.top=8;bar.style.left=10;
            bar.style.width=Length.Percent(73);bar.style.height=70;
            bar.style.paddingLeft=5;bar.style.paddingRight=5;
            bar.style.flexDirection=FlexDirection.Row;bar.style.alignItems=Align.Center;
            StoneSkin(bar);root.Add(bar);inputPanels.Add(bar);
            wood=ResourceCell(bar,"Wood","Wood");
            food=ResourceCell(bar,"Food","Food");
            gold=ResourceCell(bar,"Gold","Gold");
            stone=ResourceCell(bar,"Stone","Stone");
            villagerCount=ResourceCell(bar,"Villagers","Villagers");
            pop=ResourceCell(bar,"Population","Population");
            pop.tooltip="Current population / housing capacity / match limit";

            var era=new VisualElement{pickingMode=PickingMode.Ignore};
            era.style.flexGrow=2.6f;era.style.flexBasis=0;era.style.minWidth=0;
            era.style.marginLeft=5;era.style.height=60;
            era.style.paddingLeft=7;era.style.paddingRight=7;
            era.style.backgroundColor=new Color(.14f,.105f,.067f,.95f);
            Border(era,GoldColor,1);bar.Add(era);
            var eraHeading=new VisualElement{pickingMode=PickingMode.Ignore};
            eraHeading.style.flexDirection=FlexDirection.Row;
            eraHeading.style.justifyContent=Justify.SpaceBetween;era.Add(eraHeading);
            ageTitle=Text(eraHeading,"Settlement Age",14);
            ageLevel=Text(eraHeading,"I / III",11);ageLevel.style.color=GoldColor;
            var track=new VisualElement{pickingMode=PickingMode.Ignore};
            track.style.height=7;track.style.marginLeft=4;track.style.marginRight=4;
            track.style.backgroundColor=new Color(.04f,.034f,.025f);Border(track,GoldColor,1);era.Add(track);
            ageFill=new VisualElement{pickingMode=PickingMode.Ignore};
            ageFill.style.height=Length.Percent(100);ageFill.style.width=Length.Percent(0);
            ageFill.style.backgroundColor=new Color(.80f,.58f,.24f);track.Add(ageFill);
            progressionStatus=Text(era,"Ready to advance",10);
            progressionStatus.style.whiteSpace=WhiteSpace.Normal;
            progressionStatus.style.height=30;progressionStatus.style.overflow=Overflow.Hidden;
            var bottom=new VisualElement{pickingMode=PickingMode.Ignore};
            selectionPanel=bottom;bottom.style.position=Position.Absolute;bottom.style.left=Length.Percent(23);
            bottom.style.bottom=10;bottom.style.width=Length.Percent(39);bottom.style.height=226;
            bottom.style.paddingLeft=10;bottom.style.paddingRight=10;
            bottom.style.paddingTop=7;bottom.style.paddingBottom=7;
            StoneSkin(bottom);root.Add(bottom);inputPanels.Add(bottom);
            var kingdom=Text(bottom,setup.kingdomName,14);
            kingdom.style.color=GoldColor;kingdom.style.whiteSpace=WhiteSpace.Normal;
            kingdom.style.maxHeight=36;kingdom.style.overflow=Overflow.Hidden;
            var divider=new VisualElement{pickingMode=PickingMode.Ignore};
            divider.style.height=1;divider.style.marginTop=3;divider.style.marginBottom=6;
            divider.style.backgroundColor=GoldColor;bottom.Add(divider);
            var info=new VisualElement{pickingMode=PickingMode.Ignore};
            info.style.flexDirection=FlexDirection.Row;info.style.alignItems=Align.Center;bottom.Add(info);
            selectionArt=new Image{pickingMode=PickingMode.Ignore,scaleMode=ScaleMode.ScaleToFit};
            selectionArt.style.width=54;selectionArt.style.height=54;selectionArt.style.flexShrink=0;
            selectionArt.image=Resources.Load<Texture2D>("FreeKingdom/Hud/Lotus");info.Add(selectionArt);
            selected=Text(info,"No units selected",15);
            selected.style.flexGrow=1;selected.style.flexBasis=0;selected.style.minWidth=0;
            selected.style.whiteSpace=WhiteSpace.Normal;
            var orderLabel=Text(bottom,"CURRENT ORDER",11);orderLabel.style.color=GoldColor;
            orderLabel.style.marginTop=9;
            status=Text(bottom,"Left click / drag to select • Right click to move",13);
            status.style.whiteSpace=WhiteSpace.Normal;status.style.flexShrink=1;
            status.style.overflow=Overflow.Hidden;
            dragBox=new VisualElement{pickingMode=PickingMode.Ignore};
            dragBox.style.position=Position.Absolute;
            dragBox.style.backgroundColor=new Color(.30f,.70f,.35f,.12f);
            Border(dragBox,new Color(.60f,.94f,.56f,.9f),1.5f);
            dragBox.style.display=DisplayStyle.None;root.Add(dragBox);
            inventory.Changed+=UpdateResources;
            UpdateResources();
        }
        private static void StoneSkin(VisualElement element)
        {
            element.style.backgroundColor=Dark;
            var texture=Resources.Load<Texture2D>("FreeKingdom/Hud/StonePanel");
            if(texture!=null)element.style.backgroundImage=new StyleBackground(texture);
            Border(element,GoldColor,2);
        }
        private static Label ResourceCell(VisualElement parent,string icon,string caption)
        {
            var card=new VisualElement{pickingMode=PickingMode.Ignore};
            card.style.flexGrow=1;card.style.flexBasis=0;card.style.minWidth=0;
            card.style.height=58;card.style.marginRight=3;
            card.style.backgroundColor=new Color(.10f,.085f,.065f,.86f);
            card.style.alignItems=Align.Center;
            Border(card,new Color(.48f,.36f,.20f),1);parent.Add(card);
            var line=new VisualElement{pickingMode=PickingMode.Ignore};
            line.style.flexDirection=FlexDirection.Row;line.style.alignItems=Align.Center;
            line.style.height=35;line.style.justifyContent=Justify.Center;card.Add(line);
            var art=new Image{image=Resources.Load<Texture2D>("FreeKingdom/Hud/"+icon),
                scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};
            art.style.width=26;art.style.height=30;art.style.flexShrink=0;line.Add(art);
            var n=Text(line,"0",14);n.style.marginLeft=0;n.style.marginRight=0;
            n.style.unityTextAlign=TextAnchor.MiddleCenter;
            n.style.fontSize=icon=="Population"?11:14;
            var label=Text(card,caption,11);label.style.color=GoldColor;
            label.style.marginTop=0;label.style.marginBottom=0;
            return n;
        }
        public void SetVillagerCount(int count)
        {if(villagerCount!=null)villagerCount.text=count.ToString();}
        public void SetAgeProgress(int age,float fraction)
        {
            if(ageTitle==null)return;
            ageTitle.text=age==0?"Settlement Age":age==1?"Village Age":"Kingdom Age";
            ageLevel.text=age==0?"I / III":age==1?"II / III":"III / III";
            ageFill.style.width=Length.Percent(Mathf.Clamp01((age+fraction)/2f)*100f);
        }
        private static void Border(VisualElement e,Color c,float w)
        {
            e.style.borderLeftColor=e.style.borderRightColor=e.style.borderTopColor=e.style.borderBottomColor=c;
            e.style.borderLeftWidth=e.style.borderRightWidth=e.style.borderTopWidth=e.style.borderBottomWidth=w;
        }
        private static Label Text(VisualElement parent,string text,int size)
        {
            var label=new Label(text){pickingMode=PickingMode.Ignore};
            label.style.color=Ivory;label.style.fontSize=size;label.style.unityFontStyleAndWeight=FontStyle.Bold;
            label.style.whiteSpace=WhiteSpace.NoWrap;parent.Add(label);return label;
        }
        private void UpdateResources()
        {
            wood.text=inventory.Wood.ToString();food.text=inventory.Food.ToString();
            gold.text=inventory.Gold.ToString();stone.text=inventory.Stone.ToString();
            pop.text=inventory.Population+"/"+inventory.HousingCapacity+"/"+inventory.PopulationLimit;
        }
        public bool IsOverHud(Vector2 screen)
        {
            if(rootElement.panel==null)return false;
            Vector2 point=RuntimePanelUtils.ScreenToPanel(rootElement.panel,new Vector2(screen.x,Screen.height-screen.y));
            foreach(var panel in inputPanels)if(panel.resolvedStyle.display!=DisplayStyle.None&&panel.worldBound.Contains(point))return true;
            return (warStatus!=null&&warStatus.worldBound.Contains(point))||
                (progressionStatus!=null&&progressionStatus.worldBound.Contains(point));
        }
        public void SetSelected(int count)
        {
            selected.text=count==0?"No units selected":count==1?"1 unit selected":count+" units selected";
            selectionArt.image=Resources.Load<Texture2D>(count==0?"FreeKingdom/Hud/Lotus":"FreeKingdom/Hud/Population");
        }
        public void SetSelectionDetails(string detail)
        {
            selected.text=detail;
            string key=detail.Split(' ')[0];
            if(key=="Villager"||key=="Infantry"||key=="Archer"||key=="Cavalry"||
                key=="FishingBoat"||key=="Transport"||key=="Warship")
            {
                var art=Resources.Load<Texture2D>("FreeKingdom/Commands/"+key);
                if(art!=null)selectionArt.image=art;
            }
            else selectionArt.image=Resources.Load<Texture2D>("FreeKingdom/Hud/Population");
        }
        public void SetStatus(string message)
        {
            status.text=message;
            if(commandStatus!=null)commandStatus.text=message;
        }
        public void SetDrag(Vector2 a,Vector2 b,bool visible)
        {
            dragBox.style.display=visible?DisplayStyle.Flex:DisplayStyle.None;
            if(!visible)return;
            float width=Mathf.Max(1,Screen.width),height=Mathf.Max(1,Screen.height);
            dragBox.style.left=Length.Percent(Mathf.Min(a.x,b.x)/width*100);
            dragBox.style.top=Length.Percent((height-Mathf.Max(a.y,b.y))/height*100);
            dragBox.style.width=Length.Percent(Mathf.Abs(a.x-b.x)/width*100);
            dragBox.style.height=Length.Percent(Mathf.Abs(a.y-b.y)/height*100);
        }
        public void ShowCategories()=>showCategories?.Invoke();
        public void OpenRecruitment()=>showRecruitment?.Invoke();
        public void OpenMilitaryRecruitment()=>showMilitaryRecruitment?.Invoke();
        public void ShowUnitSelection(bool builder)=>showUnitCommands?.Invoke(builder);
        public void ShowBuildingDetails(FreeKingdomBuildingKind kind)=>showBuilding?.Invoke(kind);
        public void CloseRecruitment()=>ShowCategories();
        public void OpenMonastery(FreeKingdomBuildingKind kind,bool resident,System.Action action)=>showMonastery?.Invoke(kind,resident,action);
        public void SetProfessionDetails(FreeKingdomProfession role,string job)
        {
            selected.text=FreeKingdomProfessions.Name(role)+" • "+job;
            selectionArt.image=Resources.Load<Texture2D>("FreeKingdom/Professions/"+role);
        }

        public void AddKingdomCommands(System.Action<FreeKingdomBuildingKind> build,System.Action<FreeKingdomProfession> train,
            System.Action<FreeKingdomMilitaryKind> military,System.Action home,System.Action scout,System.Action aid,
            System.Action advance,System.Action tools,System.Action arms,System.Func<string> formation)
        {
            VisualElement Panel(bool left)
            {
                var e=new VisualElement();
                e.style.position=Position.Absolute;
                if(left)e.style.left=10;else e.style.left=Length.Percent(23);
                e.style.bottom=10;e.style.height=226;
                e.style.width=Length.Percent(left?21:39);
                e.style.paddingTop=6;e.style.paddingBottom=6;
                e.style.paddingLeft=7;e.style.paddingRight=7;
                StoneSkin(e);rootElement.Add(e);inputPanels.Add(e);return e;
            }
            var categoryPanel=Panel(true);
            var detailPanel=Panel(false);
            var title=Text(detailPanel,"Residential",16);
            title.style.color=GoldColor;title.style.height=25;
            title.style.unityTextAlign=TextAnchor.MiddleCenter;
            title.style.marginTop=0;title.style.marginBottom=0;
            var detailGrid=new VisualElement();
            detailGrid.style.flexDirection=FlexDirection.Row;
            detailGrid.style.flexWrap=Wrap.Wrap;
            detailPanel.Add(detailGrid);
            var categoryGrid=new VisualElement();
            categoryGrid.style.flexDirection=FlexDirection.Row;
            categoryGrid.style.flexWrap=Wrap.Wrap;
            categoryPanel.Add(categoryGrid);

            commandStatus=Text(rootElement,status.text,12);
            commandStatus.style.position=Position.Absolute;
            commandStatus.style.left=10;commandStatus.style.bottom=242;
            commandStatus.style.maxWidth=Length.Percent(62);
            commandStatus.style.whiteSpace=WhiteSpace.Normal;
            commandStatus.style.paddingLeft=6;commandStatus.style.paddingRight=6;
            commandStatus.style.backgroundColor=Dark;

            Button Icon(VisualElement parent,string path,string help,System.Action action,
                bool locked=false,bool active=false,bool small=false,bool large=false)
            {
                var b=new Button(action);
                b.text="";
                b.tooltip=help;
                b.style.width=small?new Length(40):Length.Percent(large?47:31);
                b.style.height=small?40:large?168:57;
                b.style.flexShrink=0;
                b.style.marginLeft=2;b.style.marginRight=2;
                b.style.marginTop=2;b.style.marginBottom=2;
                b.style.paddingLeft=3;b.style.paddingRight=3;
                b.style.paddingTop=2;b.style.paddingBottom=2;
                b.style.backgroundColor=active?new Color(.42f,.29f,.12f):new Color(.16f,.12f,.075f);
                Border(b,active?new Color(.95f,.74f,.36f):GoldColor,active?2:1);
                var art=new Image{image=Resources.Load<Texture2D>(path),scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};
                art.style.flexGrow=1;art.style.height=small?32:large?160:49;art.style.width=Length.Percent(100);
                art.style.opacity=locked ? .45f : 1f;b.Add(art);
                if(locked)
                {
                    var badge=new Image{image=Resources.Load<Texture2D>(MenuPath+"Actions/Lock"),scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};
                    badge.style.position=Position.Absolute;badge.style.right=2;badge.style.top=2;
                    badge.style.width=16;badge.style.height=16;b.Add(badge);
                }
                parent.Add(b);return b;
            }

            void Mode(bool categories,bool details,bool info)
            {
                categoryPanel.style.display=categories?DisplayStyle.Flex:DisplayStyle.None;
                detailPanel.style.display=details?DisplayStyle.Flex:DisplayStyle.None;
                selectionPanel.style.display=info?DisplayStyle.Flex:DisplayStyle.None;
                commandStatus.style.display=info?DisplayStyle.None:DisplayStyle.Flex;
            }
            int index=0;
            var catalog=FreeKingdomBuildMenuCatalog.CreateCategories();
            void CategoryView(int next)
            {
                index=next;
                detailPanel.style.right=StyleKeyword.Auto;detailPanel.style.left=Length.Percent(23);
                Mode(true,true,false);
                categoryGrid.Clear();detailGrid.Clear();
                for(int i=0;i<catalog.Length;i++)
                {
                    int n=i;var category=catalog[i];
                    Icon(categoryGrid,MenuPath+"Categories/"+category.Icon,category.Name,()=>CategoryView(n),false,n==index);
                }
                title.text=catalog[index].Name;
                foreach(var item in catalog[index].Items)
                {
                    var entry=item;
                    Icon(detailGrid,MenuPath+"Items/"+entry.Icon,
                        entry.Name+(entry.Kind.HasValue?"":" • Planned"),
                        ()=>{if(entry.Kind.HasValue)build(entry.Kind.Value);
                            else SetStatus("Planned building — construction not available yet.");},
                        !entry.Kind.HasValue,false,false,catalog[index].Icon=="ReligionCulture");
                }
            }
            showCategories=()=>CategoryView(index);
            void Context(string heading)
            {
                Mode(false,true,false);
                detailPanel.style.right=StyleKeyword.Auto;detailPanel.style.left=10;
                title.text=heading;
                detailGrid.Clear();
            }
            void Browse()
            {
                detailPanel.style.left=Length.Percent(23);
                CategoryView(index);
            }
            showCategories=Browse;
            showRecruitment=()=>
            {
                Context("MAIN HOUSE");
                foreach(var role in new[]{FreeKingdomProfession.Farmer,FreeKingdomProfession.FruitGatherer,
                    FreeKingdomProfession.Fisherman,FreeKingdomProfession.Builder,FreeKingdomProfession.Woodcutter,FreeKingdomProfession.Miner})
                {
                    var r=role;
                    Icon(detailGrid,"FreeKingdom/Professions/"+r,FreeKingdomProfessions.Name(r),()=>train(r));
                }
            };
            showMonastery=(kind,resident,action)=>
            {
                Context(kind==FreeKingdomBuildingKind.Vatadageya?"VATADAGEYA":"TEMPLE");
                detailPanel.style.left=StyleKeyword.Auto;detailPanel.style.right=10;
                var card=Icon(detailGrid,"FreeKingdom/Professions/BuddhistMonk","Buddhist Monk",action,false,false,false,true);
                var info=new VisualElement();info.style.width=Length.Percent(47);info.style.paddingLeft=6;
                detailGrid.Add(info);
                var name=Text(info,"Buddhist Monk",16);name.style.whiteSpace=WhiteSpace.Normal;
                var state=Text(info,resident?"Resident • 1 / 1":"No resident • 0 / 1",13);state.style.whiteSpace=WhiteSpace.Normal;
                var button=new Button(action);button.text=resident?"Select monk":"Invite monk";button.style.height=38;info.Add(button);
                var back=new Button(Browse);back.text="Back";back.style.height=30;info.Add(back);
            };
            showMilitaryRecruitment=()=>
            {
                Context("INFANTRY BARRACKS");
                foreach(var kind in new[]{FreeKingdomMilitaryKind.Infantry,FreeKingdomMilitaryKind.Archer,FreeKingdomMilitaryKind.Cavalry})
                {
                    var k=kind;
                    Icon(detailGrid,"FreeKingdom/Commands/"+k,k.ToString(),()=>military(k));
                }
            };
            showUnitCommands=builder=>
            {
                Mode(true,false,true);categoryGrid.Clear();
                if(builder)Icon(categoryGrid,MenuPath+"Actions/Build","Construction",Browse);
                Icon(categoryGrid,"FreeKingdom/Commands/Formation","Change formation",()=>{formation();});
            };
            showBuilding=kind=>
            {
                Mode(false,false,true);
                foreach(var c in catalog)foreach(var item in c.Items)
                    if(item.Kind.HasValue&&item.Kind.Value==kind)
                    {selected.text=item.Name;selectionArt.image=Resources.Load<Texture2D>(MenuPath+"Items/"+item.Icon);return;}
            };
            var quick=new VisualElement();quickPanel=quick;
            quick.style.position=Position.Absolute;quick.style.top=8;quick.style.right=10;
            quick.style.flexDirection=FlexDirection.Row;
            StoneSkin(quick);rootElement.Add(quick);inputPanels.Add(quick);
            Icon(quick,"FreeKingdom/Commands/Home","Focus on settlement",home,false,false,true);
            Icon(quick,"FreeKingdom/Commands/Scout","Find local kingdoms",scout,false,false,true);
            Icon(quick,"FreeKingdom/Hud/Aid","Request allied support",aid,false,false,true);
            Icon(quick,MenuPath+"Actions/Development","Development",()=>
            {
                Context("DEVELOPMENT");
                Icon(detailGrid,MenuPath+"Actions/Development","Advance age",advance);
                Icon(detailGrid,MenuPath+"Actions/Tools","Research tools",tools);
                Icon(detailGrid,MenuPath+"Actions/Arms","Research arms",arms);
                Icon(detailGrid,MenuPath+"Actions/Back","Construction menu",Browse);
            },false,false,true);
            Browse();
        }

        internal void SetWorldTime(int day,int minute,int phase)
        {
            if(worldTime==null)
            {
                worldTime=Text(rootElement,"",13);
                worldTime.style.position=Position.Absolute;worldTime.style.top=61;worldTime.style.right=10;
                worldTime.style.paddingLeft=9;worldTime.style.paddingRight=9;
                worldTime.style.paddingTop=4;worldTime.style.paddingBottom=4;
                worldTime.style.backgroundColor=Dark;Border(worldTime,GoldColor,1);
            }
            string label=phase==0?ViewText("Morning","උදෑසන","காலை"):
                phase==1?ViewText("Daytime","දහවල","பகல்"):
                phase==2?ViewText("Evening","සවස","மாலை"):ViewText("Night","රාත්‍රිය","இரவு");
            string clock=(minute/60).ToString("00")+":"+(minute%60).ToString("00");
            worldTime.text=ViewText("Day","දිනය","நாள்")+" "+day+"  •  "+clock+"  •  "+label;
        }
        private static string ViewText(string en,string si,string ta)
        {
            string language=Ceylon.Core.LocalizationManager.Instance?.CurrentLanguage??"en";
            return language.StartsWith("si")?si:language.StartsWith("ta")?ta:en;
        }
        public void AddViewToggle(System.Action toggle)
        {
            if(quickPanel==null)return;
            viewButton=new Button(toggle){tooltip=ViewText("View • Explore kingdom (V)","රාජධානිය නරඹන්න (V)","இராச்சியத்தைப் பார்வையிடு (V)")};
            viewButton.style.width=56;viewButton.style.height=44;viewButton.style.flexShrink=0;
            viewButton.style.flexDirection=FlexDirection.Column;viewButton.style.alignItems=Align.Center;viewButton.style.justifyContent=Justify.Center;
            viewButton.style.paddingTop=0;viewButton.style.paddingBottom=0;
            viewButton.style.marginLeft=2;viewButton.style.marginRight=2;viewButton.style.marginTop=2;viewButton.style.marginBottom=2;
            viewButton.style.backgroundColor=new Color(.16f,.12f,.075f);Border(viewButton,GoldColor,1);
            var eye=new Image{image=Resources.Load<Texture2D>("FreeKingdom/Commands/ViewEye"),scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};
            eye.style.height=19;eye.style.width=32;eye.style.flexShrink=0;eye.style.alignSelf=Align.Center;viewButton.Add(eye);
            var caption=Text(viewButton,ViewText("View","දසුන","பார்"),10);caption.style.unityTextAlign=TextAnchor.MiddleCenter;
            caption.style.marginTop=0;caption.style.marginBottom=0;caption.style.height=14;caption.style.flexShrink=0;
            quickPanel.Add(viewButton);
            explorationHint=new VisualElement{pickingMode=PickingMode.Ignore};
            explorationHint.style.position=Position.Absolute;explorationHint.style.bottom=12;explorationHint.style.left=12;
            explorationHint.style.backgroundColor=Dark;Border(explorationHint,GoldColor,1);
            explorationText=Text(explorationHint,ViewText("PLAYER VIEW  •  WASD / PgUp / PgDn  •  Shift run  •  Mouse look  •  Space jump  •  V return  •  Esc cursor","ක්‍රීඩක දසුන  •  WASD / PgUp / PgDn  •  Shift දිවීම  •  Mouse බැලීම  •  Space පනින්න  •  V ආපසු  •  Esc කර්සරය","வீரர் பார்வை  •  WASD / PgUp / PgDn  •  Shift ஓடு  •  Mouse பார்  •  Space தாவு  •  V திரும்பு  •  Esc சுட்டி"),12);
            explorationHint.style.maxWidth=Length.Percent(72);
            explorationText.style.whiteSpace=WhiteSpace.Normal;
            explorationHint.style.display=DisplayStyle.None;rootElement.Add(explorationHint);
        }
        public void SetExploring(bool active)
        {
            if(viewButton==null)return;
            foreach(var child in quickPanel.Children())if(child!=viewButton)
                child.style.display=active?DisplayStyle.None:DisplayStyle.Flex;
            if(active)
            {
                foreach(var panel in inputPanels)
                    if(panel!=quickPanel&&panel!=inputPanels[0]&&panel!=minimapPanel)panel.style.display=DisplayStyle.None;
                if(commandStatus!=null)commandStatus.style.display=DisplayStyle.None;
            }
            else ShowCategories();
            viewButton.style.backgroundColor=active?new Color(.42f,.29f,.12f):new Color(.16f,.12f,.075f);
            viewButton.tooltip=active?ViewText("Return to Strategy View (V)","උපායමාර්ගික දසුනට (V)","உத்திப் பார்வைக்குத் திரும்பு (V)"):ViewText("Explore kingdom (V)","රාජධානිය නරඹන්න (V)","இராச்சியத்தைப் பார்வையிடு (V)");
            explorationHint.style.display=active?DisplayStyle.Flex:DisplayStyle.None;
        }

        internal void SetWeather(string name)
        {
            if(weatherLabel==null)
            {
                weatherLabel=Text(rootElement,"",12);
                weatherLabel.style.position=Position.Absolute;weatherLabel.style.top=92;weatherLabel.style.right=10;
                weatherLabel.style.backgroundColor=Dark;weatherLabel.style.paddingLeft=7;weatherLabel.style.paddingRight=7;
                Border(weatherLabel,GoldColor,1);
            }
            weatherLabel.text=name;
        }
        internal void AttachMinimap(VisualElement panel)
        {
            minimapPanel=panel;StoneSkin(panel);rootElement.Add(panel);inputPanels.Add(panel);
        }
        internal void SetSwimHint(bool swimming,bool submerged)
        {
            if(explorationText==null)return;
            int state=swimming?(submerged?2:1):0;
            if(swimHintState==state)return;swimHintState=state;
            explorationText.text=state==0?"PLAYER • WASD / PgUp • Shift run • Space jump • C camera • V RTS • Esc cursor":
                state==1?"SWIMMING • WASD • Shift faster • Ctrl dive • Space rise • C camera • V RTS":
                "UNDERWATER • WASD • Ctrl dive • Space rise • C camera • V RTS";
        }
        public void SetProgression(string summary,string advance,string tools,string arms)
        {
            int at=summary.IndexOf(" • ",System.StringComparison.Ordinal);
            progressionStatus.text=at<0?(summary.StartsWith("Kingdom Age")?"Maximum era reached":"Advance in Development"):summary.Substring(at+3);
        }
        public void SetWarStatus(string message)
        {
            if(warStatus==null)
            {
                warStatus=Text(rootElement,message,13);
                warStatus.style.position=Position.Absolute;warStatus.style.left=12;warStatus.style.top=84;
                warStatus.style.backgroundColor=Dark;warStatus.style.paddingLeft=8;warStatus.style.paddingRight=8;
                warStatus.style.paddingTop=3;warStatus.style.paddingBottom=3;
                Border(warStatus,GoldColor,1);
            }
            warStatus.text=message;
        }
        public void ShowDefeat(System.Action returnToMenu)
        {
            var overlay=new VisualElement();
            overlay.style.position=Position.Absolute;overlay.style.left=0;overlay.style.right=0;
            overlay.style.top=0;overlay.style.bottom=0;overlay.style.backgroundColor=new Color(0,0,0,.72f);
            overlay.style.alignItems=Align.Center;overlay.style.justifyContent=Justify.Center;
            rootElement.Add(overlay);
            var card=new VisualElement();card.style.width=420;card.style.paddingTop=24;card.style.paddingBottom=24;
            card.style.paddingLeft=24;card.style.paddingRight=24;card.style.backgroundColor=Dark;
            Border(card,GoldColor,2);overlay.Add(card);
            var title=Text(card,"KINGDOM DEFEATED",28);title.style.color=GoldColor;title.style.unityTextAlign=TextAnchor.MiddleCenter;
            var description=Text(card,"Your starting settlement fell to a hostile army.",15);
            description.style.whiteSpace=WhiteSpace.Normal;description.style.unityTextAlign=TextAnchor.MiddleCenter;
            var button=new Button(returnToMenu){text="RETURN TO MAIN MENU"};
            button.style.height=42;button.style.marginTop=18;button.style.color=Ivory;
            button.style.backgroundColor=new Color(.35f,.25f,.1f);Border(button,GoldColor,1);card.Add(button);
        }
        public void Dispose()
        {
            inventory.Changed-=UpdateResources;
            if(host!=null)UnityEngine.Object.Destroy(host);
            if(settings!=null)UnityEngine.Object.Destroy(settings);
        }
    }
}
