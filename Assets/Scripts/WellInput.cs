using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        int usingWell;
        float predictedDepth;
        bool predictedWet;
        bool hauling,gripping;
        float previousGrip,turnRemainder,creak,winchLock,sendTurnAt;
        Vector3 wellPos;
        void WellState(WorldState w,Worker p)
        {
            if(usingWell==p.WellId)return;
            usingWell=p.WellId;
            gripping=hauling=false;turnRemainder=creak=sendTurnAt=0;
            if(usingWell==0){
                ui.HideWell();Resume();Teleport(p);visual.Impulse(.28f);
                if(p.Water==Farm.WaterCapacity)sound.Water();
                return;
            }
            predictedDepth=p.Depth;predictedWet=p.FullBucket;
            wellPos=Farm.FindSite(w,usingWell).Pos;
            walk=swing=0;art.HidePreview();art.HideHands=false;
            winchLock=Time.unscaledTime+.25f;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        void WellView()
        {
            var eye=wellPos+new Vector3(2.98f,2.02f,-1.72f);
            var aim=wellPos+new Vector3(.74f,1.36f,-.012f);
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
            cam.fieldOfView=42;
        }
        Vector2 WinchPixel(Vector3 point)
        {
            var screen=cam.WorldToViewportPoint(point);
            return new Vector2(screen.x*Screen.width,screen.y*Screen.height);
        }
        void Pump(Worker p,Keyboard keys,Mouse mouse,float dt)
        {
            WellView();
            if(keys!=null&&Time.unscaledTime>=winchLock&&(keys.eKey.wasPressedThisFrame||keys.escapeKey.wasPressedThisFrame)){
                session.Do(new FarmCommand{Action=Verb.Cancel});return;
            }
            var axis=WinchPixel(FarmLevel.CrankPin(wellPos));
            var grip=WinchPixel(FarmLevel.Handle(wellPos,session.Host?p.Depth:predictedDepth));
            float turn=0;
            if(mouse!=null){
                Vector2 pos=mouse.position.ReadValue();
                Vector2 radius=pos-axis;
                float angle=Atan2(radius.x,radius.y)*Rad2Deg;
                if(mouse.leftButton.wasPressedThisFrame&&Vector2.Distance(pos,grip)<Screen.height*.12f){
                    gripping=true;previousGrip=angle;
                }
                if(!mouse.leftButton.isPressed)gripping=false;
                if(gripping){
                    float step=DeltaAngle(previousGrip,angle);
                    if(radius.magnitude>Screen.height*.048f&&Abs(step)<96)turn=step;
                    previousGrip=angle;
                }
            }
            if(keys!=null)turn+=((keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0))*dt*306;
            if(!session.Host&&turnRemainder*turn<0)SendTurn();
            turnRemainder+=turn;
            int degrees=Clamp((int)turnRemainder,-90,90);
            // Bundle small steps on a guest without losing the last degrees when the mouse stops.
            if(degrees!=0&&(session.Host||Time.unscaledTime>=sendTurnAt||Abs(degrees)==90||turn==0))SendTurn();
            if(!session.Host){
                // The guest owns this winch exclusively. Animate locally between
                // snapshots. Only the host can fill the can and finish the interaction.
                p.Depth=Clamp(predictedDepth+(int)turnRemainder,0,Farm.WellTurns);
                p.FullBucket=predictedWet;
            }
            if(p.FullBucket&&!hauling){hauling=true;sound.Water();visual.Impulse(.35f);}
            if(p.WellId>0)ui.TurnWell(p,WinchPixel(FarmLevel.Handle(wellPos,p.Depth)),gripping);
        }
        void SendTurn(){
            int degrees=Clamp((int)turnRemainder,-90,90);
            if(degrees==0)return;
            sendTurnAt=Time.unscaledTime+.04f;
            turnRemainder-=degrees;
            predictedDepth=Clamp(predictedDepth+degrees,0,Farm.WellTurns);
            predictedWet|=predictedDepth==Farm.WellTurns;
            session.Do(new FarmCommand{Action=Verb.Winch,Target=degrees});
            creak+=Abs(degrees);
            if(creak>=96){creak-=96;sound.Creak();}
        }
    }

    public sealed partial class StationUI
    {
        RectTransform cistern,knob;
        Image travel;
        Text wellDirection,wellAmount;
        public void HideWell(){Remove(ref cistern);}
        public void TurnWell(Worker p,Vector2 grip,bool held){
            if(!cistern){
                cistern=Fill(Canvas,"Ворот");
                var panel=Box(cistern,0,-30,608,114,Soot,BC).rectTransform;
                Bevel(panel,608,114);
                Icon(panel,14,20,14,32);
                wellDirection=Label(panel,"",63,14,400,30,23,Amber,true);
                wellAmount=Label(panel,"",459,14,127,30,19,Paper,true,TextAnchor.MiddleRight);
                Box(panel,24,56,560,10,Ink);
                travel=Box(panel,24,56,1,10,Amber);
                Center(Rect(panel,"Помощь",304,91,1,1),"ЛКМ   Ведите ручку по кругу    •    D / A   Крутить    •    E   Выйти",15,Paper);
                knob=Rect(cistern,"Рукоятка",0,0,1,1,Mid);
                for(int j=0;j<4;j++){
                    float x=j%2==0?-1:1,y=j<2?-1:1;
                    Box(knob,x*23,y*27,12,3,Paper,Mid);Box(knob,x*27,y*23,3,12,Paper,Mid);
                }
            }
            bool up=p.FullBucket;
            float f=p.Depth/Farm.WellTurns;
            wellDirection.text=up?"A    Против часовой   •   Поднять":"D    По часовой   •   Опустить";
            wellDirection.color=travel.color=up?Sky:Amber;
            travel.rectTransform.sizeDelta=new Vector2(560*(up?1-f:f),10);
            wellAmount.text=(up?"С водой":"Пустое")+"  "+RoundToInt((up?1-f:f)*100)+"%";
            knob.anchoredPosition=Vector2.Scale(grip/new Vector2(Screen.width,Screen.height)-Vector2.one*.5f,Canvas.rect.size);
            knob.localScale=Vector3.one*(held?.73f:1+.07f*Sin(Time.unscaledTime*5));
        }
    }
}
