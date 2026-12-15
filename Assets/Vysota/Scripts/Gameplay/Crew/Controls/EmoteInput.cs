using UnityEngine;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        bool wheelOpen,stickWheel,visitors;
        int wheelChoice;
        Vector2 wheelVector;

        void CloseWheel()
        {
            uiRefresh=0;
            wheelOpen=false;wheelChoice=0;wheelVector=default;
            ui.HudScreen.Wheel(false,0,default,false);
        }

        bool EmoteInput(WorldState w,Worker p,bool play,bool hurt)
        {
            if(visitors!=CapyVisits.Visiting(w))
            {
                visitors=!visitors;
                if(visitors&&play)ui.Toast(Loc.Get("Crew.Capy"));
            }
            if(!play||!CrewEmotes.Available(p)||Interactions.Mode!=null||RescueControls.guided||art.HideHands||hurt)
            {
                if(wheelOpen)CloseWheel();
                if(hurt&&CrewEmotes.Playing(p))session.Do(Requests.PerformEmote(0));
                return false;
            }
            bool moving=Inputs.Vector(Control.Move).sqrMagnitude>.001f||Inputs.Pressed(Control.Jump);
            bool use=Inputs.Pressed(Control.Interact)||Inputs.Pressed(Control.Primary)||Inputs.Pressed(Control.Secondary);
            if(CrewEmotes.Playing(p)&&(!wheelOpen&&use||moving&&CrewEmotes.Dance((EmoteId)p.Emote)))
            {
                session.Do(Requests.PerformEmote(0));
                uiRefresh=0;
            }
            if(!wheelOpen&&Inputs.Pressed(Control.Emotes))
            {
                stickWheel=Inputs.UsingGamepad;
                wheelOpen=true;
                Interactions.Cancel();WorksControls.Hide();art.CancelGrip();swing=0;
                uiRefresh=0;
            }
            if(!wheelOpen)return false;
            if(Inputs.Pressed(Control.Pause)||Inputs.Pressed(Control.Secondary))
            {
                CloseWheel();
                return true;
            }
            // Stick and button often spring back in the same input update.
            bool held=Inputs.Held(Control.Emotes);
            if(!stickWheel)wheelVector=Vector2.ClampMagnitude(wheelVector+Inputs.Vector(Control.Look)/102f,1);
            else if(held)wheelVector=Inputs.Vector(Control.StickLook);
            int next=wheelVector.sqrMagnitude<.055f?0:1+Mathf.FloorToInt(Mathf.Repeat(
                Mathf.Atan2(wheelVector.x,wheelVector.y)*Mathf.Rad2Deg+30,360)/60)%CrewEmotes.Count;
            if(next!=wheelChoice&&next!=0)sound.Click();
            wheelChoice=next;
            if(!held||Inputs.Pressed(Control.Primary))
            {
                if(CrewEmotes.Dance((EmoteId)next)&&(moving||!body.isGrounded))
                    ui.Toast(Loc.Get("Crew.StopMoving"));
                else if(next!=0||p.Emote!=0)
                {
                    if(CrewEmotes.Dance((EmoteId)next)){stride=Vector3.zero;walk=0;}
                    session.Do(Requests.PerformEmote(next));
                }
                CloseWheel();
                uiRefresh=0;
            }
            else ui.HudScreen.Wheel(true,wheelChoice,wheelVector,stickWheel);
            return true;
        }
    }
}
