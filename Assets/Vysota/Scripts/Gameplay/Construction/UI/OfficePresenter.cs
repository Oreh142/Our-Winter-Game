using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using static Vysota.DeskStyle;

namespace Vysota
{
    public enum OfficeTab { Platform, Warehouse, Exchange, Machines, Sites, Mill, Fish, Kits, Wagon }

    // Static tables contain only immutable catalogue data and localization keys.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class OfficePresenter
    {
        readonly StationUI ui;
        internal OfficeView view;
        readonly Action[] row=new Action[7],task=new Action[4];
        readonly string[] errors=new string[4];
        readonly int[] indexes=new int[5];
        static readonly string[] tabs={"FarmUI.Platform","FarmUI.Warehouse","FarmUI.Market","FarmUI.Machinery","FarmUI.Sites"};
        OfficeTab tab;
        int selected,at,quantity=1,maxQty=1,total;
        float refresh;
        string advice,lastNote;
        float lastAt;
        public Vector3? Destination {get;private set;}
        public string DestinationName {get;private set;}
        public OfficeTab Current=>tab;
        WorldState World=>ui.game.Play.World;
        Worker Player=>ui.game.Play.Me;
        public OfficePresenter(StationUI owner)=>ui=owner;
        public void ResetRoute()=>Destination=null;
        public void Track(Vector3 pos,string name)
        {
            Destination=pos;DestinationName=name;
            ui.game.Resume();
        }
        public void Open(OfficeTab start,int building=0,int selection=0)
        {
            if(!ui.Managing)
            {
                ui.Sheet(StationUI.Page.Office,Loc.Get("FarmUI.Title"));
                view=(OfficeView)ui.view;
                for(int i=0;i<view.Tabs.Length;i++)
                {
                    int j=i;ui.BindButton(view.Tabs[i],Loc.Get(tabs[i]),()=>Switch((OfficeTab)j,0,indexes[j]));
                }
                BindList(view.Desk);
                BindList(view.Bay);
                BindBay();
                ui.BindButton(view.Planner,"",()=>ui.WorkshopScreen.Catalog());
                ui.BindButton(view.Next,">",()=>Pick((selected/7+1)*7));
                ui.BindButton(view.Previous,"<",()=>Pick((selected/7-1)*7));
                var changes=new[]{-5,-1,1,5,0};
                for(int i=0;i<5;i++)
                {
                    int change=changes[i];
                    ui.BindButton(view.Steps[i],change==0?Loc.Get("FarmUI.All"):change>0?"+"+change:change.ToString(),()=>
                    {
                        quantity=change==0?maxQty:Clamp(quantity+change,1,maxQty);
                        Refresh();
                    });
                }
            }
            Switch(start,building,selection);
        }
        void BindList(OfficeBody body)
        {
            for(int i=0;i<body.Rows.Length;i++)
            {
                int j=i;ui.BindButton(body.Rows[i],"",()=>row[j]?.Invoke());
            }
            for(int i=0;i<body.Tasks.Length;i++)
            {
                int j=i;ui.BindButton(body.Tasks[i],"",()=>task[j]?.Invoke());
            }
        }
        public bool Back()
        {
            if(tab==OfficeTab.Kits||tab==OfficeTab.Wagon){Switch(OfficeTab.Machines,0,indexes[(int)OfficeTab.Machines]);return true;}
            if(tab<OfficeTab.Mill)return false;
            Switch(OfficeTab.Sites,0,indexes[(int)OfficeTab.Sites]);
            return true;
        }
        void Switch(OfficeTab page,int id=0,int choice=0)
        {
            tab=page;at=id;
            bool machines=page is OfficeTab.Machines or OfficeTab.Kits;
            if(machines)OpenBay();
            else CloseBay();
            comparing=false;
            view.Footer.margin=machines?new Vector4(216,0,0,0):Vector4.zero;
            view.Desk.Panel.gameObject.SetActive(!machines);
            view.Bay.Panel.gameObject.SetActive(machines);
            selected=Max(0,choice);
            if(tab==OfficeTab.Machines)indexes[(int)tab]=selected;
            quantity=1;lastAt=0;
            Refresh();
        }
        void Pick(int i)
        {
            comparing=false;
            selected=Clamp(i,0,Max(0,total-1));
            if((int)tab<indexes.Length)indexes[(int)tab]=selected;
            quantity=1;lastAt=0;Refresh();
        }
        public void Tick()
        {
            if(!ui.Managing||!view)return;
            var scroll=ui.game.Inputs.Vector(Control.ScrollWheel).y;
            if(Abs(scroll)>.01f&&total>7)Pick(selected+(scroll>0?-1:1));
            if(Time.unscaledTime>=refresh)Refresh();
            if(bay!=null)Turntable();
        }
        void Refresh()
        {
            var w=World;var p=Player;
            if(!view||!ui.Managing||p==null)return;
            refresh=Time.unscaledTime+.165f;
            view.Materials.text=bay!=null?Money(w.Money):Loc.Format("FarmUI.Stored",w.Trade.Used,w.Trade.Capacity)+"     "+Wallet(w,p);
            view.Status.text=Clock(w);
            int main=tab switch{OfficeTab.Kits or OfficeTab.Wagon=>3,>=OfficeTab.Mill=>4,_=>(int)tab};
            for(int i=0;i<5;i++)view.Tabs[i].image.color=main==i?Active:Neutral;
            Caption(view.Planner,ui.Key(Control.Planner)+"   "+Loc.Get("Simple.Catalog"),Head,p.Activity==0);
            Array.Clear(row,0,row.Length);Array.Clear(task,0,task.Length);Array.Clear(errors,0,errors.Length);
            advice=null;
            maxQty=1;view.Quantity.gameObject.SetActive(false);
            view.Progress.rectTransform.sizeDelta=new Vector2(0,5);
            view.GaugeBack.enabled=false;
            view.Scale.text="";
            view.Footer.text="";
            switch(tab)
            {
                case OfficeTab.Platform:Platform(w,p);break;
                case OfficeTab.Warehouse:case OfficeTab.Exchange:Trade(w,p);break;
                case OfficeTab.Sites:Sites(w,p);break;
                case OfficeTab.Machines:Machines(w,p);break;
                case OfficeTab.Kits:Kits(w,p);break;
                case OfficeTab.Wagon:Wagon(w,p);break;
                case OfficeTab.Mill:Mill(w,p);break;
                case OfficeTab.Fish:Fish(w,p);break;
            }
            for(int i=0;i<7;i++)view.Rows[i].gameObject.SetActive(row[i]!=null);
            for(int i=0;i<4;i++)view.Tasks[i].gameObject.SetActive(task[i]!=null);
            view.Tip.color=StationUI.Muted;
            if(Time.unscaledTime<lastAt){view.Tip.text=lastNote;view.Tip.color=StationUI.Amber;}
            else
            {
                view.Tip.text=advice??"";
                var pointer=ui.game.Inputs.PointerPosition;
                for(int i=0;i<4;i++)if(!string.IsNullOrEmpty(errors[i])&&
                    RectTransformUtility.RectangleContainsScreenPoint((RectTransform)view.Tasks[i].transform,pointer,ui.Canvas.GetComponent<Canvas>().worldCamera))
                    {view.Tip.text=errors[i];view.Tip.color=StationUI.Amber;break;}
            }
            if((int)tab<indexes.Length)indexes[(int)tab]=selected;
        }

        void List(string name,string columns,int count,string hint=null)
        {
            total=count;selected=Clamp(selected,0,Max(0,count-1));
            int first=selected/7*7;
            view.Category.text=name;view.Columns.text=columns;
            view.Next.gameObject.SetActive(first+7<total);view.Previous.gameObject.SetActive(first>0);
            view.PageNumber.text=hint??(total>7?Loc.Format("FarmUI.Pages",first/7+1,(total+6)/7):"");
        }
        void Row(int i,string title,string info,int icon,bool special=false)
        {
            int j=i-selected/7*7;
            if((uint)j>=7)return;
            row[j]=()=>Pick(i);
            var choice=selected==i;
            var body=view.Body;
            view.Rows[j].image.color=choice?Chosen:j%2==0?Neutral:Alt;
            body.Selection[j].color=choice?StationUI.Amber:Color.clear;
            body.Stamps[j].sprite=ui.Stamp(icon);
            body.Names[j].text=title;
            body.Metrics[j].text=info;
            body.Metrics[j].color=special?StationUI.Amber:choice?StationUI.Paper:StationUI.Muted;
        }
        void Card(string group,string title,int icon,string text,string help)
        {
            view.Medal.sprite=ui.Stamp(icon);
            view.Kind.text=group;view.Title.text=title;view.Detail.text=text;advice=help;
        }
        void Gauge(string text,float k)
        {
            view.GaugeBack.enabled=true;view.Scale.text=text;view.Progress.rectTransform.sizeDelta=new Vector2(403*Clamp01(k),5);
        }
        void Amount(int max)
        {
            maxQty=Max(1,Min(GameRules.Current.Harvest.MaxOrder,max));
            quantity=Clamp(quantity,1,maxQty);
            view.Quantity.gameObject.SetActive(true);
            view.Amount.text=quantity.ToString();
            for(int i=0;i<5;i++)view.Steps[i].interactable=i<2?quantity>1:quantity<maxQty;
        }
        void Button(int i,string title,Action run,bool hot=false,bool enabled=true)
        {
            task[i]=run;Caption(view.Tasks[i],title,hot?Active:Head,enabled);
        }
        void Run(IServerCall command)
        {
            var r=FarmCommands.Evaluate(World,Player.Id,command);
            if(r.Allowed)ui.game.Play.Do(command);
            else {lastNote=r.Hint;lastAt=Time.unscaledTime+3;ui.Toast(r.Hint);}
            refresh=0;
        }
        void Command(int i,string title,IServerCall request,bool hot=false)
        {
            var r=FarmCommands.Evaluate(World,Player.Id,request);
            if(!r.Allowed)errors[i]=r.Hint;
            Button(i,title,()=>Run(request),hot,r.Allowed);
        }
        void Route(int i,Vector3 goal,string title)
        {
            Button(i,Loc.Get("FarmUI.Show")+"   "+Distance(Player,goal),()=>Track(goal,title));
        }
        void Bottom(string text)=>view.Footer.text=text;
        static int ItemIcon(ItemId id)=>Items.Get(id).Icon;
    }
}
