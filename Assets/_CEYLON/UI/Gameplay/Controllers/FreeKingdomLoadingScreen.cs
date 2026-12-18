using System;
using System.Collections;
using Ceylon.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Owns a separate topmost panel that lives on the persistent core.
    public sealed class FreeKingdomLoadingScreen : IDisposable
    {
        private GameObject host;
        private PanelSettings settings;
        private VisualElement root, fill;
        private Label status, percent;
        private VisualElement bottom;
        private Image backdrop;
        private bool generating, disposed;
        private float progress;
        private readonly string language;
        private static readonly Color Gold = new Color32(224,185,109,255);
        private static readonly Color Ivory = new Color32(246,230,190,255);
        private static readonly Color Dark = new Color32(20,17,13,255);

        public FreeKingdomLoadingScreen(Transform owner, FreeKingdomSetup setup)
        {
            language=LocalizationManager.Instance == null ? "en" : LocalizationManager.Instance.CurrentLanguage;
            var source=UnityEngine.Object.FindAnyObjectByType<UIDocument>();
            settings = source != null && source.panelSettings != null
                ? UnityEngine.Object.Instantiate(source.panelSettings)
                : ScriptableObject.CreateInstance<PanelSettings>();
            settings.name="Free Kingdom Loading Panel";
            settings.sortingOrder=1000;
            settings.targetTexture=null;
            host=new GameObject("[CEYLON Loading Screen]");
            host.SetActive(false);
            host.transform.SetParent(owner,false);
            var doc=host.AddComponent<UIDocument>();
            doc.panelSettings=settings;
            host.SetActive(true);
            root=doc.rootVisualElement;
            if(root==null)
            {
                Dispose();
                throw new InvalidOperationException("Loading UI root could not be initialized.");
            }
            try
            {
                Build(setup);
                GameEvents.LoadingProgress+=OnSceneProgress;
            }
            catch
            {
                Dispose();
                throw;
            }
        }
        private string T(string en,string si,string ta)
        {
            if(language!=null && language.StartsWith("si",StringComparison.OrdinalIgnoreCase))return si;
            if(language!=null && language.StartsWith("ta",StringComparison.OrdinalIgnoreCase))return ta;
            return en;
        }
        private static Length P(float v)=>new Length(v,LengthUnit.Percent);
        private static void Fill(VisualElement e)
        {
            e.style.position=Position.Absolute;
            e.style.left=0;e.style.top=0;e.style.right=0;e.style.bottom=0;
        }
        private static void Border(VisualElement e,Color color,float width=1)
        {
            e.style.borderLeftColor=color;e.style.borderRightColor=color;
            e.style.borderTopColor=color;e.style.borderBottomColor=color;
            e.style.borderLeftWidth=width;e.style.borderRightWidth=width;
            e.style.borderTopWidth=width;e.style.borderBottomWidth=width;
        }
        private static Label Text(VisualElement parent,string text,float size,Color color)
        {
            var label=new Label(text);
            label.style.fontSize=size;label.style.color=color;
            label.style.whiteSpace=WhiteSpace.Normal;
            label.style.unityTextAlign=TextAnchor.MiddleCenter;
            label.style.marginLeft=0;label.style.marginRight=0;
            parent.Add(label);
            return label;
        }
        private void Build(FreeKingdomSetup setup)
        {
            Fill(root);
            root.style.backgroundColor=Dark;
            backdrop=new Image { scaleMode=ScaleMode.ScaleAndCrop,pickingMode=PickingMode.Ignore };
            Fill(backdrop);
            // Dedicated original artwork for every Free Kingdom civilization.
            backdrop.image=Resources.Load<Texture2D>("FreeKingdom/Loading/Ceylon_FreeKingdom_Loading");
            if(backdrop.image==null)
                Debug.LogWarning("[CEYLON] Free Kingdom loading artwork missing.");
            backdrop.style.opacity=.05f;
            root.Add(backdrop);
            var veil=new VisualElement { pickingMode=PickingMode.Ignore };
            Fill(veil);
            veil.style.backgroundColor=new Color(0,0,0,.32f);
            root.Add(veil);

            var header=new VisualElement { pickingMode=PickingMode.Ignore };
            header.style.position=Position.Absolute;
            header.style.left=0;header.style.right=0;header.style.top=P(6);
            header.style.alignItems=Align.Center;
            root.Add(header);
            var title=Text(header,"CEYLON",64,Ivory);
            title.style.unityFontStyleAndWeight=FontStyle.Bold;
            Text(header,"LEGACY OF KINGDOMS",25,Gold);
            var rule=new VisualElement();
            rule.style.width=280;rule.style.height=1;rule.style.marginTop=14;
            rule.style.backgroundColor=Gold;header.Add(rule);

            bottom=new VisualElement();
            bottom.style.position=Position.Absolute;
            bottom.style.left=P(13);bottom.style.right=P(13);bottom.style.bottom=P(7);
            bottom.style.backgroundColor=new Color(.075f,.06f,.04f,.92f);
            bottom.style.paddingLeft=24;bottom.style.paddingRight=24;
            bottom.style.paddingTop=15;bottom.style.paddingBottom=18;
            Border(bottom,new Color(.58f,.45f,.26f,1));
            root.Add(bottom);
            var kingdom=Text(bottom,setup.kingdomName,28,Ivory);
            kingdom.style.unityFontStyleAndWeight=FontStyle.Bold;
            var row=new VisualElement();
            row.style.flexDirection=FlexDirection.Row;
            row.style.justifyContent=Justify.SpaceBetween;
            row.style.alignItems=Align.Center;
            row.style.marginTop=12;row.style.marginBottom=8;
            bottom.Add(row);
            status=Text(row,T("Loading world scene…","ලෝකය පූරණය වෙමින්…","உலகம் ஏற்றப்படுகிறது…"),20,Ivory);
            status.style.flexShrink=1;status.style.unityTextAlign=TextAnchor.MiddleLeft;
            percent=Text(row,"0%",20,Gold);percent.style.minWidth=60;
            var track=new VisualElement();
            track.style.height=16;track.style.backgroundColor=Dark;
            Border(track,new Color(.56f,.44f,.26f,1));
            bottom.Add(track);
            fill=new VisualElement();
            fill.style.height=P(100);fill.style.width=P(0);fill.style.backgroundColor=Gold;
            track.Add(fill);
        }
        public IEnumerator FadeIn()
        {
            float time=0;
            while(!disposed && time<.25f)
            {
                time+=Time.unscaledDeltaTime;
                backdrop.style.opacity=Mathf.Lerp(.05f,1,Mathf.Clamp01(time/.25f));
                yield return null;
            }
            if(!disposed)backdrop.style.opacity=1;
        }
        private void OnSceneProgress(float value)
        {
            if(!generating)SetProgress(value*.8f);
        }
        private void SetProgress(float value)
        {
            if(disposed)return;
            progress=Mathf.Max(progress,Mathf.Clamp01(value));
            fill.style.width=P(progress*100);
            percent.text=Mathf.RoundToInt(progress*100)+"%";
        }
        public void BeginWorld()
        {
            if(disposed)return;
            generating=true;
            SetProgress(.8f);
            status.text=T("Generating terrain and camera…","භූමිය සහ කැමරාව සකසමින්…","நிலமும் கேமராவும் உருவாகின்றன…");
        }
        public IEnumerator Complete()
        {
            if(disposed)yield break;
            generating=true;SetProgress(1);
            status.text=T("World ready","ලෝකය සූදානම්","உலகம் தயார்");
            yield return null;
            float time=0;
            while(!disposed && time<.35f)
            {
                time+=Time.unscaledDeltaTime;
                root.style.opacity=1-Mathf.Clamp01(time/.35f);
                yield return null;
            }
            Dispose();
        }
        public void ShowFailure(Action returnToMenu)
        {
            if(disposed)return;
            generating=true;
            status.text=T("Could not initialize world. See Console.",
                "ලෝකය සකස් කළ නොහැක. Console බලන්න.",
                "உலகத்தை உருவாக்க முடியவில்லை. Console பார்க்கவும்.");
            var button=new Button(returnToMenu) { text=T("BACK TO MAIN MENU","ප්‍රධාන මෙනුවට","முதன்மை பட்டியலுக்கு") };
            button.style.color=Ivory;button.style.backgroundColor=(Color)new Color32(105,78,39,255);
            button.style.height=48;button.style.marginTop=14;button.style.fontSize=20;
            Border(button,Gold);bottom.Add(button);
        }
        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            GameEvents.LoadingProgress-=OnSceneProgress;
            if(host!=null)
            {
                host.SetActive(false);
                UnityEngine.Object.Destroy(host);
            }
            if(settings!=null)UnityEngine.Object.Destroy(settings);
        }
    }
}
