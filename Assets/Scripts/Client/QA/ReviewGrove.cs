#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        IEnumerator GroveTest()
        {
            yield return new WaitForSecondsRealtime(.63f);
            seed=1978;
            Begin(Mode.Solo,true,false);
            yield return Until(()=>session.Me!=null,"grove worker");
            var w=session.World;
            w.Day=10;w.Time=86;w.Phase=Phase.Day;w.Wave=0;
            var tree=w.Sites.Find(s=>s.Kind==SiteKind.Tree&&s.Pos==Forestry.MeadowBirch);
            if(tree==null){Debug.LogError("QA no meadow birch");Application.Quit(41);yield break;}
            int stock=session.Me.Pack[ItemId.Wood],seedlings=session.Me.Pack[ItemId.Sapling];
            yield return Tap(Key.Digit2);
            var viewpoint=tree.Pos-Vector3.right*2.8f;
            StandAt(viewpoint,90,12);
            yield return Snap("120-grove",.68f);
            InputSystem.QueueStateEvent(reviewMouse,new MouseState().WithButton(MouseButton.Left));
            yield return Until(()=>tree.Cuts>0,"first notch");
            yield return Snap("121-chips",.149f);
            yield return Until(()=>WorldQuery.FindSite(w,tree.Id)==null,"timber harvest");
            InputSystem.QueueStateEvent(reviewMouse,new MouseState());
            if(session.Me.Pack[ItemId.Wood]<=stock||session.Me.Pack[ItemId.Sapling]!=seedlings+1)
            {
                Debug.LogError("QA missing timber or sapling");Application.Quit(42);yield break;
            }
            StandAt(viewpoint,71,-12);
            yield return Snap("122-felling",.69f);

            var at=new Vector3(-7.13f,0,7.38f);
            StandAt(at-Vector3.forward*2.72f,0,31);
            yield return new WaitForSecondsRealtime(.45f);
            yield return Tap(Key.N);
            yield return Snap("123-grove-placement",.48f);
            yield return Tap(Key.E);
            Site Young()=>w.Sites.Find(s=>s.Kind==SiteKind.Tree&&(s.Pos-at).sqrMagnitude<.55f);
            yield return Until(()=>Young()!=null,"free placement");
            var planted=Young();
            if(planted.Pos==WorldQuery.Snap(planted.Pos)||session.Me.Pack[ItemId.Sapling]!=seedlings)
            {
                Debug.LogError("QA aligned tree or wrong price");Application.Quit(43);yield break;
            }
            // Advance the actual host growth loop, leaving terrain and tree
            // reconciliation to the next regular game frame.
            Farm.Tick(w,17);
            session.Me.Pitch=16;
            yield return Snap("124-sapling",.62f);
            Farm.Tick(w,Forestry.TreeSeconds);
            yield return Until(()=>planted.Growth>=1,"mature tree");
            Debug.Log($"QA grove complete +{session.Me.Pack[ItemId.Wood]-stock} timber, saplings={session.Me.Pack[ItemId.Sapling]}, regrown at {planted.Pos}");
            End(false);Application.Quit();
        }
    }
}
#endif
