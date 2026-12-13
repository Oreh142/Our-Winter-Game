#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        IEnumerator SeasonsTest()
        {
            yield return new WaitForSecondsRealtime(.62f);
            seed=1978;
            Begin(Mode.Solo,true,false);
            yield return Until(()=>session.Me!=null,"season cycle");
            var w=session.World;
            art.HideHands=true;
            StandAt(new Vector3(-1.68f,0,-10.5f),9.5f,4.9f);
            var names=new[]{"96-winter","97-spring","98-summer","99-autumn"};
            for(int i=0;i<4;i++)
            {
                w.Day=1+i*Farm.DaysPerSeason;
                w.Time=106;
                w.Phase=Phase.Day;
                w.Wave=0;
                if(Farm.SeasonIndex(w)!=i||Farm.SeasonDay(w)!=1||Farm.SeasonWeights(w)[i]<.999f)
                {
                    Debug.LogError("QA invalid calendar day "+w.Day);
                    Application.Quit(26);
                    yield break;
                }
                yield return Snap(names[i],.71f);
                w.Day+=Farm.DaysPerSeason-1;
                w.Time=Farm.DayLength-.001f;
                int next=(i+1)%4;
                if(Farm.SeasonDay(w)!=7||Farm.SeasonWeights(w)[next]<.999f)
                {
                    Debug.LogError("QA discontinuity on day "+w.Day);
                    Application.Quit(27);
                    yield break;
                }
            }
            w.Day=29;
            w.Time=Farm.NightAt+31;
            w.Phase=Phase.Night;
            w.Wave=2;
            StandAt(new Vector3(-3.94f,0,-7.28f),19,-12);
            yield return Snap("100-polar-night",.76f);
            Debug.Log("QA four seasons, seven days each, winter rollover "+Farm.SeasonName(w));
            End(false);
            Application.Quit();
        }
    }
}
#endif
