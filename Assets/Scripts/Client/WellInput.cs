using TMPro;
using Text = TMPro.TMP_Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class WellController
    {
        readonly FarmClient client;
        internal WellController(FarmClient client) => this.client = client;

        internal int usingWell;
        float predictedDepth;
        bool predictedWet;
        internal bool hauling,gripping;
        float previousGrip,turnRemainder,creak,winchLock,sendTurnAt;
        internal Vector3 wellPos;
        internal void WellState(WorldState w,Worker p)
        {
            if(usingWell==p.WellId)return;
            usingWell=p.WellId;
            gripping=hauling=false;turnRemainder=creak=sendTurnAt=0;
            if(usingWell==0){
                client.ui.WellScreen.HideWell();client.Resume();client.Teleport(p);client.visual.Impulse(.28f);
                if(p.Water==WorldQuery.WaterCapacity)client.sound.Water();
                return;
            }
            predictedDepth=p.Depth;predictedWet=p.FullBucket;
            wellPos=WorldQuery.FindSite(w,usingWell).Pos;
            client.walk=client.swing=0;client.art.HidePreview();client.art.HideHands=false;
            winchLock=Time.unscaledTime+.25f;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        void WellView()
        {
            var eye=wellPos+new Vector3(2.98f,2.02f,-1.72f);
            var aim=wellPos+new Vector3(.74f,1.36f,-.012f);
            client.cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
            client.cam.fieldOfView=GameConfig.Active.Camera.Well;
        }
        internal Vector2 WinchPixel(Vector3 point)
        {
            var screen=client.cam.WorldToViewportPoint(point);
            return new Vector2(screen.x*Screen.width,screen.y*Screen.height);
        }
        internal void Pump(Worker p,float dt)
        {
            WellView();
            if(Time.unscaledTime>=winchLock&&(client.Inputs.Pressed(Control.Interact)||client.Inputs.Pressed(Control.Pause))){
                client.session.Do(new FarmCommand{Action=Verb.Cancel});return;
            }
            var axis=WinchPixel(FarmLevel.CrankPin(wellPos));
            var grip=WinchPixel(FarmLevel.Handle(wellPos,client.session.Host?p.Depth:predictedDepth));
            float turn=0;
            {
                Vector2 pos=client.Inputs.Vector(Control.MousePosition);
                Vector2 radius=pos-axis;
                float angle=Atan2(radius.x,radius.y)*Rad2Deg;
                if(client.Inputs.Pressed(Control.Primary)&&Vector2.Distance(pos,grip)<Screen.height*.12f){
                    gripping=true;previousGrip=angle;
                }
                if(!client.Inputs.Held(Control.Primary))gripping=false;
                if(gripping){
                    float step=DeltaAngle(previousGrip,angle);
                    if(radius.magnitude>Screen.height*.048f&&Abs(step)<96)turn=step;
                    previousGrip=angle;
                }
            }
            turn+=((client.Inputs.Held(Control.Right)?1:0)-(client.Inputs.Held(Control.Left)?1:0))*dt*306;
            if(!client.session.Host&&turnRemainder*turn<0)SendTurn();
            turnRemainder+=turn;
            int degrees=Clamp((int)turnRemainder,-90,90);
            // Bundle small steps on a guest without losing the last degrees when the mouse stops.
            if(degrees!=0&&(client.session.Host||Time.unscaledTime>=sendTurnAt||Abs(degrees)==90||turn==0))SendTurn();
            if(!client.session.Host){
                // The guest owns this winch exclusively. Animate locally between
                // snapshots. Only the host can fill the can and finish the interaction.
                p.Depth=Clamp(predictedDepth+(int)turnRemainder,0,WellWinch.WellTurns);
                p.FullBucket=predictedWet;
            }
            if(p.FullBucket&&!hauling){hauling=true;client.sound.Water();client.visual.Impulse(.35f);}
            if(p.WellId>0)client.ui.WellScreen.TurnWell(p,WinchPixel(FarmLevel.Handle(wellPos,p.Depth)),gripping);
        }
        void SendTurn(){
            int degrees=Clamp((int)turnRemainder,-90,90);
            if(degrees==0)return;
            sendTurnAt=Time.unscaledTime+.04f;
            turnRemainder-=degrees;
            predictedDepth=Clamp(predictedDepth+degrees,0,WellWinch.WellTurns);
            predictedWet|=predictedDepth==WellWinch.WellTurns;
            client.session.Do(new FarmCommand{Action=Verb.Winch,Target=degrees});
            creak+=Abs(degrees);
            if(creak>=96){creak-=96;client.sound.Creak();}
        }
    }
}
