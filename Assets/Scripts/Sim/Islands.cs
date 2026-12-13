using UnityEngine;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static partial class Farm
    {
        public const int IslandCount=6;
        public const float FlightLimit=134f;

        // Stable indices are used for the deed mask, map, saved grids and peer commands.
        readonly struct Parcel
        {
            public readonly string Name,Perk;
            public readonly V Center;
            public readonly float Radius;
            public readonly int Cost,Wood,Iron;
            public Parcel(string name,string perk,float x,float z,float radius,int cost,int wood,int iron)
            {
                Name=name;Perk=perk;Center=new V(x,0,z);Radius=radius;
                Cost=cost;Wood=wood;Iron=iron;
            }
        }
        static readonly Parcel[] Parcels={
            new("Усадьба","",0,0,32,0,0,0),
            new("Ветряки","Рожь +75%",-81,-10.5f,19.5f,420,4,2),
            new("Рябиновка","Свёкла +75%",81,-10.5f,21,720,4,2),
            new("Лунная падь","Лунник +75%",-45,69,21,1050,2,4),
            new("Кедровый","8 пней • рост +20%",45,69,22.5f,1380,8,2),
            new("Горельник","8 куч лома • рост +20%",-40.5f,-76.5f,22.5f,1740,2,8),
            new("Плавни","Всё растёт на 45% быстрее",40.5f,-76.5f,24,2300,4,4)
        };
        static Parcel Land(int id)=>(uint)id<=IslandCount?Parcels[id]:default;
        public static V IslandCenter(int id)=>Land(id).Center;
        public static float IslandRadius(int id)=>Land(id).Radius;
        public static int IslandPrice(int id)=>Land(id).Cost;
        public static string IslandName(int id)=>Land(id).Name??"Небо";
        public static string IslandBonus(int id)=>Land(id).Perk??"";
        public static V IslandWell(int id)=>id==0?Well:IslandCenter(id)+new V(-6,0,-3);
        public static V IslandPad(int id)=>id==0?AirPad:IslandCenter(id)+new V(0,0,-9);
        public static V IslandBay(int id)=>IslandCenter(id)+new V(7.5f,0,-3);

        // XZ only. The visual rim is outside the walkable disk. This also leaves
        // room for suspension, wheels and the player capsule at a tangent.
        public static int IslandAt(V p)
        {
            if(!Finite(p.x)||!Finite(p.z)) return -1;
            for(int i=0;i<=IslandCount;i++)
                if(Near(p,Parcels[i].Center,Parcels[i].Radius-(i==0?.46f:1.4f)))return i;
            return -1;
        }

        public static bool Owned(WorldState w,int id)=>id==0||
            (id>0&&id<=IslandCount&&w!=null&&(w.Islands&(1<<(id-1)))!=0);

        public static bool IslandPlot(WorldState w,V p)
        {
            var a=Snap(p);
            int id=IslandAt(a);
            if(id<=0||!Owned(w,id)||!Near(a,IslandCenter(id),IslandRadius(id)-8.5f))return false;
            if(Near(a,IslandWell(id),3f)||Near(a,IslandPad(id),4f)||Near(a,IslandBay(id),3f))return false;
            var padOffset=a-IslandPad(id);
            if(Mathf.Abs(Mathf.Abs(padOffset.x)-4.74f)<1.17f&&Mathf.Abs(padOffset.z+.6f)<1.2f)return false;
            foreach(var s in w.Sites)if(Near(s.Pos,a,1.35f))return false;
            return true;
        }

        public static float IslandRate(WorldState w,Site s)
        {
            if(s==null || s.Kind!=SiteKind.Plot || w.Islands==0)return 1;
            int id=IslandAt(s.Pos);
            if(!Owned(w,id))return 1;
            if(id>=1&&id<=3)return (int)s.Crop==id-1?1.75f:1f;
            return id==6?1.45f:id==4||id==5?1.2f:1;
        }

        // Work from a local seed so buying in a different order gives the same
        // resources. Leave both ends of the N-S service road free of obstacles.
        static void OpenParcel(WorldState w,int id)
        {
            var land=Parcels[id];
            var rng=new System.Random(unchecked(w.Seed*397+id*15539));
            Add(w,SiteKind.Well,IslandWell(id));
            int half=(land.Wood+land.Iron)/2;
            int wood=land.Wood;
            for(int i=0;i<half*2;i++)
            {
                float angle=.54f+(Mathf.PI-1.08f)*(i/2)/(half-1)+((float)rng.NextDouble()-.5f)*.15f;
                float r=land.Radius-7.42f+(float)rng.NextDouble()*.42f;
                var at=land.Center+new V((i%2==0?1:-1)*Mathf.Sin(angle),0,Mathf.Cos(angle))*r;
                bool tree=rng.Next(half*2-i)<wood;
                if(tree)wood--;
                Add(w,tree?SiteKind.Stump:SiteKind.Scrap,at);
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
            SeedGrove(w,id);
            Announce(w,"Участок наш  ·  "+IslandName(id)+"  ·  "+IslandBonus(id));
            return w.Notice;
        }
    }
}
