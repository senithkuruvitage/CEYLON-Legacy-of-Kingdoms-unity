using System;
using System.Collections.Generic;
using Ceylon.Core;
using Ceylon.Gameplay.FreeKingdom;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ceylon.UI
{
    // Combined setup screen; world generation is intentionally a later phase.
    internal sealed class RoyalCivilizationPage
    {
        private readonly VisualElement parent;
        private readonly Func<string, string, string, string> translate;
        private readonly List<Button> navigation;
        private readonly Action back;

        private readonly string[] regionId = {
            "sri_lanka", "china", "india", "north_america",
            "northern_korea", "southern_korea"
        };
        private readonly string[] regionEn = {
            "Sri Lanka", "China", "India", "North America",
            "Northern Korea", "Southern Korea"
        };
        private readonly string[] regionSi = {
            "ශ්‍රී ලංකාව", "චීනය", "ඉන්දියාව", "උතුරු ඇමරිකාව",
            "උතුරු කොරියානු ප්‍රදේශය", "දකුණු කොරියානු ප්‍රදේශය"
        };
        private readonly string[] regionTa = {
            "இலங்கை", "சீனா", "இந்தியா", "வட அமெரிக்கா",
            "வட கொரியப் பகுதி", "தென் கொரியப் பகுதி"
        };
        // Approximate geographic reference points for future fixed scenario spawn sites.
        private readonly Vector2[] spawn = {
            new Vector2(80.4037f, 8.3114f),
            new Vector2(108.94f, 34.34f),
            new Vector2(78.49f, 21.15f),
            new Vector2(-90.06f, 38.62f),
            new Vector2(125.76f, 39.03f),
            new Vector2(127.38f, 36.35f)
        };

        private readonly Color[] colors = {
            new Color32(37,99,235,255), new Color32(230,183,38,255),
            new Color32(188,54,54,255), new Color32(61,153,78,255),
            new Color32(139,82,190,255), new Color32(226,117,38,255),
            new Color32(226,226,226,255), new Color32(38,171,184,255),
            new Color32(180,84,135,255), new Color32(139,112,77,255),
            new Color32(127,169,52,255), new Color32(100,111,130,255)
        };
        private readonly string[] emblemIds = { "lotus", "sun", "moon", "wheel", "star", "diamond", "mountain", "radiant_star", "cross", "compass" };
        private readonly string[] symbols = { "✿", "☀", "☾", "☸", "★", "◆", "▲", "✦", "✚", "✧" };
        private readonly string[][] names = {
            new[] {"Ruhana","Siyara","Malwatta","Dambora","Senkada","Weligama","Ranpura","Neluma","Sadalanka","Giritara","Mihira","Suvira"},
            new[] {"Qinghe","Yunshan","Longyuan","Baihe","Tianmu","Lanshan","Heshui","Jinlin","Yuegu","Shanyuan","Luyun","Minghe"},
            new[] {"Suryan","Vardhana","Nandira","Hiranya","Devapura","Madhura","Aranya","Sundara","Chandira","Nilaya","Vasanta","Ratnara"},
            new[] {"Cedar Valley","River Bend","Stone Meadow","Pine Ridge","Lake Shore","Oak Creek","Clear Water","Red Willow","Silver Brook","Aspen Grove","Maple Hill","Green Valley"},
            new[] {"Baeksan","Seorim","Wolseong","Haneul","Guryong","Cheongun","Songrim","Dalma","Sanrim","Yeonhwa","Moran","Hwasan"},
            new[] {"Haeyang","Namsan","Dalseong","Hwarim","Seohae","Garam","Yeongdo","Solbit","Haeun","Miryang","Namhae","Borim"}
        };

        // Local friends, local enemies, overseas friends, overseas enemies.
        private static readonly int[,] Presets = {
            {2,1,1,1}, {1,2,1,1}, {1,3,1,2}
        };
        private const int MaxLocal=FreeKingdomSetup.MaxLocal, MaxWorld=FreeKingdomSetup.MaxWorld;
        private readonly int[] counts=new int[4];
        private readonly Label[] countLabels=new Label[4];
        private readonly Button[] decrease=new Button[4], increase=new Button[4];
        private readonly Button[] difficulties=new Button[3];
        private readonly int[] appliedCounts=new int[4];

        private int region,emblem,playerColor,difficulty=1,mapSize=1,resources=1,
            populationIndex=0,speedIndex=1;
        private bool custom,editingTeams,naturalEvents=true,foreignExpansion=true,fogOfWar=true,immersiveLandscape=true;
        private TextField kingdomName,rulerName;
        private Label flag,marker,status;
        private readonly Button[] colorSwatches =
            new Button[12];
        private Button customizeButton,resetTeamButton;
        private VisualElement worldCounts;

        public RoyalCivilizationPage(VisualElement parent,
            Func<string,string,string,string> translate,List<Button> navigation,
            Action back,bool enableAnimations)
        {
            this.parent=parent;this.translate=translate;
            this.navigation=navigation;this.back=back;
        }
        private string T(string a,string b,string c)=>translate(a,b,c);
        private string RegionName(int i)=>T(regionEn[i],regionSi[i],regionTa[i]);

        private Label L(VisualElement p,string s,string css="ck3-label")
        {
            var l=new Label(s){pickingMode=PickingMode.Ignore};
            l.AddToClassList(css);p.Add(l);return l;
        }
        private VisualElement Box(VisualElement p,string css)
        {
            var e=new VisualElement();e.AddToClassList(css);p.Add(e);return e;
        }
        private Button B(VisualElement p,string s,Action action,string css="ck3-button")
        {
            var b=new Button(action){text=s};b.AddToClassList(css);
            p.Add(b);navigation.Add(b);return b;
        }
        private void Section(VisualElement p,string t)=>L(p,t,"ck3-section");

        private TextField Field(VisualElement p,string label,string value)
        {
            L(p,label);
            var f=new TextField{value=value,maxLength=40};
            f.AddToClassList("ck3-field");p.Add(f);return f;
        }
        // A compact selector replaces the default light popup menu.
        private Label Cycle(VisualElement p,string title,int length,
            Func<int> get,Action<int> set,Func<int,string> text,
            Action<Label,int> decorate=null)
        {
            L(p,title);
            var row=Box(p,"ck4-cycle");
            Label value=null;
            Action refresh=()=>{
                int i=get();
                value.text=text(i);
                decorate?.Invoke(value,i);
            };
            B(row,"‹",()=>{
                set((get()+length-1)%length);refresh();
            },"ck4-chevron").tooltip=T("Previous","පෙර","முந்தையது");
            value=L(row,"","ck4-value");
            B(row,"›",()=>{
                set((get()+1)%length);refresh();
            },"ck4-chevron").tooltip=T("Next","ඊළඟ","அடுத்தது");
            refresh();
            return value;
        }
        private void SelectOption(VisualElement p,string title,string[] options,
            Func<int> get,Action<int> change)
        {
            Cycle(p,title,options.Length,get,change,i=>options[i]);
        }
        private string ColorName(int i)
        {
            string[] en={"Blue","Gold","Red","Green","Purple","Orange","Ivory","Cyan","Rose","Brown","Olive","Slate"};
            string[] si={"නිල්","රන්","රතු","කොළ","දම්","තැඹිලි","ඇත්දත්","ලා නිල්","රෝස","දුඹුරු","ඔලිව්","අළු"};
            string[] ta={"நீலம்","தங்கம்","சிவப்பு","பச்சை","ஊதா","ஆரஞ்சு","தந்தம்","சியான்","ரோஜா","பழுப்பு","ஆலிவ்","சாம்பல்"};
            return T(en[i],si[i],ta[i]);
        }
        private Color Contrast(Color color)
        {
            float v=color.r*0.299f+color.g*0.587f+color.b*0.114f;
            return v>0.62f?new Color32(47,35,17,255):new Color32(255,235,182,255);
        }
        private Button Toggle(VisualElement p,string title,Func<bool> get,Action<bool> set)
        {
            Button b=null;
            Action refresh=()=>{b.text=(get()?"✓  ":"□  ")+title;
                b.EnableInClassList("ck3-active",get());};
            b=B(p,"",()=>{set(!get());refresh();},"ck3-toggle");
            refresh();return b;
        }

        public void Build()
        {
            navigation.Clear();
            L(parent,T("CREATE KINGDOM","රාජධානිය නිර්මාණය","இராச்சியத்தை உருவாக்கவும்"),"civ-heading");
            BuildIdentity();
            BuildMapAndTeams();
            BuildWorldSettings();
            B(parent,T("BACK","ආපසු","பின்செல்"),back,"ck3-back");
            B(parent,T("RESET DEFAULTS","යළි සකසන්න","மீட்டமை"),Reset,"ck3-reset");
            B(parent,T("CREATE KINGDOM","රාජධානිය නිර්මාණය","இராச்சியத்தை உருவாக்கவும்"),CreateDraft,"ck3-create");
            status=L(parent,"","ck3-status");
            ApplyPreset();
            RefreshIdentity();
            RefreshMap();
        }

        private void BuildIdentity()
        {
            var panel=Box(parent,"ck3-left");
            Section(panel,T("KINGDOM IDENTITY","රාජධානියේ අනන්‍යතාව","இராச்சிய அடையாளம்"));
            SelectOption(panel,T("Civilization","ශිෂ්ටාචාරය","நாகரிகம்"),
                Enumerable.Range(0,regionId.Length).Select(RegionName).ToArray(),
                ()=>region,i=>{region=i;RefreshMap();});
            kingdomName=Field(panel,T("Kingdom Name","රාජධානියේ නම","இராச்சிய பெயர்"),"My Kingdom");
            rulerName=Field(panel,T("Ruler Name","පාලකයාගේ නම","ஆட்சியாளர் பெயர்"),"");
            Cycle(panel,T("Royal Emblem","රාජකීය ලාංඡනය","அரச சின்னம்"),
                symbols.Length,()=>emblem,i=>{emblem=i;RefreshIdentity();},
                i=>symbols[i],(label,i)=>{
                    label.AddToClassList("ck4-emblem-value");
                    label.tooltip=emblemIds[i];
                });
            flag=L(panel,symbols[emblem],"ck3-flag");
            L(panel,T("Kingdom Color",
                "රාජධානියේ වර්ණය",
                "இராச்சிய நிறம்"));

            var palette=Box(panel,"ck5-color-palette");

            for(int row=0;row<2;row++)
            {
                var colorRow=Box(palette,"ck5-color-row");

                for(int col=0;col<6;col++)
                {
                    int index=row*6+col;

                    var swatch=B(colorRow,"",()=>{
                        playerColor=index;
                        RefreshIdentity();
                        RefreshMap();
                    },"ck5-color-swatch");

                    swatch.style.backgroundColor=colors[index];
                    swatch.tooltip=ColorName(index);

                    colorSwatches[index]=swatch;
                }
            }
        }
        private void RefreshIdentity()
        {
            if(flag==null)return;
            flag.text=symbols[emblem];flag.style.backgroundColor=colors[playerColor];
            flag.style.color=Contrast(colors[playerColor]);

            for(int i=0;i<colorSwatches.Length;i++)
            {
                colorSwatches[i]?.EnableInClassList(
                    "ck5-color-selected",
                    i==playerColor
                );
            }
        }

        private void BuildMapAndTeams()
        {
            // Existing world texture, no extra map headings or coordinate labels.
            var viewport=Box(parent,"ck3-map");
            var texture=Resources.Load<Texture2D>("FreeKingdom/Maps/World");
            var graphic=new Image{image=texture,scaleMode=ScaleMode.StretchToFill,
                pickingMode=PickingMode.Ignore};
            graphic.AddToClassList("ck3-map-image");viewport.Add(graphic);
            if(texture==null)L(viewport,T("Map missing","සිතියම නොමැත","வரைபடம் இல்லை"),"ck3-map-error");
            marker=L(viewport,"","ck3-map-marker");

            var settings=Box(parent,"ck3-team-settings");
            Section(settings,T("DIFFICULTY","දුෂ්කරතාව","சிரமம்"));
            var modes=Box(settings,"ck3-row");
            string[] labels={T("Easy","පහසු","எளிது"),T("Normal","සාමාන්‍ය","சாதாரண"),T("Hard","අපහසු","கடினம்")};
            for(int i=0;i<3;i++)
            {
                int j=i;difficulties[i]=B(modes,labels[i],()=>{
                    difficulty=j;ApplyPreset();
                },"ck3-difficulty");
            }

            var columns=Box(settings,"ck3-team-header");
            L(columns,"","ck3-area");
            L(columns,T("Friends","මිතුරන්","நண்பர்கள்"),"ck3-friend-header");
            L(columns,T("Enemies","සතුරන්","எதிரிகள்"),"ck3-enemy-header");
            BuildCountRow(settings,T("LOCAL","දේශීය","உள்ளூர்"),0);
            worldCounts=BuildCountRow(settings,T("WORLD","විදේශීය","உலகம்"),2);

            var actions=Box(settings,"ck4-team-actions");
            customizeButton=B(actions,"",()=>{
                if(!editingTeams)
                {
                    Array.Copy(appliedCounts,counts,4);
                    editingTeams=true;
                    RefreshCounts();
                }
                else
                {
                    Array.Copy(counts,appliedCounts,4);
                    editingTeams=false;custom=true;
                    RefreshCounts();
                    status.text=T("Custom teams applied to this game.",
                        "මෙම ක්‍රීඩාවට කණ්ඩායම් සැකසුම් යෙදිණි.",
                        "இந்த விளையாட்டில் அணிகள் பயன்படுத்தப்பட்டன.");
                }
            },"ck4-action-link");
            resetTeamButton=B(actions,T("RESET","යළි සකසන්න","மீட்டமை"),
                ApplyPreset,"ck4-action-link");
            L(settings,T("Player is not included in friend totals",
                "මිතුරු ගණනට ක්‍රීඩකයා ඇතුළත් නොවේ",
                "வீரர் நண்பர் எண்ணிக்கையில் சேர்க்கப்படவில்லை"),"ck3-count-note");
        }
        private void RefreshMap()
        {
            if(marker==null)return;
            Vector2 g=spawn[region];
            // Same equirectangular projection used to generate World.png.
            marker.style.left=(g.x+180f)/360f*520f-10f;
            marker.style.top=(90f-g.y)/180f*260f-10f;
            marker.style.backgroundColor=colors[playerColor];
        }
        private VisualElement BuildCountRow(VisualElement p,string title,int first)
        {
            var row=Box(p,"ck3-count-row");
            L(row,title,"ck3-area");
            for(int i=first;i<first+2;i++)
            {
                int j=i;
                var group=Box(row,"ck3-counter");
                decrease[j]=B(group,"−",()=>ChangeCount(j,-1),"ck3-step");
                countLabels[j]=L(group,"0","ck3-count");
                countLabels[j].AddToClassList(j%2==0?"ck3-friend":"ck3-enemy");
                increase[j]=B(group,"+",()=>ChangeCount(j,1),"ck3-step");
            }
            return row;
        }
        private void ApplyPreset()
        {
            editingTeams=false;custom=false;
            for(int i=0;i<4;i++)counts[i]=appliedCounts[i]=Presets[difficulty,i];
            RefreshCounts();
            if(status!=null)status.text="";
        }
        private void ChangeCount(int i,int delta)
        {
            if(!editingTeams||(i>=2&&!foreignExpansion))return;
            int first=i<2?0:2, max=i<2?MaxLocal:MaxWorld;
            int other=first+(i==first?1:0);
            counts[i]=Mathf.Clamp(counts[i]+delta,0,max-counts[other]);
            RefreshCounts();
        }
        private void RefreshCounts()
        {
            for(int i=0;i<3;i++)difficulties[i].EnableInClassList("ck3-active",i==difficulty);
            for(int i=0;i<4;i++)
            {
                int first=i<2?0:2,max=i<2?MaxLocal:MaxWorld;
                bool available=i<2||foreignExpansion;
                countLabels[i].text=(available?counts[i]:0).ToString();
                decrease[i].style.display=editingTeams?DisplayStyle.Flex:DisplayStyle.None;
                increase[i].style.display=editingTeams?DisplayStyle.Flex:DisplayStyle.None;
                decrease[i].SetEnabled(editingTeams&&available&&counts[i]>0);
                increase[i].SetEnabled(editingTeams&&available&&counts[first]+counts[first+1]<max);
            }
            worldCounts.SetEnabled(foreignExpansion);
            customizeButton.text=editingTeams?T("APPLY","යොදන්න","பயன்படுத்து"):
                T("CUSTOMIZE","අභිරුචිකරණය","தனிப்பயனாக்கு");
            resetTeamButton.style.display=(editingTeams||custom)?DisplayStyle.Flex:DisplayStyle.None;
        }

        private void BuildWorldSettings()
        {
            var p=Box(parent,"ck3-right");
            Section(p,T("WORLD SETTINGS","ලෝක සැකසුම්","உலக அமைப்புகள்"));
            SelectOption(p,T("Map Size","සිතියමේ ප්‍රමාණය","வரைபட அளவு"),
                new[]{T("Small","කුඩා","சிறிய"),T("Medium","මධ්‍යම","நடுத்தர"),T("Large","විශාල","பெரிய")},()=>mapSize,i=>mapSize=i);
            var landscapeToggle=Toggle(p,T("Sri Lankan Landscape","ශ්‍රී ලාංකික භූ දර්ශනය","இலங்கை நிலப்பரப்பு"),()=>immersiveLandscape,v=>immersiveLandscape=v);
            landscapeToggle.tooltip=T("On: authored island biomes. Off: geographic terrain. Sri Lanka only.",
                "සක්‍රිය: දිවයිනේ භූ දර්ශන. අක්‍රිය: භූගෝලීය සිතියම. ශ්‍රී ලංකාවට පමණි.",
                "இயக்கம்: வடிவமைத்த நிலப்பரப்பு. முடக்கம்: புவியியல் வரைபடம். இலங்கைக்கு மட்டும்.");
            landscapeToggle.style.height=32;landscapeToggle.style.minHeight=32;landscapeToggle.style.marginTop=2;
            SelectOption(p,T("Starting Resources","ආරම්භක සම්පත්","தொடக்க வளங்கள்"),
                new[]{T("Limited","සීමිත","குறைவான"),T("Standard","සාමාන්‍ය","நிலையான"),T("Abundant","බහුල","அதிகமான")},()=>resources,i=>resources=i);
            SelectOption(p,T("Population Limit (per kingdom)","ජනගහන සීමාව (රාජධානියකට)","மக்கள்தொகை வரம்பு"),
                new[]{"50","100","150","200"},()=>populationIndex,i=>populationIndex=i);
            SelectOption(p,T("Game Speed","ක්‍රීඩා වේගය","விளையாட்டு வேகம்"),
                new[]{T("Slow","හෙමින්","மெதுவாக"),T("Normal","සාමාන්‍ය","சாதாரண"),T("Fast","වේගවත්","வேகமாக")},()=>speedIndex,i=>speedIndex=i);
            Toggle(p,T("Natural Events","ස්වාභාවික සිදුවීම්","இயற்கை நிகழ்வுகள்"),()=>naturalEvents,v=>naturalEvents=v);
            Toggle(p,T("Fog of War","ගවේෂණය නොකළ ප්‍රදේශ සඟවන්න","போர் மூடுபனி"),()=>fogOfWar,v=>fogOfWar=v);
            Toggle(p,T("Foreign Expansion","විදේශ ව්‍යාප්තිය","வெளிநாட்டு விரிவாக்கம்"),()=>foreignExpansion,v=>{foreignExpansion=v;RefreshCounts();});
            // An intentionally concise rule description, not a promise of implemented AI.
            var rule=L(p,T("Locked alliances · Overseas attacks unlock after Kingdom Age and first warship",
                "ස්ථිර මිත්‍රත්ව · රාජධානි යුගය සහ පළමු යුධ නැවෙන් පසු විදේශ ප්‍රහාර",
                "நிலையான கூட்டணி · இராச்சிய யுகம் மற்றும் முதல் போர்க்கப்பலுக்குப் பின் வெளிநாட்டு தாக்குதல்"),"ck3-rule");
            rule.style.minHeight=44;rule.style.marginTop=3;rule.style.fontSize=16;
        }

        private void Reset()
        {
            parent.Clear();region=emblem=playerColor=0;
            difficulty=mapSize=resources=speedIndex=1;populationIndex=0;
            custom=editingTeams=false;naturalEvents=foreignExpansion=fogOfWar=immersiveLandscape=true;
            Build();
        }

        private Color SlotColor(int index)
        {
            if(index<colors.Length)return colors[index];
            return Color.HSVToRGB(Mathf.Repeat((index-colors.Length)*0.61803398875f+0.13f,1f),
                index%2==0?0.82f:0.53f,index%3==0?0.70f:0.95f);
        }
        private List<FreeKingdomSlot> BuildRoster()
        {
            var roster=new List<FreeKingdomSlot>();
            var usedNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            usedNames.Add(kingdomName.value.Trim());
            var usedColors=new HashSet<int>{playerColor};
            roster.Add(new FreeKingdomSlot{name=kingdomName.value.Trim(),region=region,regionId=regionId[region],
                relationship="player",human=true,team=1,color=playerColor,
                colorHex="#"+ColorUtility.ToHtmlStringRGB(SlotColor(playerColor))});
            int[] overseas=Enumerable.Range(0,regionId.Length).Where(i=>i!=region)
                .OrderBy(i=>UnityEngine.Random.value).ToArray();
            int enemyTeam=2;
            for(int group=0;group<4;group++)
            {
                int amount=group>=2&&!foreignExpansion?0:appliedCounts[group];
                bool allied=group%2==0;
                for(int j=0;j<amount;j++)
                {
                    int r=group<2?region:overseas[(j+(group==3?2:0))%overseas.Length];
                    string[] available=names[r].Where(n=>!usedNames.Contains(n)).ToArray();
                    string name=available.Length>0?available[UnityEngine.Random.Range(0,available.Length)]:
                        regionEn[r]+" "+(roster.Count+1);
                    usedNames.Add(name);
                    int color=0;while(usedColors.Contains(color))color++;
                    usedColors.Add(color);
                    roster.Add(new FreeKingdomSlot{name=name,region=r,regionId=regionId[r],
                        relationship=allied?"friend":"enemy",team=allied?1:enemyTeam++,
                        color=color,colorHex="#"+ColorUtility.ToHtmlStringRGB(SlotColor(color))});
                }
            }
            return roster;
        }

        private void CreateDraft()
        {
            if(editingTeams)
            {
                status.text=T("Apply team changes before creating the kingdom.",
                    "රාජධානිය සෑදීමට පෙර සැකසුම් යොදන්න.",
                    "இராச்சியத்தை உருவாக்க முன் அணி மாற்றங்களைப் பயன்படுத்து.");
                return;
            }
            if(string.IsNullOrWhiteSpace(kingdomName.value)||string.IsNullOrWhiteSpace(rulerName.value))
            {
                status.text=T("Enter kingdom and ruler names.","රාජධානියේ සහ පාලකයාගේ නම් ඇතුළත් කරන්න.","இராச்சியம் மற்றும் ஆட்சியாளர் பெயரை உள்ளிடவும்.");
                return;
            }
            var draft=new FreeKingdomSetup{
                kingdomName=kingdomName.value.Trim(),rulerName=rulerName.value.Trim(),
                civilization=regionId[region],emblem=emblemIds[emblem],
                spawnId=regionId[region]+"_start_01",longitude=spawn[region].x,latitude=spawn[region].y,
                playerColor=playerColor,difficulty=difficulty,mapSize=mapSize,resources=resources,
                populationLimit=new[]{50,100,150,200}[populationIndex],gameSpeed=speedIndex,
                localFriends=appliedCounts[0],localEnemies=appliedCounts[1],
                worldFriends=foreignExpansion?appliedCounts[2]:0,worldEnemies=foreignExpansion?appliedCounts[3]:0,
                customizedTeams=custom,naturalEvents=naturalEvents,foreignExpansion=foreignExpansion,
                fogOfWar=fogOfWar,immersiveLandscape=regionId[region]=="sri_lanka"&&immersiveLandscape,kingdoms=BuildRoster()
            };
            var manager = GameManager.Instance;
            var session = manager == null ? null : manager.GetComponent<FreeKingdomSession>();
            if (session == null)
            {
                status.text = T("Core systems unavailable", "මූලික පද්ධති නොමැත", "மைய அமைப்புகள் இல்லை");
                return;
            }
            if (!session.TryLaunch(draft, out string error))
            {
                status.text = T("Unable to start kingdom. See Console.",
                    "රාජධානිය ආරම්භ කළ නොහැක. Console බලන්න.",
                    "இராச்சியத்தை தொடங்க முடியவில்லை. Console பார்க்கவும்.");
                Debug.LogWarning("[CEYLON] " + error);
                return;
            }
            status.text = T("Loading world…", "ලෝකය පූරණය වෙමින්…", "உலகம் ஏற்றப்படுகிறது…");
        }
    }
}
