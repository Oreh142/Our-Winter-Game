using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    sealed partial class Visuals
    {
        static readonly int SeasonId=Shader.PropertyToID("_VysotaSeasons");
        static readonly int GustId=Shader.PropertyToID("_SeasonWind");
        GameObject weather;
        Material flurry,cover;
        Mesh flurryMesh,coverMesh,stepsMesh;
        float windClock;
        int weatherSeed;
        ulong weatherPlayer;
        readonly Vector4[] steps=new Vector4[32];
        int shoe;
        V lastStep;
        bool walking;

        // The calendar is network time. Particle phase and snow prints are local,
        // independent of snapshot cadence, and freeze when a solo game is paused.
        public void Seasons(WorldState w,Worker p,float dt)
        {
            if(!weather)BuildSeasons(w.Layout);
            Vector4 mix=WorldSeasons.SeasonWeights(p==null?null:w);
            Shader.SetGlobalVector(SeasonId,mix);
            float elapsed=p==null?Time.unscaledDeltaTime:dt;
            windClock+=Clamp(elapsed,0,.12f);
            float gust=Sin(windClock*.47f)+Sin(windClock*.81f+.41f)*.43f;
            Shader.SetGlobalVector(GustId,new Vector4(windClock,gust,Motion,p==null?.84f:1));

            // A guest may receive a fresh WorldState object for each snapshot.
            // Keep the trail until the actual player or world changes.
            int worldSeed=w?.Seed??0;
            ulong playerId=p?.Id??0;
            if(weatherSeed!=worldSeed||weatherPlayer!=playerId||p==null&&walking)
            {
                weatherSeed=worldSeed;
                weatherPlayer=playerId;
                System.Array.Clear(steps,0,steps.Length);
                cover.SetVectorArray("_Boots",steps);
                walking=false;
            }
            bool allowed=p!=null&&p.Hp>0&&!p.Flying&&!p.Tractor&&p.Seat==0&&p.RailSeat==0&&
                p.FallTime==0&&p.Pos.y>-.07f&&p.Pos.y<.125f&&mix.x>.24f&&IslandPlots.IslandAt(p.Pos)>=0;
            if(allowed)SnowStep(p.Pos);
            else walking=false;

            var light=new Daylight(p==null?Daylight.Postcard:w?.Time??Daylight.Postcard);
            var winter=new Color(.735f,.807f,.895f);
            var spring=new Color(.75f,.86f,.756f);
            var fall=new Color(.915f,.743f,.547f);
            float adjust=(1-light.Night)*(.76f-.43f*light.Warm);
            Color haze=RenderSettings.fogColor;
            haze=Color.Lerp(haze,winter,adjust*mix.x);
            haze=Color.Lerp(haze,spring,adjust*.6f*mix.y);
            haze=Color.Lerp(haze,fall,adjust*.8f*mix.w);
            haze=Color.Lerp(haze,new Color(.206f,.298f,.45f),mix.x*light.Night*.48f);
            RenderSettings.fogColor=haze;
            float distance=Lerp(130,90,light.Night)+mix.z*10+mix.y*3-mix.x*6;
            RenderSettings.fogEndDistance=distance;
            var linear=haze.linear;
            Shader.SetGlobalVector("_VysotaHaze",new Vector4(linear.r,linear.g,linear.b,1/(distance-10)));
        }

        void SnowStep(V position)
        {
            V delta=position-lastStep;
            delta.y=0;
            if(!walking||delta.sqrMagnitude>5f)
            {
                lastStep=position;
                walking=true;
                return;
            }
            if(delta.sqrMagnitude<.52f*.52f)return;
            V dir=delta.normalized;
            float side=(shoe&1)==0?1:-1;
            V at=position-dir*.25f+new V(dir.z,0,-dir.x)*side*.12f;
            steps[shoe]=new Vector4(at.x,at.z,Atan2(dir.x,dir.z),1+windClock);
            shoe=(shoe+1)%steps.Length;
            lastStep=position;
            cover.SetVectorArray("_Boots",steps);
        }

        void BuildSeasons(FarmLayout layout)
        {
            weather=new GameObject("Seasons");
            cover=new Material(GameConfig.Active.Shaders.SeasonCover){name="Snow Crust and Grass"};
            flurry=new Material(GameConfig.Active.Shaders.SeasonAir){name="Drifting Snow and Leaves"};
            cover.SetVectorArray("_Boots",steps);
            coverMesh=SeasonBeds(layout);
            flurryMesh=SeasonCloud();
            var m=new CountryMesh();
            // The vertex shader places these bootprints using a small ring buffer.
            for(int i=0;i<steps.Length;i++)
            {
                for(int part=0;part<2;part++)
                {
                    V mid=V.forward*(part==0?.066f:-.094f);
                    V right=V.right*(part==0?.069f:.053f);
                    V front=V.forward*(part==0?.081f:.043f);
                    m.Face(mid-right-front,mid-right+front,mid+right+front,mid+right-front,0x66768a,6,i);
                }
            }
            stepsMesh=m.Bake("Boot Print");
            WeatherLayer(coverMesh,cover);
            WeatherLayer(stepsMesh,cover);
            WeatherLayer(flurryMesh,flurry);
        }

        void WeatherLayer(Mesh mesh,Material surface)
        {
            var obj=new GameObject(mesh.name);
            obj.transform.SetParent(weather.transform,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=surface;
            if(mesh==stepsMesh)renderer.localBounds=new Bounds(V.zero,new V(300,6,300));
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }

        void ReleaseSeasons()
        {
            if(weather)weather.SetActive(false);
            Object.Destroy(weather);
            Object.Destroy(flurry);Object.Destroy(cover);
            Object.Destroy(flurryMesh);Object.Destroy(coverMesh);Object.Destroy(stepsMesh);
            Shader.SetGlobalVector(SeasonId,Vector4.zero);
            weatherPlayer=0;
        }

        // One mesh, one draw. The seeds are transformed into drifting billboards
        // in a wrapping world-space volume, so there is no screen-space overlay.
        static Mesh SeasonCloud()
        {
            const int count=4096;
            var rng=new System.Random(1926);
            float U()=>(float)rng.NextDouble();
            V[] pos=new V[count*4];
            Vector2[] uv=new Vector2[pos.Length];
            Vector2[] seed=new Vector2[pos.Length];
            int[] indices=new int[count*6];
            for(int i=0;i<count;i++)
            {
                int j=i*4,k=i*6;
                V p=new V(U(),U(),U());
                var v=new Vector2(U(),U());
                for(int n=0;n<4;n++)
                {
                    pos[j+n]=p;seed[j+n]=v;
                    uv[j+n]=new Vector2(n==1||n==2?1:-1,n>=2?1:-1);
                }
                indices[k]=j;indices[k+1]=j+1;indices[k+2]=j+2;
                indices[k+3]=j;indices[k+4]=j+2;indices[k+5]=j+3;
            }
            var mesh=new Mesh{name="Snow Petals Pollen and Leaves",vertices=pos,uv=uv,uv2=seed,triangles=indices};
            mesh.bounds=new Bounds(V.zero,new V(360,170,360));
            mesh.UploadMeshData(true);
            return mesh;
        }

        static Mesh SeasonBeds(FarmLayout layout)
        {
            var rng=new System.Random(1953);
            var m=new CountryMesh();
            float F(float lo,float hi)=>lo+(hi-lo)*(float)rng.NextDouble();
            void Drift(V p,float size,float height)
            {
                m.Bulb(p,At(size,height,size*.67f),rng.Next(2)==0?0xc8d6e7:0xe1e7ea,7,0,0);
            }
            void Frost(V a,V b,int count)
            {
                m.Beam(a,b,.105f,0xe4edf2,1,.155f);
                for(int j=0;j<count;j++)
                {
                    V top=V.Lerp(a,b,F(.016f,.984f));
                    float r=F(.021f,.061f);
                    V tip=top-V.up*F(.11f,.46f);
                    m.Ring(tip,top,.004f,r,4,rng.Next(3)==0?0xe5f3f5:0x97bdd4,1,false,0,top.y);
                }
            }
            // Snow collects in the lee of the house, on eaves and against posts.
            for(int s=-1;s<=1;s+=2)
            {
                float x=8.5f+s*3.33f;
                Frost(At(x,3.27f,.59f),At(x,3.27f,7.41f),38);
                Frost(At(x,3.29f,.57f),At(8.5f,5.42f,.57f),17);
                for(int j=0;j<9;j++)
                    Drift(At(x,0,F(1.16f,6.74f)),F(.49f,.96f),F(.24f,.71f));
                Drift(At(8.5f+s*2.42f,0,.84f),1.15f,.63f);
                for(int k=0;k<10;k++)
                {
                    Drift(At(s*F(13.93f,14.37f),0,F(-10,-4)),F(.43f,.8f),F(.22f,.61f));
                    Drift(At(s*F(7.38f,11.15f),0,14.25f),F(.33f,.88f),F(.3f,.62f));
                }
            }
            Frost(At(7,2.71f,-.481f),At(10,2.71f,-.481f),20);
            foreach(var well in layout.Wells)
                Frost(well.World(At(-1.17f,2.2f,-.965f)),well.World(At(1.17f,2.2f,-.965f)),13);
            void Blossom(V p)
            {
                V top=p+V.up*F(.21f,.5f);
                m.Beam(p,top,.028f,0x80a341,2);
                int petals=rng.Next(4)==0?0xffb9c0:0xffedbc;
                for(int n=0;n<5;n++)
                {
                    V a=Circle(n*2*PI/5);
                    V side=V.Cross(a,V.up)*.043f;
                    m.Triangle(top,top+a*.1f-side+V.up*.033f,top+a*.1f+side+V.up*.033f,petals,3,120);
                }
                m.Bulb(top+V.up*.033f,V.one*.047f,0xe3a129,4,3,90);
            }
            void Clump(V plant,int j)
            {
                Blossom(plant);
                V q=plant+At(F(-.45f,.35f),.018f,F(-.72f,.14f));
                V length=Circle(F(0,2*PI))*F(.11f,.18f);
                V width=V.Cross(length,V.up)*.55f;
                m.Face(q-length,q-width,q+length,q+width,j%3==0?0xb54d27:0xe89922,4);
            }
            for(int j=0;j<60;j++)
            {
                if(j%2==0)
                {
                    foreach(var well in layout.Wells)
                        Clump(well.World(Circle(F(2.42f,6.45f))*F(1.27f,1.69f)),j);
                }
                else Clump(At(8.5f+(j%4==1?-1:1)*F(1.69f,2.9f),0,F(.18f,.86f)),j);
            }
            for(int i=0;i<54;i++)
            {
                float angle=i*2*PI/54;
                V p=Circle(angle)*F(29.32f,30.67f);
                if(!layout.OnTrack(p,4))Drift(p,F(.76f,1.88f),F(.43f,.94f));
            }

            // Free groups on the margins. Keep the cultivated square and parking
            // lanes clear. These flowers and ground leaves have no colliders.
            for(int k=0;k<720;k++)
            {
                V p=Circle(F(0,2*PI))*F(13,29);
                if(layout.OnTrack(p,4.5f)||System.Linq.Enumerable.Any(layout.Bays,b=>(b.Pos-p).sqrMagnitude<9))continue;
                if(Abs(p.x)<12.8f&&p.z> -10.5f&&p.z<14.8f)continue;
                if(k%3==0)Blossom(p);
                for(int leaf=0;leaf<3;leaf++)
                {
                    float angle=F(0,2*PI);
                    V q=p+Circle(angle)*F(.2f,1.04f)+V.up*.015f;
                    V length=Circle(angle)*F(.075f,.14f);
                    V width=V.Cross(length,V.up)*.54f;
                    m.Face(q-length,q-width,q+length,q+width,rng.Next(2)==0?0xcb5c22:0xe99921,4);
                }
            }
            return m.Bake("Eaves and Meadow");
        }
    }
}
