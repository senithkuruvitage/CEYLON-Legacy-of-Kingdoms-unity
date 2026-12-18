using Ceylon.Core;
using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    // Match-local progression; Free Kingdom begins at the same era for every player.
    internal sealed class FreeKingdomProgression : MonoBehaviour
    {
        private FreeKingdomInventory stock;
        private FreeKingdomConstructionController construction;
        private FreeKingdomGameplayHud hud;
        private int pending;
        private float remaining,durationTotal;
        public int Age {get;private set;}
        public bool Tools {get;private set;}
        public bool Arms {get;private set;}
        public string AgeName=>Age==0?"Settlement Age":Age==1?"Village Age":"Kingdom Age";
        public void Initialize(FreeKingdomInventory resources,FreeKingdomConstructionController builds,FreeKingdomGameplayHud panel)
        {stock=resources;construction=builds;hud=panel;Refresh();}
        private bool Has(FreeKingdomBuildingKind kind)
        {
            foreach(var s in construction.Sites)if(s!=null&&s.Complete&&s.Kind==kind)return true;
            return false;
        }
        public void Advance()
        {
            if(!Ready())return;
            if(Age>=2){hud.SetStatus("Kingdom Age already reached");return;}
            if(Age==0)
            {
                if(!Has(FreeKingdomBuildingKind.House)||!Has(FreeKingdomBuildingKind.Farm))
                {hud.SetStatus("Complete a House and Farm first");return;}
                Begin(1,100,50,0,20f);
            }
            else
            {
                if(!Has(FreeKingdomBuildingKind.Storehouse)||!Has(FreeKingdomBuildingKind.Barracks))
                {hud.SetStatus("Complete a Storehouse and Barracks first");return;}
                Begin(1,160,0,50,35f);
            }
        }
        public void ResearchTools()
        {
            if(!Ready())return;
            if(Tools||Age<1){hud.SetStatus(Tools?"Harvest tools already researched":"Requires Village Age");return;}
            Begin(2,50,40,0,15f);
        }
        public void ResearchArms()
        {
            if(!Ready())return;
            if(Arms||Age<2){hud.SetStatus(Arms?"Weapon training already researched":"Requires Kingdom Age");return;}
            Begin(3,60,0,30,20f);
        }
        private bool Ready()
        {
            if(stock==null||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return false;
            if(pending!=0){hud.SetStatus("Research queue is busy");return false;}
            return true;
        }
        private void Begin(int task,int f,int w,int g,float duration)
        {
            if(!stock.TrySpend(f,w,0,g)){hud.SetStatus("Not enough research resources");return;}
            pending=task;remaining=duration;durationTotal=duration;Refresh();
        }
        private string TaskName=>pending==1?"Advancing era":pending==2?"Harvest tools":"Weapon training";
        private void Refresh()
        {
            hud.SetAgeProgress(Age,pending==1&&durationTotal>0?1-Mathf.Clamp01(remaining/durationTotal):0);
            hud.SetProgression(AgeName+(pending>0?" • "+TaskName+" "+Mathf.CeilToInt(remaining)+"s":"")+
                (Tools?" • Tools ✓":"")+(Arms?" • Arms ✓":""),
                Age==0?"Advance: 100F 50W":Age==1?"Advance: 160F 50G":"Maximum era",
                Tools?"Tools researched":"Tools: 50F 40W",Arms?"Arms researched":"Arms: 60F 30G");
        }
        private void Update()
        {
            if(pending==0||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing)return;
            int before=Mathf.CeilToInt(remaining);remaining-=Time.deltaTime;
            if(remaining>0){if(before!=Mathf.CeilToInt(remaining))Refresh();return;}
            string message=TaskName+" completed";
            if(pending==1){Age++;message=AgeName+" reached";}
            else if(pending==2)Tools=true;else Arms=true;
            pending=0;Refresh();hud.SetStatus(message);Debug.Log("[CEYLON] "+message);
        }
    }
}
