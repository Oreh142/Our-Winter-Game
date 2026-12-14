using UnityEngine;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static class IslandPlots
    {
        public static int IslandCount => GameRules.Current.Islands.Count - 1;
        public static float FlightLimit => GameRules.Current.Islands.FlightLimit;

        static IslandDefinition Land(int id) => (uint)id <= IslandCount ? GameRules.Current.Islands.Entry(id) : default;
        public static V IslandCenter(int id)=>new V(Land(id).X,0,Land(id).Z);
        public static float IslandRadius(int id)=>Land(id).Radius;
        public static int IslandPrice(int id)=>Land(id).Cost;
        public static string IslandName(int id)=>Land(id).Name??"Небо";
        public static string IslandBonus(int id)=>Land(id).Perk??"";
        public static V IslandWell(int id)=>id==0?WorldQuery.Well:IslandCenter(id)+new V(-6,0,-3);
        public static V IslandPad(int id)=>id==0?SkyFishing.AirPad:IslandCenter(id)+new V(0,0,-9);
        public static V IslandBay(int id)=>IslandCenter(id)+new V(7.5f,0,-3);

        // XZ only. The visual rim is outside the walkable disk. This also leaves
        // room for suspension, wheels and the player capsule at a tangent.
        public static int IslandAt(V p)
        {
            if(!Farm.Finite(p.x)||!Farm.Finite(p.z)) return -1;
            for(int i=0;i<=IslandCount;i++)
                if(Farm.Near(p,IslandCenter(i),Land(i).Radius-(i==0?.46f:1.4f)))return i;
            return -1;
        }

        public static bool Owned(WorldState w,int id)=>id==0||
            (id>0&&id<=IslandCount&&w!=null&&(w.Islands&(1<<(id-1)))!=0);

        public static bool IslandPlot(WorldState w,V p)
        {
            var a=WorldQuery.Snap(p);
            int id=IslandAt(a);
            if(id<=0||!Owned(w,id)||!Farm.Near(a,IslandCenter(id),IslandRadius(id)-8.5f))return false;
            if(Farm.Near(a,IslandWell(id),3f)||Farm.Near(a,IslandPad(id),4f)||Farm.Near(a,IslandBay(id),3f))return false;
            var padOffset=a-IslandPad(id);
            if(Mathf.Abs(Mathf.Abs(padOffset.x)-4.74f)<1.17f&&Mathf.Abs(padOffset.z+.6f)<1.2f)return false;
            foreach(var s in w.Sites)if(Farm.Near(s.Pos,a,1.35f))return false;
            return true;
        }

        public static float IslandRate(WorldState w,Site s)
        {
            if(s==null || s.Kind!=SiteKind.Plot || w.Islands==0)return 1;
            int id=IslandAt(s.Pos);
            if(!Owned(w,id))return 1;
            return Land(id).CropRates[(int)s.Crop];
        }

        // Work from a local seed so buying in a different order gives the same
        // resources. Leave both ends of the N-S service road free of obstacles.
        static void OpenParcel(WorldState w,int id)
        {
            var land=Land(id);
            var rng=new System.Random(unchecked(w.Seed*397+id*15539));
            Farm.Add(w,SiteKind.Well,IslandWell(id));
            int half=(land.Wood+land.Iron)/2;
            int wood=land.Wood;
            for(int i=0;i<half*2;i++)
            {
                float angle=.54f+(Mathf.PI-1.08f)*(i/2)/(half-1)+((float)rng.NextDouble()-.5f)*.15f;
                float r=land.Radius-7.42f+(float)rng.NextDouble()*.42f;
                var at=IslandCenter(id)+new V((i%2==0?1:-1)*Mathf.Sin(angle),0,Mathf.Cos(angle))*r;
                bool tree=rng.Next(half*2-i)<wood;
                if(tree)wood--;
                Farm.Add(w,tree?SiteKind.Stump:SiteKind.Scrap,at);
            }
        }

        public static string BuyIsland(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            int id=cmd.Target;
            if(id<1||id>IslandCount)return "Выберите участок";
            if(p==null||p.Hp<=0)return "Дождитесь возвращения";
            if(Owned(w,id))return "Участок уже наш";
            int price=IslandPrice(id);
            if(w.Money<price)return "Не хватает "+(price-w.Money)+" руб.";
            ok=true;
            if(!act)return "Купить  ·  "+IslandName(id)+"  ·  "+price+" руб.";
            w.Money-=price;
            w.Islands|=1<<(id-1);
            OpenParcel(w,id);
            Forestry.SeedGrove(w,id);
            Farm.Announce(w,"Участок наш  ·  "+IslandName(id)+"  ·  "+IslandBonus(id));
            return w.Notice;
        }
    }
}
