using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static partial class Fieldwork
    {
        public static float RowWidth=>WorldQuery.Grid;
        public static Vector3 Hitch(Vector3 p,float yaw,Implement tool)=>
            p+Quaternion.Euler(0,yaw,0)*Vector3.forward*(tool==Implement.Header?2.14f:-2.14f);

        // Soil keeps its network id through every harvest. Only levelling deletes the site.
        internal static void Clear(Site s)
        {
            s.Kind=SiteKind.Tilled;
            s.Crop=Tool.Rye;
            s.Growth=0;
            s.Watered=false;
        }
        internal static void Sow(Site s,Tool crop)
        {
            Clear(s);
            s.Kind=SiteKind.Plot;
            s.Crop=crop;
        }

        // Retired 0.8 command id. All irrigation now draws from an actual water supply.
        [ServerRpc(Access=Access.Ground|Access.Tractor)]
        internal static RpcResult Flood(RpcContext ctx,int id,int revision)=>
            RpcResult.Reject(Loc.Get("Hoe.Water"));

        public static bool NeedsPass(Site bed,FarmWorks a)=>a.Tool switch
        {
            Implement.Drill=>bed.Kind==SiteKind.Tilled,
            Implement.Header=>bed.Kind==SiteKind.Plot&&bed.Growth>=1,
            Implement.Spreader=>bed.Kind==SiteKind.Plot&&bed.Growth<GameRules.Current.Cultivation.FertilizedGrowth,
            Implement.Tank=>bed.Kind==SiteKind.Plot&&!bed.Watered&&bed.Growth<1,
            _=>false
        };

        // Snap to the nearest laid-out row on either axis. Positive error turns right.
        public static bool Guide(WorldState w,Vector3 at,float yaw,out float aligned,out float error)
        {
            aligned=Round(yaw/90)*90;
            error=0;
            if(w==null||Abs(DeltaAngle(yaw,aligned))>26)return false;
            var a=w.Works;
            if(a.Tool==Implement.Plough)
            {
                var row=new Furrow(aligned,a.Width);
                error=row.Error(at);
                return true;
            }
            var rotation=Quaternion.Euler(0,aligned,0);
            var right=rotation*Vector3.right;
            var forward=rotation*Vector3.forward;
            float best=RowWidth*.93f;
            bool found=false;
            foreach(var s in w.Sites)
            {
                if(s.Kind is not (SiteKind.Plot or SiteKind.Tilled))continue;
                var delta=s.Pos-at;
                float along=Vector3.Dot(forward,delta);
                if(along< -3.8f||along>7f)continue;
                float side=Vector3.Dot(right,delta);
                if(a.Width==2)side-=Sign(side)*RowWidth*.5f;
                if(Abs(side)>=best)continue;
                best=Abs(side);error=side;found=true;
            }
            return found;
        }

        static void Work(WorldState w,Worker p,Site s)
        {
            var a=w.Works;
            switch(a.Tool)
            {
                case Implement.Tank:
                    if(a.Water<=0)return;
                    s.Watered=true;a.Water--;
                    break;
                case Implement.Spreader:
                    if(a.Fertilizer<=0)return;
                    s.Growth=GameRules.Current.Cultivation.FertilizedGrowth;a.Fertilizer--;
                    break;
                case Implement.Drill:
                    if(a.Seed[a.Grain]<=0)return;
                    a.Seed[a.Grain]--;
                    Sow(s,(Tool)a.Grain);
                    a.Sown++;
                    break;
                case Implement.Header:
                    int count=GameRules.Current.Harvest.FieldYield;
                    if(a.BinCount+count>a.BinCapacity)return;
                    a.Bin[(int)s.Crop]+=count;
                    if(s.Crop==Tool.Rye)a.Bin[3]++;
                    a.Harvested+=count;
                    Clear(s);
                    Progression.Earn(w,Discipline.Field,1,p);
                    break;
            }
        }

        internal static void Tick(WorldState w,float dt)
        {
            var a=w.Works;
            if(!a.HasTractor)return;
            var p=TractorActions.TractorDriver(w);
            bool active=p!=null&&a.Lowered&&a.Tool!=Implement.None&&a.Owns(a.Tool)&&p.Pos.y<.22f&&p.Pos.y>-.1f&&p.Hp>0;
            if(!active)
            {
                if(p==null||p.Pos.y>.22f)a.Lowered=false;
                a.LastDriver=0;
                return;
            }
            Vector3 start=a.LastPosition,end=Hitch(p.Pos,p.Yaw,a.Tool);
            a.Duration+=dt;
            bool same=p.Id==a.LastDriver;
            float distance=Vector3.Distance(end,start);
            if(same&&distance<=.001f)return;
            bool sweep=same&&distance<=Min(2,Max(.46f,(a.Duration+.08f)*(a.Speed+1)))&&Abs(DeltaAngle(p.Yaw,a.LastYaw))<=28;
            a.LastDriver=p.Id;a.LastPosition=end;a.LastYaw=p.Yaw;a.Duration=0;
            if(!sweep)return;
            // Sweep the whole distance between substeps, even when inputs arrive in bursts.
            var rot=Quaternion.Euler(0,p.Yaw,0);
            var right=rot*Vector3.right;var forward=rot*Vector3.forward;
            var step=end-start;
            float advance=Vector3.Dot(step,forward);
            if(advance<distance*.55f)return;
            if(a.Tool==Implement.Plough)
            {
                Plough(w,p,start,end);
                return;
            }
            float reach=RowWidth*.5f*a.Width-.01f;
            foreach(var s in w.Sites)
            {
                if(!NeedsPass(s,a))continue;
                var d=s.Pos-start;
                float along=Vector3.Dot(forward,d);
                if(along<-.18f||along>advance+.18f)continue;
                float offset=Vector3.Dot(right,d-step*Clamp01(along/advance));
                if(Abs(offset)<reach)Work(w,p,s);
            }
        }
    }
}
