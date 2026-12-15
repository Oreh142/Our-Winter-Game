using System.Linq;
using Vysota.Net;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static partial class HarvestChecks
    {
        static void Plough()
        {
            var w=Farmstead(out var p,out var q);
            var a=w.Works;
            const int tool=(int)Implement.Plough;
            int fee=Machinery.Cost(tool);
            var home=TractorActions.TractorHome;
            void Request(MachineAction op,int value,bool success=true)=>Act(w,p,Machinery.Request(w,op,value),success);
            p.Pos=q.Pos=home+V.left*3;
            Request(MachineAction.Buy,tool,false);
            Request(MachineAction.Buy,0);
            Request(MachineAction.Select,tool,false);
            Request(MachineAction.Select,Machinery.Cart,false);
            Request(MachineAction.Buy,Machinery.LastProduct+1,false);
            q.Pos=new V(0,0,-39);
            Act(w,q,Machinery.Request(w,MachineAction.Buy,tool),false);
            w.Money=fee-1;
            Request(MachineAction.Buy,tool,false);
            w.Money=500;
            var buy=Machinery.Request(w,MachineAction.Buy,tool);
            Act(w,p,buy);
            q.Pos=home+V.right*3;
            Act(w,q,buy,false);
            Request(MachineAction.Buy,tool,false);
            Check(fee>0&&w.Money==500-fee&&a.Owns(Implement.Plough)&&a.Tool==Implement.None&&
                !a.HasCart&&!a.Owns(Implement.Drill)&&!a.Owns((Implement)5),"separate plough key");
            Request(MachineAction.Select,tool);
            Act(w,p,Requests.Tractor(default));
            int Count()=>w.Sites.Count(s=>s.Kind is SiteKind.Tilled or SiteKind.Plot);
            void Park(){p.Pos=home;Farm.Tick(w,.12f);}
            var start=new V(-2.05f,0,-39);
            void Move(V hitch,float yaw=90,float dt=.09f)
            {
                p.Yaw=yaw;
                p.Pos=hitch-Fieldwork.Hitch(V.zero,yaw,a.Tool);
                Farm.Tick(w,dt);
            }
            void Pass(V begin,V forward,float yaw,int steps=18)
            {
                Move(begin,yaw);
                Request(MachineAction.Lower,1);
                for(int n=0;n<=steps;n++)Move(begin+forward*(n*.23f),yaw);
                Request(MachineAction.Lower,0);
            }
            Check(Fieldwork.Guide(w,start+V.back*.13f,88,out float yaw,out float error)&&yaw==90&&
                Abs(error+.13f)<.001f,"guide on untouched ground");
            Move(start);
            Request(MachineAction.Select,0,false);
            Move(start+V.right*2);
            Check(Count()==0,"raised plough");
            Request(MachineAction.Lower,1);
            Move(start+V.right*2,90,.53f);
            for(int n=1;n<=12;n++)Move(start+V.right*(2-n*.21f));
            Move(start+V.right*7);
            Move(start,270);
            Check(Count()==0,"stationary, reverse, warp and sharp turn");
            Request(MachineAction.Lower,0);
            Pass(start,V.right,90);
            var beds=w.Sites.Where(s=>s.Kind==SiteKind.Tilled).OrderBy(b=>b.Pos.x).ToArray();
            Check(beds.Length==3&&beds.Select(b=>b.Pos.x).SequenceEqual(new[]{-1.5f,0,1.5f})&&
                beds.All(b=>b.Pos.z==-39&&b.Id>0),"continuous plough on grid "+beds.Length);
            int last=w.NextId;
            Pass(start,V.right,90);
            Check(w.NextId==last&&Count()==3,"repeat over tilled");
            q.Pos=beds[1].Pos+V.back*1.6f;
            Hold(w,q,ItemId.RyeSeed);
            Act(w,q,Requests.Use(beds[1].Id,Tool.Rye,beds[1].Pos));
            Hold(w,q,ItemId.Hoe);
            Act(w,q,Requests.Remove(beds[0].Id,beds[0].Pos));
            Check(Count()==2,"hoe can erase tractor bed");
            Pass(new V(2.05f,0,-39),V.left,270);
            Check(Count()==3&&WorldQuery.FindSite(w,beds[0].Id)==null&&beds[1].Kind==SiteKind.Plot&&
                beds[1].Crop==Tool.Rye&&WorldQuery.FindSite(w,beds[2].Id)==beds[2],"opposite pass protects crops");
            Park();
            Request(MachineAction.Upgrade,(int)Kit.Wide);
            var wide=start+V.forward*2.25f;
            Pass(wide,V.right,90);
            Check(Count()==9&&w.Sites.Count(b=>b.Kind==SiteKind.Tilled&&b.Pos.z==-37.5f)==3&&
                w.Sites.Count(b=>b.Kind==SiteKind.Tilled&&b.Pos.z==-36)==3,"two adjacent rows "+Count());
            RoundTrip(w,"plough and prepared soil");
            Park();
            Request(MachineAction.Buy,(int)Implement.Drill);
            Request(MachineAction.Select,(int)Implement.Drill);
            Request(MachineAction.Fill,0);
            Pass(wide,V.right,90);
            Check(Count()==9&&a.Sown==6,"drill follows wide plough");
            Park();
            Request(MachineAction.Select,tool);
            Request(MachineAction.Guide,0);
            Pass(new V(-.75f,0,-37.9f),V.forward,0,16);
            Check(Count()==11&&a.Sown==6,"manual crossing preserves planted beds "+Count());
            Check(!Fieldwork.OpenForPlough(w,home)&&!Fieldwork.OpenForPlough(w,WorldQuery.Depot)&&
                !Fieldwork.OpenForPlough(w,new V(0,0,100))&&!Fieldwork.OpenForPlough(w,w.Sites.First(s=>s.Kind==SiteKind.Tree).Pos),
                "protect yard, platform, rim and trees");
            for(int quarter=0;quarter<4;quarter++)
            {
                var row=new Fieldwork.Furrow(quarter*90,2);
                var x=row.Cell(V.zero,1,0);
                var y=row.Cell(V.zero,1,1);
                Check(WorldQuery.Snap(x)==x&&WorldQuery.Snap(y)==y&&Abs(V.Distance(x,y)-Fieldwork.RowWidth)<.001f,
                    "cardinal row "+quarter);
                var turn=new Fieldwork.Furrow(quarter*90+180,2);
                Check(turn.Cell(V.zero,-1,1)==x&&turn.Cell(V.zero,-1,0)==y&&Abs(row.Error(V.zero)+turn.Error(V.zero))<.001f,
                    "same pair after a U-turn "+quarter);
            }
            // Leave only one space for a two-share pass. The second blade must stop at the cap.
            int cap=IslandPlan.Rules.MaxBeds;
            for(int i=Count();i<cap-1;i++)
                w.Sites.Add(new Site{Id=++w.NextId,Kind=SiteKind.Tilled,Pos=new V(i%26-13,0,i/26+8)*1.5f});
            Check(Fieldwork.FreeBeds(w)==1,"preview stops at last available cell");
            Pass(new V(-2.05f,0,-34.9f),V.right,90);
            Check(Fieldwork.BedsFull(w)&&Count()==cap,"shared bed limit");
            UnityEngine.Debug.Log("Vysota Plough passed | paid fitting, lift, reversal, continuous furrows, hoe, wide seed and save");
        }
    }
}
