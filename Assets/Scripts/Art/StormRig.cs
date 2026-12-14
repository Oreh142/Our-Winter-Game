using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        // The lanes are reused for every salvo. One renderable switches from
        // its warning glyph to its comet, or carries an empty green gate.
        sealed class StormRig
        {
            public Transform root, field, halo, shield;
            public MeshFilter crown;
            public readonly MeshFilter[] cells=new MeshFilter[StormCombat.MaxStormLanes];
            public readonly StormCombat.StormLane[] lanes=new StormCombat.StormLane[StormCombat.MaxStormLanes];
            public readonly Quaternion[] rotations=new Quaternion[StormCombat.MaxStormLanes];
            public Mesh rocket, cue, gap, pass;
            public int phase, serial=-1, count;
            public float time;
            public ulong spent;
        }

        static int Flame(int phase) => phase==1?0xff9523:phase==2?0xff427c:0xff3022;

        // An enamel toy with a star-shaped tip, pennant fins and a broken
        // comet tail. The hot colours stay readable against both snow and soil.
        static void Comet(Weave m,int phase)
        {
            int color=Flame(phase);
            int shell=phase==1?Vermilion:phase==2?0xa52c80:Root;
            Vector3 Z(float x)=>Vector3.forward*x;
            m.Rod(Z(-.28f),Z(.16f),.107f,.155f,Wax,7,215);
            m.Rod(Z(-.186f),Z(-.09f),.128f,.146f,shell,7,152);
            m.Rod(Z(.07f),Z(.16f),.15f,.171f,Ink,7,80);
            m.Rod(Z(.16f),Z(.33f),.184f,.09f,color,7,255);
            m.Rod(Z(.33f),Z(.45f),.092f,0,Lamp,7,255);
            m.Rod(Z(-.37f),Z(-.225f),.152f,.123f,shell,7,179);
            m.Rod(Z(-.43f),Z(-.37f),.17f,.16f,Lamp,7,255);
            for(int j=0;j<4;j++)
            {
                float a=j*Mathf.PI*.5f;
                var arm=V(Mathf.Cos(a),Mathf.Sin(a),0);
                m.Quad(arm*.095f+Z(-.025f),arm*.293f-Z(.273f),arm*.30f-Z(.496f),arm*.10f-Z(.351f),color,241,true);
                m.Face(arm*.095f+Z(-.025f),arm*.293f-Z(.273f),arm*.225f-Z(.244f),Wax,255,true);
                m.Face(arm*.101f+Z(.25f),arm*.262f+Z(.198f),arm*.124f+Z(.138f),color,255,true);
                m.Face(arm*.122f-Z(.43f),arm*.049f-Z(.43f),arm*.074f-Z(.98f+j*.11f),color,255,true);
            }
            m.Rod(Z(-.434f),Z(-.66f),.128f,.104f,Wax,6,255);
            m.Rod(Z(-.66f),Z(-1.12f),.105f,0,color,5,252);
            m.Rod(Z(-1.16f),Z(-1.49f),.048f,0,Lamp,4,255);
            m.Rod(Z(-1.55f),Z(-1.78f),.025f,0,color,4,255);
        }

        const int GateLight=0x40ffba;

        static void FlightMark(Weave m,bool gap)
        {
            // Normalised +Z is stretched to the length of the clear run.
            int color=gap?GateLight:Vermilion;
            for(int i=0;i<11;i++)
            {
                float z=i/11f;
                if(gap)
                {
                    float r=.245f;
                    var p=V(0,.009f,z+.04f);
                    m.Quad(p+V(-r,0,0),p+V(0,0,.024f),p+V(r,0,0),p+V(0,0,-.024f),color,251);
                    m.Quad(p+V(-.108f,.006f,0),p+V(0,.006f,.01f),p+V(.108f,.006f,0),p+V(0,.006f,-.01f),Sea,173);
                    continue;
                }
                m.Quad(V(-.034f,0,z),V(-.034f,0,z+.05f),V(.034f,0,z+.05f),V(.034f,0,z),color,240);
                m.Face(V(-.166f,0,z+.051f),V(0,0,z+.072f),V(.166f,0,z+.051f),Ember,248);
            }
        }

        static void OpenGate(Weave m)
        {
            m.Band(Vector3.zero,.44f,.081f,GateLight,255,8,true);
            m.Band(Up(.006f),.27f,.059f,Mist,250,4);
            for(int sign=-1;sign<=1;sign+=2)
            {
                var p=V(sign*.404f,0,0);
                m.Rod(p,p+Up(.418f),.047f,.015f,GateLight,4,255);
                m.Rod(p+Up(.50f),p+Up(.58f),.035f,0,Mist,4,255);
            }
        }

        static void StormCrown(Weave m,int phase)
        {
            int color=Flame(phase);
            m.Band(Vector3.zero,1.031f,.035f,color,250,24,true);
            m.Band(Up(.064f),.929f,.014f,Wax,245,16);
            for(int i=0;i<12;i++)
            {
                float a=Mathf.PI*i/6;
                var p=Turn(a);
                float tall=i%4==0?.8f:.32f;
                m.Rod(p-Up(.055f),p+Up(tall),.041f,.026f,color,4,248);
                m.Rod(p+Up(tall),p+Up(tall+.19f),.066f,0,Wax,4,255);
                m.Rod(p-Up(.12f),p-Up(.43f),.049f,0,color,4,247);
                for(int j=0;j<phase;j++)
                {
                    var start=Turn(a+.082f,.86f-j*.131f,.031f);
                    m.Rod(start,Turn(a+.388f,.86f-j*.131f,.046f),.039f,.014f,color,4,249);
                }
            }
        }

        static void ArcShield(Weave m)
        {
            // Segmented cage around the cabin. Gaps leave the silhouette
            // and the ground lanes visible, even at melee distance.
            for(int i=0;i<10;i++)
            {
                float a=i*Mathf.PI*.2f;
                var top=Turn(a,.51f,1.52f);
                var left=Turn(a-.205f,1,.49f);
                var right=Turn(a+.205f,1,.49f);
                var bottom=Turn(a,.86f,-1.15f);
                m.Rod(left,top,.019f,.015f,Pool,4,252);
                m.Rod(right,top,.019f,.015f,Pool,4,252);
                m.Rod(left,bottom,.023f,.012f,0x55baff,4,255);
                m.Rod(right,bottom,.023f,.012f,0x55baff,4,255);
                var p=Turn(a,1,.49f);
                m.Rod(p-Up(.20f),p,.008f,.048f,0x59cdff,5,255);
                m.Rod(p,p+Up(.20f),.048f,0,Mist,5,255);
            }
        }

        StormRig CreateStorm(Puppet v)
        {
            var r=new StormRig {root=Node("Полярная буря",v.root)};
            r.field=Node("Разрывы",r.root);
            r.halo=Part("Венец",r.root,null);
            r.shield=Part("Ледяной щит",r.root,Shape(464,"Щит",ArcShield));
            r.shield.gameObject.SetActive(false);
            r.crown=r.halo.GetComponent<MeshFilter>();
            r.cue=Shape(450,"Сигнальные стрелы",m=>FlightMark(m,false));
            r.gap=Shape(451,"Просвет",m=>FlightMark(m,true));
            r.pass=Shape(452,"Окно",OpenGate);
            for(int i=0;i<r.cells.Length;i++)
            {
                var t=Part("Полярная ракета",r.field,null);
                r.cells[i]=t.GetComponent<MeshFilter>();
                t.gameObject.SetActive(false);
            }
            return r;
        }

        void StormPalette(StormRig r,int phase)
        {
            r.phase=phase;
            r.crown.sharedMesh=Shape(455+phase,"Венец",m=>StormCrown(m,phase));
            r.rocket=Shape(460+phase,"Комета",m=>Comet(m,phase));
        }

        static void ResetPattern(StormRig r,Beast b)
        {
            var s=b.Storm;
            r.serial=s.Serial;
            r.time=s.Clock;
            r.spent=s.Spent;
            r.count=StormCombat.StormLines(s.Phase)*StormCombat.StormWaves(s.Phase);
            for(int i=0;i<r.count;i++)
            {
                r.lanes[i]=StormCombat.StormPath(b,i);
                r.rotations[i]=Quaternion.LookRotation(r.lanes[i].Direction);
            }
            for(int i=r.count;i<r.cells.Length;i++)r.cells[i].gameObject.SetActive(false);
        }

        void DrawStorm(Puppet v,Beast b)
        {
            var s=b.Storm;
            if(s==null)
            {
                if(v.storm!=null)v.storm.root.gameObject.SetActive(false);
                return;
            }
            var r=v.storm??=CreateStorm(v);
            if(!r.root.gameObject.activeSelf)r.root.gameObject.SetActive(true);
            bool closed=StormCombat.StormGuarded(b);
            if(closed!=r.shield.gameObject.activeSelf)
            {
                r.shield.gameObject.SetActive(closed);
                if(!closed)effects.Flurry(v.body.position,Mote.Ion,28,6.4f,3.23f);
            }
            if(closed)
            {
                r.shield.SetPositionAndRotation(v.body.position,v.body.rotation*Quaternion.Euler(0,S(clock*3)*12,0));
                r.shield.localScale=V(2.14f,1,3.69f)*(1+.05f*S(clock*14));
            }
            if(r.phase!=s.Phase)
            {
                if(r.phase!=0)
                {
                    effects.Ripple(b.Pos,5.9f,Mote.BlueRing,.61f);
                    effects.Flurry(v.body.position,Mote.Ion,26,5.7f,4.7f);
                }
                StormPalette(r,s.Phase);
                r.serial=-1;
            }
            if(r.field.gameObject.activeSelf!=s.Active)r.field.gameObject.SetActive(s.Active);
            float size=(s.Active?1.97f:1.04f)+.11f*s.Phase+.105f*S(clock*5);
            r.halo.position=v.body.position+Up(s.Active?2.36f:2.019f);
            r.halo.localScale=V(size,s.Active?1.16f:.58f,size);
            r.halo.localRotation=Quaternion.Euler(0,clock*38+(s.Active?s.Clock*103:0),0);
            if(!s.Active)return;

            if(r.serial!=s.Serial)ResetPattern(r,b);
            float before=r.time;
            // Between network snapshots follow the host clock, with at most
            // one short frame of prediction. Never integrate a separate path.
            r.time=Mathf.Clamp(r.time+Time.deltaTime,s.Clock-.033f,s.Clock+.065f);
            float now=r.time;
            float interval=StormCombat.StormInterval(s.Phase);
            int width=StormCombat.StormLines(s.Phase);
            for(int i=0;i<r.count;i++)
            {
                var lane=r.lanes[i];
                var cell=r.cells[i];
                var t=cell.transform;
                ulong bit=1UL<<i;
                bool gone=(s.Spent&bit)!=0;
                float age=now-lane.Launch;
                float lead=i<width?StormCombat.StormWarning(s.Phase):interval;
                bool show=lane.Length>.01f && !gone && age>=-lead && now<lane.End;
                if(gone && (r.spent&bit)==0)
                {
                    var point=lane.At(s.Clock);
                    effects.Ripple(point,1.17f,Mote.RedRing,.27f);
                    effects.Flurry(point+Up(.53f),Mote.Spark,15,3.36f,2.83f);
                }
                if(t.gameObject.activeSelf!=show)t.gameObject.SetActive(show);
                if(!show)continue;

                if(age<0)
                {
                    var mesh=lane.Gap?r.gap:r.cue;
                    if(cell.sharedMesh!=mesh)cell.sharedMesh=mesh;
                    t.SetPositionAndRotation(lane.Start+Up(.196f),r.rotations[i]);
                    float widthScale=1+.17f*S(16*now)-.48f*Mathf.Clamp01(-age/lead);
                    t.localScale=V(widthScale,1,lane.Length);
                    continue;
                }
                if(i%width==0 && before<lane.Launch)
                {
                    effects.Flurry(v.body.position-Up(1.4f),Mote.Spark,16,4.83f,.87f);
                    effects.Ripple(b.Pos,2.79f,Mote.AmberRing,.34f);
                }
                if(lane.Gap)
                {
                    if(cell.sharedMesh!=r.pass)cell.sharedMesh=r.pass;
                    t.SetPositionAndRotation(lane.At(now)+Up(.195f),r.rotations[i]);
                    t.localScale=Vector3.one;
                }
                else
                {
                    if(cell.sharedMesh!=r.rocket)cell.sharedMesh=r.rocket;
                    float bounce=.625f+.067f*S(now*14+i*2.39f);
                    t.SetPositionAndRotation(lane.At(now)+Up(bounce),
                        r.rotations[i]*Quaternion.Euler(0,0,age*341+i*47));
                    t.localScale=Vector3.one*Mathf.Lerp(.61f,1,age*8);
                }
            }
            r.spent=s.Spent;
        }
    }
}
