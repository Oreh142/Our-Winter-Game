using UnityEngine;
using UnityEngine.UI;
using LitMotion;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class StationUI
    {
        Text health,water,day,order,goal,command,count,money,legend,bossName,stores,location,death,stats;
        Image life,jar,bossHealth;
        readonly Text[] items=new Text[5];
        readonly Image[] slots=new Image[5];
        readonly Text[] tags=new Text[8];
        RectTransform strip,objective,prompt,bossPanel,wipe;
        readonly Color[] crops={C(0xf3bd51),C(0xff7854),C(0x95dbd9),C(0x86c3e8),C(0xf9e8b1)};
        readonly string[] names={"РОЖЬ","СВЁКЛА","ЛУННИК","ПОЛИВАЛКА","МАЯК"};

        public void Hud()
        {
            Remove(ref home);Remove(ref hud);Remove(ref toast);
            hud=Fill(Canvas,"Смена");
            var vitals=Box(hud,24,22,228,92,Soot).rectTransform;
            Box(vitals,0,0,5,92,Rust);
            day=Label(vitals,"",19,6,203,27,16,Paper,true);
            life=Box(vitals,20,42,115,8,Rust);
            jar=Box(vitals,20,65,115,8,Sky);
            health=Label(vitals,"",145,33,80,26,14,Paper);
            water=Label(vitals,"",145,56,80,26,14,Sky);
            objective=Box(hud,-24,22,448,94,Soot,TR).rectTransform;
            Box(objective,443,0,5,94,Amber);
            count=Label(objective,"",18,7,414,24,14,Amber,true);
            money=Label(objective,"",269,7,153,24,14,Amber,true,TextAnchor.MiddleRight);
            order=Label(objective,"",18,32,414,24,16,Paper,true);
            goal=Label(objective,"",18,58,421,26,14,Muted);
            goal.resizeTextMaxSize=14;goal.resizeTextMinSize=11;goal.resizeTextForBestFit=true;
            goal.horizontalOverflow=HorizontalWrapMode.Wrap;
            bossPanel=Box(hud,0,23,330,65,Soot,TC).rectTransform;
            bossName=Label(bossPanel,"",0,6,325,31,19,Paper,true,TextAnchor.MiddleCenter,TC);
            Box(bossPanel,18,43,294,8,Ink);
            bossHealth=Box(bossPanel,18,43,294,8,Rust);
            bossPanel.gameObject.SetActive(false);
            Box(hud,0,0,7,7,Ink,Mid);Box(hud,0,0,4,4,Paper,Mid);
            strip=Rect(hud,"Инструменты",0,-23,596,55,BC);
            for(int i=0;i<5;i++){
                var t=slots[i]=Box(strip,i*120,0,116,55,Soot);
                Box(t.transform,0,51,116,4,crops[i]);
                Label(t.transform,(i+1).ToString("00"),9,3,31,21,12,crops[i]);
                items[i]=Label(t.transform,names[i],10,22,108,24,15,Paper,true);
            }
            legend=Label(hud,"",0,-84,730,23,15,Paper,false,TextAnchor.MiddleCenter,BC);
            Shadow(legend);
            Shadow(Label(hud,"TAB   Мастерская\nESC   Меню",24,-23,245,53,15,Paper,false,TextAnchor.LowerLeft,BL));
            Shadow(Label(hud,"ЛКМ   Серп\nE   Действие",-24,-23,250,53,15,Paper,false,TextAnchor.LowerRight,BR));
            prompt=Box(hud,0,65,410,37,Soot,Mid).rectTransform;
            command=Center(prompt,"",17,Paper,true);
            location=Label(hud,"",0,0,1,1,14,Amber,true,TextAnchor.MiddleCenter,Mid);
            Shadow(location);
            for(int i=0;i<tags.Length;i++)
                tags[i]=Shadow(Label(hud,"",0,0,1,1,14,Sky,true,TextAnchor.MiddleCenter,Mid));
            wipe=Fill(hud,"Обморок");
            var overlay=wipe.gameObject.AddComponent<Image>();overlay.color=C(0x280e0b,.84f);overlay.raycastTarget=false;
            death=Center(wipe,"",30,Paper,true);
            wipe.gameObject.SetActive(false);
            Fade(hud);
        }
        static Text Shadow(Text label)
        {
            var shadow=label.gameObject.AddComponent<Shadow>();
            shadow.effectDistance=new Vector2(1,-2);shadow.effectColor=C(0x0d1113,.94f);return label;
        }
        public void Pulse(int index)
        {
            if(!slots[index])return;
            var t=slots[index].rectTransform;
            LMotion.Create(1.12f,1f,.19f).WithEase(Ease.OutCubic).Bind(f=>{if(t)t.localScale=Vector3.one*f;});
        }
        public void Refresh(WorldState w,Worker p,string hint)
        {
            string time=w.Phase==Phase.Day?"ДЕНЬ":w.Phase==Phase.Sunset?"ЗАКАТ":"НОЧЬ";
            day.text=$"{time}  {w.Day:00}     {Mathf.FloorToInt(w.Time/60):00}:{Mathf.FloorToInt(w.Time%60):00}";
            health.text="ОЗ  "+p.Hp;
            water.text="ВОДА "+p.Water;
            life.rectTransform.sizeDelta=new Vector2(p.Hp*1.15f,8);
            jar.rectTransform.sizeDelta=new Vector2(p.Water*115f/Farm.WaterCapacity,8);
            goal.text=Farm.Goal(w);order.text=Farm.Order(w);
            count.text=$"СОСТАВ  № {w.Orders+1:000}";money.text=$"{w.Money} РУБ.";
            command.text=hint;
            prompt.gameObject.SetActive(!string.IsNullOrEmpty(hint));
            prompt.sizeDelta=new Vector2(Mathf.Clamp(command.preferredWidth+48,170,810),37);
            int n=(int)game.Selected;
            for(int i=0;i<5;i++){
                items[i].text=names[i]+(i<3?"   "+w.Seeds[i]:"");
                slots[i].color=n==i?C(0x94462b):Soot;
            }
            legend.text=n<3?"Семена   /   "+Farm.Name(game.Selected):Farm.Name(game.Selected)+"   /   "+Farm.Cost(game.Selected);
            if(page==Page.Recipes&&stores){
                stores.text=$"Рожь {w.Harvest[0]}    Свёкла {w.Harvest[1]}    Лунник {w.Harvest[2]}    Дерево {w.Wood}    Железо {w.Iron}    {w.Money} руб.";
                stats.text=$"Подкормка {w.Fertilizer}    Урон {Farm.Power(w)}    Рейсов {w.Orders}    Великанов {w.Bosses}";
            }
            var boss=w.Beasts.Find(b=>Farm.Boss(b.Kind));
            bossPanel.gameObject.SetActive(boss!=null);
            if(boss!=null){
                bossName.text=Farm.Name(boss.Kind).ToUpperInvariant()+"   "+boss.Hp;
                bossHealth.rectTransform.sizeDelta=new Vector2(294f*boss.Hp/boss.MaxHp,8);
            }
            wipe.gameObject.SetActive(p.Hp<=0);
            if(p.Hp<=0)death.text="ВОЗВРАЩЕНИЕ НА ПОЛЕ     "+Mathf.CeilToInt(p.Respawn);
        }
        void Pin(Text tag,Vector3 world,string text)
        {
            Vector3 uv=game.View.WorldToViewportPoint(world);
            bool show=uv.z>1.9f&&uv.x>.075f&&uv.x<.925f&&uv.y>.2f&&uv.y<.818f;
            if(tag.gameObject.activeSelf!=show)tag.gameObject.SetActive(show);
            if(!show)return;
            tag.text=text;
            tag.rectTransform.anchoredPosition=Vector2.Scale(new Vector2(uv.x-.5f,uv.y-.5f),Canvas.rect.size);
        }
        public void Animate(WorldState w,Worker p)
        {
            if(!hud)return;
            bool depot=Farm.Ready(w)&&w.Orders==w.Bosses;
            if(depot||p.Water==0)
                Pin(location,(depot?Farm.Depot:Farm.Well)+Vector3.up*(depot?2.35f:2.93f),depot?"ПОЧТА   /   СДАТЬ ЗАКАЗ":"КОЛОДЕЦ");
            else if(location.gameObject.activeSelf)location.gameObject.SetActive(false);
            int n=0;
            foreach(var other in w.Workers)
                if(other.Id!=p.Id&&other.Hp>0&&n<tags.Length)
                    Pin(tags[n++],other.Pos+Vector3.up*1.96f,other.Name);
            for(;n<tags.Length;n++)if(tags[n].gameObject.activeSelf)tags[n].gameObject.SetActive(false);
        }
        public void SetVisible(bool show)
        {
            if(hud)hud.gameObject.SetActive(show);
            if(!show&&toast)toast.gameObject.SetActive(false);
        }
        public void ToggleCraft()
        {
            if(page==Page.Recipes)game.Resume();
            else if(page==Page.None)Recipes();
        }
        void Recipes()
        {
            var tr=Sheet(Page.Recipes,"МАСТЕРСКАЯ",610,840);
            stores=Label(tr,"",34,92,772,29,17,Paper,true);
            stats=Label(tr,"",34,122,772,25,16,Sky);
            Box(tr,34,162,772,1,C(0x607067));
            string[] desc={"Съесть и вернуть 45 ОЗ","Улучшить все серпы, +9 урона","Ускорить четыре посева","Поливает грядки в радиусе 4,6 м","Отпугивает тварей в радиусе 6 м"};
            for(int i=0;i<5;i++){
                int y=181+66*i; Tool t=(Tool)(i<3?i+5:i);
                Label(tr,Farm.Name(t),34,y,205,29,19,Paper,true);
                Label(tr,Farm.Cost(t),34,y+28,315,25,15,Amber);
                Label(tr,desc[i],307,y,348,52,15,Muted);
                ButtonAt(tr,i<3?"СОЗДАТЬ":"ВЫБРАТЬ",656,y,148,49,()=>{
                    if(t>=Tool.Bread)game.Craft(t);else{game.Select(t);game.Resume();}
                },i<3,15);
            }
            Label(tr,"Выберите постройку и нажмите E над землёй.  R возвращает материалы.",34,530,780,37,16,Muted);
        }
    }
}