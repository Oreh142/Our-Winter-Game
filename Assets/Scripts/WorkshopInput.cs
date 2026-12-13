using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        int buildingTable;
        public void ResetTableTool()
        {
            if(buildingTable!=0)art?.HidePreview();
            buildingTable=0;
        }
        internal void StartTable(int type)
        {
            Resume();
            buildingTable=type;
            art.HideHands=false;
            uiRefresh=0;
        }
        string TablePlacement(WorldState w,Worker p)
        {
            if(buildingTable==0)return null;
            if(p.Flying||p.Tractor||p.Seat!=0||Farm.Guided(p))
            {
                ResetTableTool();return null;
            }
            var m=Mouse.current;
            if(m?.rightButton.wasPressedThisFrame==true){ResetTableTool();return "";}
            var eye=cam.transform;
            if(eye.forward.y>-.08f)
            {
                art.HidePreview();return "Наведите на поле    ·    ПКМ   Отмена";
            }
            var tile=Farm.Snap(eye.position-eye.forward*(eye.position.y/eye.forward.y));
            var cmd=new FarmCommand{Action=Verb.BuildTable,Target=buildingTable,Point=tile};
            bool valid=Farm.Preview(w,p.Id,cmd);
            if((tile-p.Pos).sqrMagnitude<42)art.PreviewTable(buildingTable,tile,valid);
            else art.HidePreview();
            if(valid&&m?.leftButton.wasPressedThisFrame==true)
            {
                session.Do(cmd);sound.Click();ResetTableTool();uiRefresh=0;return "";
            }
            return (valid?"ЛКМ    ":"")+Farm.Hint(w,p.Id,cmd)+"    ·    ПКМ   Отмена";
        }
        string TableHint(WorldState w,Worker p,Site table)
        {
            var use=new FarmCommand{Action=Verb.Use,Target=table.Id};
            if(!Farm.Preview(w,p.Id,use))return Farm.Hint(w,p.Id,use);
            bool fixedTable=Farm.PublicTable(w,table);
            if(Keyboard.current?.eKey.wasPressedThisFrame==true||Mouse.current?.rightButton.wasPressedThisFrame==true)
            {
                sound.Click();ui.OpenTable(table.Id);
            }
            else if(!fixedTable&&Keyboard.current?.rKey.wasPressedThisFrame==true)
                session.Do(new FarmCommand{Action=Verb.Remove,Target=table.Id});
            return "E    "+Farm.TableName(table.Table)+(fixedTable?"":"    ·    R   Разобрать");
        }
    }

    public sealed partial class StationUI
    {
        int activeTable;
        float workRefresh;
        Text workStatus,workHint,workWallet,workLevel,workFee;
        readonly Text[] workTotals=new Text[7],workFactors=new Text[8];
        readonly Button[] makePart=new Button[8],buildBench=new Button[4],deploy=new Button[2];
        static readonly string[] supplyName={"Дерево","Железо","Доски","Рамы","Пластины","Приводы","Лунник"};
        static readonly int[] supplyIcon={9,10,21,22,23,24,2};
        static readonly int[] resultIcon={0,21,22,23,24,3,4,2};

        public void ToggleWorkshop()
        {
            if(page==Page.Workshop)game.Resume();
            else if(page==Page.None||page==Page.Recipes)OpenTable(0);
        }

        internal void OpenTable(int id)
        {
            activeTable=id;
            workRefresh=0;
            int current=Farm.FindSite(game.Play.World,id)?.Table??0;
            var tr=Sheet(Page.Workshop,"МАСТЕРСКАЯ",654,1096);
            workStatus=Label(tr,"",322,22,490,42,17,Sky,true);
            Icon(tr,15,833,27,32);workWallet=Label(tr,"",875,22,143,42,18,Amber,true);
            for(int i=0;i<7;i++)
            {
                int x=34+148*i;
                Icon(tr,supplyIcon[i],x,98,43);
                Label(tr,supplyName[i],x+48,94,91,22,13,Muted);
                workTotals[i]=Label(tr,"",x+48,114,91,26,18,Paper,true);
            }
            for(int t=1;t<=3;t++)
            {
                int type=t;
                bool chosen=current==t;
                var tone=t==1?Amber:t==2?Sky:C(0xff8151);
                int x=34+(t-1)*347;
                var col=Box(tr,x,157,334,317,chosen?C(0x293f3f):C(0x1f2e31)).rectTransform;
                Bevel(col,334,317);
                Box(col,0,0,334,4,tone);
                Box(col,13,16,28,26,tone);
                Label(col,t.ToString(),13,15,28,26,17,Ink,true,TextAnchor.MiddleCenter);
                Label(col,Farm.TableName(t),53,13,266,30,19,Paper,true);
                int first=t==1?1:t==2?3:5;
                for(int j=0;j<(t==3?3:2);j++)
                {
                    int code=first+j,y=54+j*85;
                    Box(col,13,y,308,1,C(0x4c5b55));
                    Icon(col,resultIcon[code],12,y+9,42);
                    Label(col,Farm.WorkProduct(code),62,y+10,162,36,16,Paper,true);
                    workFactors[code]=Label(col,"",14,y+50,313,23,13,Muted);
                    makePart[code]=ButtonAt(col,chosen?"СОЗДАТЬ":"К СТОЛУ",224,y+11,96,33,
                        ()=>Produce(code),chosen,13).GetComponent<Button>();
                }
                if(t<3)
                {
                    Box(col,14,230,305,63,C(0x112126,.56f));
                    Label(col,t==1?"На поливалку нужно 6 досок.\nНа маяк нужно 8 досок.":
                        "Сначала сделайте пластины.\nНа привод уйдут ещё 2 доски.",24,230,280,63,15,Muted);
                }
                buildBench[t]=ButtonAt(tr,"ПОСТАВИТЬ СВОЙ СТОЛ",x,486,334,38,()=>game.StartTable(type),false,14).GetComponent<Button>();
            }
            workFee=Label(tr,"",34,529,1028,23,14,Muted);
            Box(tr,34,561,1028,1,C(0x607067));
            workHint=Label(tr,"",34,571,666,28,16,Amber,true);
            workLevel=Label(tr,"",34,601,667,25,14,Muted);
            for(int i=0;i<2;i++)
            {
                Tool selected=i==0?Tool.Sprinkler:Tool.Beacon;
                deploy[i]=ButtonAt(tr,"",696+i*187,578,179,46,()=>{
                    game.Select(selected);game.Resume();
                },true,14).GetComponent<Button>();
            }
            WorkshopTick(game.Play.World);
        }
        void Produce(int code)
        {
            game.Play.Do(new FarmCommand{Action=Verb.Produce,Target=activeTable,Count=(byte)code});
            workRefresh=0;
        }
        static string NextStage(Workshop a)
        {
            if(a.Sprinklers+a.Beacons>0)return "Выберите установку справа и поставьте её на поле клавишей E";
            if(a.Frames==0)return a.Boards<4?"I   Нарежьте доски. На поливалку уйдёт 3 дерева и 1 железо.":
                "I   Соберите раму. Оставьте ещё две доски для привода.";
            if(a.Drives>0)return "III   Рама и привод готовы. Можно собрать поливалку.";
            if(a.Boards<2)return "I   Для привода нужны ещё две доски.";
            return a.Plates<2?"II   Обработайте железо на слесарном столе.":"II   Из пластин и досок соберите привод.";
        }
        public void WorkshopTick(WorldState w)
        {
            if(page!=Page.Workshop||game.Play?.Me==null||!workStatus||Time.unscaledTime<workRefresh)return;
            workRefresh=Time.unscaledTime+.1f;
            var p=game.Play.Me;
            var a=w.Workshop;
            var table=Farm.FindSite(w,activeTable);
            bool open=table!=null&&Farm.Preview(w,p.Id,new FarmCommand{Target=activeTable});
            workStatus.text=open?"В работе    /    "+Farm.TableName(table.Table):
                activeTable==0?"Рецепты    /    E у нужного стола":"Станок недоступен";
            workWallet.text=w.Money+" руб.";
            for(int i=0;i<7;i++)
                workTotals[i].text=(i switch{
                    0=>w.Wood,1=>w.Iron,2=>a.Boards,3=>a.Frames,4=>a.Plates,5=>a.Drives,_=>w.Harvest[2]
                }).ToString();
            for(int code=1;code<=7;code++)
            {
                bool here=open&&table.Table==Farm.RecipeTable(code);
                bool craft=here&&Farm.Preview(w,p.Id,new FarmCommand{Action=Verb.Produce,Target=activeTable,Count=(byte)code});
                EnableRecipe(makePart[code],craft);
                workFactors[code].text=Farm.WorkCost(w,code);
                workFactors[code].color=craft?Sky:here?Amber:Muted;
            }
            bool canBuild=w.Wood>=2&&w.Iron>=1&&!p.Flying&&!p.Tractor&&p.Seat==0&&p.Hp>0;
            for(int n=1;n<=3;n++)EnableRecipe(buildBench[n],canBuild);
            for(int i=0;i<2;i++)
            {
                int stock=i==0?a.Sprinklers:a.Beacons;
                deploy[i].GetComponentInChildren<Text>().text=(i==0?"ПОЛИВАЛКА":"МАЯК")+"   ×"+stock;
                EnableRecipe(deploy[i],stock>0&&!p.Flying&&!p.Tractor&&p.Seat==0);
            }
            workFee.text="Три бесплатных стола стоят слева от колодца. Дополнительный стол стоит 2 дерева и 1 железо.";
            workHint.text=NextStage(a);
            workLevel.text=$"Сеть   {a.Rank}/3    ·    Каждый уровень даёт поливалкам и маякам +0,5 м к радиусу.";
        }
    }
}
