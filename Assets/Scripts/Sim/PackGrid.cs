using System;
using UnityEngine;

namespace Vysota
{
    public static partial class Farm
    {
        // Aggregate stocks drive the economy. Slots are the brigade's persistent layout.
        // Low nibble is the item id; zero means empty. 1..7 are weighed goods, 8 is
        // fertilizer, 9..11 are seed packets and 12..15 are workshop components.
        // Component storage is shared with the workshop and has no cargo weight.
        public const int PackColumns=8, PackSlots=24, PackKinds=15;
        public static int StackKind(int slot)=>slot&15;
        public static int StackCount(int slot)=>slot>>4;
        public static int StackLimit(int kind)=>kind<=7?8:999999;
        static int Stack(int kind,int n)=>n>0?(n<<4)|kind:0;

        // This path is also called on every simulation tick. No allocations once
        // initialized, and no writes to the layout if quantities haven't changed.
        public static void SyncPack(WorldState w)
        {
            if(w.Slots==null||w.Slots.Length!=PackSlots)
            {
                var fresh=new int[PackSlots];
                if(w.Slots!=null) Array.Copy(w.Slots,fresh,Math.Min(PackSlots,w.Slots.Length));
                w.Slots=fresh;
            }
            var a=w.Slots;
            Span<int> delta=stackalloc int[PackKinds+1] {
                0,w.Harvest[0],w.Harvest[1],w.Harvest[2],w.Wood,w.Iron,
                w.SmallFish,w.BigFish,w.Fertilizer,w.Seeds[0],w.Seeds[1],w.Seeds[2],
                w.Workshop.Boards,w.Workshop.Frames,w.Workshop.Plates,w.Workshop.Drives
            };
            // Spend from the last stack first, preserving the player's front row.
            for(int i=0;i<a.Length;i++)
            {
                if(a[i]==0)continue;
                int kind=StackKind(a[i]);
                if(kind==0||kind>PackKinds){a[i]=0;continue;}
                int count=Math.Max(0,Math.Min(StackCount(a[i]),Math.Min(StackLimit(kind),delta[kind])));
                delta[kind]-=count;
                int valid=Stack(kind,count);
                if(valid!=a[i])a[i]=valid;
            }
            for(int kind=1;kind<=PackKinds;kind++)
            {
                if(delta[kind]<=0)continue;
                int limit=StackLimit(kind);
                for(int i=0;i<a.Length&&delta[kind]>0;i++)
                {
                    if(StackKind(a[i])!=kind)continue;
                    int count=StackCount(a[i]),add=Math.Min(limit-count,delta[kind]);
                    a[i]=Stack(kind,count+add);
                    delta[kind]-=add;
                }
                while(delta[kind]>0)
                {
                    int at=Array.IndexOf(a,0);
                    if(at<0)at=GatherLooseStack(a);
                    if(at<0)break; // malformed over-capacity save, normalized by FitPack
                    int add=Math.Min(limit,delta[kind]);
                    a[at]=Stack(kind,add);
                    delta[kind]-=add;
                }
            }
        }

        // A player can split the last unit of free space into many small stacks.
        // Free just one cell for the new drop without sorting other items.
        static int GatherLooseStack(int[] a)
        {
            for(int i=a.Length-1;i>0;i--)
            {
                int kind=StackKind(a[i]),left=StackCount(a[i]),limit=StackLimit(kind);
                if(left==limit)continue;
                for(int j=0;j<i;j++)
                {
                    if(StackKind(a[j])!=kind)continue;
                    int here=StackCount(a[j]),take=Math.Min(limit-here,left);
                    a[j]=Stack(kind,here+take);
                    left-=take;
                    a[i]=Stack(kind,left);
                    if(left==0)return i;
                }
            }
            return -1;
        }

        // Both packed cell values are exact integers in a float. Compare just these
        // two on the host so unrelated simultaneous moves can both succeed.
        public static FarmCommand StackMove(WorldState w,int from,int to,bool half=false)
        {
            var cmd=new FarmCommand{Action=Verb.PackMove,Target=-1};
            if((uint)from>=PackSlots||(uint)to>=PackSlots||w.Slots?.Length!=PackSlots)return cmd;
            cmd.Target=from|(to<<8)|(half?1<<16:0);
            cmd.Point=new Vector3(w.Slots[from],w.Slots[to],0);
            return cmd;
        }

        public static string MoveStack(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            if(p==null||p.Hp<=0)return "Рюкзак недоступен";
            if(act)SyncPack(w);
            int from=cmd.Target&255,to=(cmd.Target>>8)&255;
            bool half=(cmd.Target&(1<<16))!=0;
            var a=w.Slots;
            if(cmd.Action!=Verb.PackMove||(uint)cmd.Target>=1<<17||from>=PackSlots||to>=PackSlots||
                from==to||a?.Length!=PackSlots||a[from]==0)return "Выберите другую ячейку";
            if(cmd.Point.x!=a[from]||cmd.Point.y!=a[to])return "Бригада изменила ячейку. Повторите перенос";
            int kind=StackKind(a[from]),n=StackCount(a[from]),other=StackCount(a[to]);
            int take=half?(n+1)/2:n;
            if(half&&n<2)return "Один предмет не разделить";
            if(a[to]!=0&&StackKind(a[to])!=kind)
            {
                if(half)return "Для половины нужна свободная ячейка";
                ok=true;
                if(act)(a[from],a[to])=(a[to],a[from]);
                return act?"":"Поменять местами";
            }
            take=Math.Min(take,StackLimit(kind)-other);
            if(take<=0)return "Стопка полна";
            ok=true;
            if(act)
            {
                a[from]=Stack(kind,n-take);
                a[to]=Stack(kind,other+take);
            }
            return act?"":other>0?"Объединить":half?"Разделить":"Переместить";
        }
    }
}
