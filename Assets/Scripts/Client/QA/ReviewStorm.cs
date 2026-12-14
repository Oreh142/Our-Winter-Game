#if VYSOTA_QA
using System.Collections;
using System.IO;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        void StormOverview(string name,Vector3 eye,Vector3 target)
        {
            CameraView(eye,target);
            RenderForTest();
            var tex=new Texture2D(copy.width,copy.height,TextureFormat.RGB24,false);
            var saved=RenderTexture.active;
            RenderTexture.active=copy;
            tex.ReadPixels(new Rect(0,0,copy.width,copy.height),0,0);
            tex.Apply();
            RenderTexture.active=saved;
            File.WriteAllBytes(Path.Combine(output,name+".png"),tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
            Debug.Log("QA frame "+name);
        }

        // Three cuts, one per pattern. The live simulation owns the pattern clock.
        IEnumerator StormFilm()
        {
            yield return new WaitForSecondsRealtime(.6f);
            seed=1978;Begin(Mode.Solo,true,false);
            var w=session.World;
            w.Time=243;w.Orders=w.BossOrder=3;w.Incursion=65;
            StandAt(new Vector3(0,0,-9),0,-3);
            var b=new Beast{Id=++w.NextId,Kind=BeastKind.Leviathan,MaxHp=470,Hp=470,
                Pos=new Vector3(-2,0,4),Yaw=180,Intent=Intent.Recover};
            b.Aim=b.Pos;
            w.Beasts.Add(b);
            art.HideHands=true;
            Time.captureDeltaTime=1f/30;
            RenderForTest();
            var rgb=new Texture2D(copy.width,copy.height,TextureFormat.RGB24,false);
            int count=0;
            using(var stream=File.Create(Path.Combine(output,"storm.rgb")))
            {
                for(int phase=1;phase<=3;phase++)
                {
                    b.Hp=phase==1?470:phase==2?288:124;
                    b.Storm=new LeviathanStorm{Active=true,Phase=phase,Serial=phase};
                    for(int j=0;j<180&&b.Storm.Active;j++)
                    {
                        yield return null;
                        float t=Mathf.Clamp01(b.Storm.Clock/StormCombat.StormEnd(phase));
                        var eye=phase==1?new Vector3(-3+6*t,2.6f+8*t,-11-5*t):
                            phase==2?new Vector3(8-12*t,7.7f,-14.4f):
                            Quaternion.Euler(0,55*t-30,0)*new Vector3(0,18.7f,-15.8f);
                        var aim=phase==1?new Vector3(0,3.25f-t,0):phase==2?new Vector3(0,1.75f,-3.7f):Vector3.back*1.2f;
                        CameraView(b.Pos+eye,b.Pos+aim);
                        RenderForTest();
                        var saved=RenderTexture.active;RenderTexture.active=copy;
                        rgb.ReadPixels(new Rect(0,0,copy.width,copy.height),0,0,false);
                        RenderTexture.active=saved;
                        var data=rgb.GetRawTextureData();
                        stream.Write(data,0,data.Length);count++;
                    }
                    Debug.Log($"QA storm film {phase} frames={count} time={b.Storm.Clock}");
                }
            }
            Time.captureDeltaTime=0;UnityEngine.Object.Destroy(rgb);
            End(false);Application.Quit(count>=390?0:29);
        }

        IEnumerator StormTest()
        {
            yield return new WaitForSecondsRealtime(.63f);
            Begin(Mode.Solo,true,false);
            var w=session.World;
            var p=session.Me;
            w.Time=244;
            w.Orders=3;w.BossOrder=2;w.Dispatch=.14f;
            Select(Tool.Sickle);
            StandAt(new Vector3(-8,0,2.8f),0,-4);
            yield return Until(()=>w.Beasts.Exists(x=>x.Kind==BeastKind.Leviathan && x.Intent==Intent.Windup),"leviathan charge");
            var b=w.Beasts.Find(x=>x.Kind==BeastKind.Leviathan);
            // Isolate the boss from escort damage. Neither the projectile
            // clock nor the hit mask is edited by this recording.
            w.Beasts.RemoveAll(x=>x!=b);
            StandAt(b.Aim+new Vector3(-6,0,-7.7f),38,-4);
            bool PhaseAt(int phase,float at)=>b.Storm!=null && b.Storm.Active && b.Storm.Phase==phase && b.Storm.Clock>=at;
            yield return Until(()=>PhaseAt(1,.52f),"ring warning");
            yield return Snap("115-storm-warning",.07f);
            yield return Until(()=>PhaseAt(1,2.27f),"first volley");
            yield return Snap("116-storm-ring",.03f);
            yield return Until(()=>b.Storm.Spent!=0,"ring hit");
            bool ok=p.Hp==90 && b.Storm.Spent==1;
            Debug.Log("QA storm contact "+p.Hp+" mask="+b.Storm.Spent);

            void HitTo(int hp)
            {
                b.Hp=hp+Combat.Power(session.Me.Pack);
                StandAt(b.Pos+Vector3.back*4,0,0);
                p.AttackCd=0;
                session.Do(new FarmCommand{Action=Verb.Attack,Target=b.Id});
                Debug.Log($"QA storm strike {b.Hp} target={hp} active={b.Storm.Active} phase={b.Storm.Phase} open={b.Storm.Open} at={b.Storm.Clock}");
                ok&=b.Hp==hp;
            }

            HitTo(157);
            StandAt(b.Pos+Vector3.back*10.4f,0,-3);
            yield return Until(()=>PhaseAt(2,.15f),"twin wall");
            var gap=StormCombat.StormPath(b,9);
            var free=gap.Start+gap.Direction*12;
            StandAt(free,Mathf.Atan2(b.Pos.x-free.x,b.Pos.z-free.z)*Mathf.Rad2Deg,-2);
            yield return Until(()=>PhaseAt(2,2.53f),"wall gap");
            yield return Snap("117-storm-wall",.04f);
            yield return Until(()=>PhaseAt(2,3.24f),"first wall cleared");
            ok&=p.Hp==90;
            Debug.Log("QA storm gap "+p.Hp+" mask="+b.Storm.Spent);

            HitTo(139);
            StandAt(b.Pos+new Vector3(-5.1f,0,-9.8f),27,-5);
            yield return Until(()=>PhaseAt(3,1.98f),"rotating arcs");
            yield return Snap("118-storm-vortex",.07f);
            art.HideHands=true;
            yield return Until(()=>PhaseAt(3,2.99f),"three simultaneous waves");
            StormOverview("119-storm-overview",b.Pos+new Vector3(5,18.7f,-15.8f),b.Pos+Vector3.back*1.2f);
            art.HideHands=false;
            int before=w.Money;
            HitTo(0);
            yield return new WaitForSecondsRealtime(.53f);
            ok&=w.Beasts.Count==0 && w.Bosses==1 && w.Money==before+30;
            Debug.Log("QA storm complete ok="+ok+" hp="+p.Hp+" payout="+(w.Money-before));
            End(false);
            Application.Quit(ok?0:28);
        }
    }
}
#endif
