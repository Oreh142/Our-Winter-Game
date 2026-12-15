using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.Dye;

namespace Vysota
{
    public sealed partial class FarmArt
    {
        sealed partial class WorkerRig
        {
            readonly FarmArt owner;
            Transform thumb,pinky;
            float poseClock;
            byte lastPose;

            void ResetSigns()
            {
                lastPose=0;
                if(thumb&&thumb.gameObject.activeSelf)thumb.gameObject.SetActive(false);
                if(pinky&&pinky.gameObject.activeSelf)pinky.gameObject.SetActive(false);
            }

            // The field rig wears mittens. Extend the two fingers from the
            // right glove in model axes, independently of the imported bone roll.
            void Sign(bool call)
            {
                if(!thumb)
                {
                    var glove=owner.Shape(2175,"Glove finger",m=>{
                        m.Rim(0,.115f,.039f,.031f,0x633a29,7);
                        m.Oval(Up(.111f),V(.031f,.035f,.031f),0x805039);
                    });
                    thumb=owner.Part("Thumb",model,glove);
                    pinky=owner.Part("Pinky",model,glove);
                    pinky.localScale=Vector3.one*.83f;
                }
                var hand=model.InverseTransformPoint(wristR.position);
                var axis=model.InverseTransformDirection(wristR.position-elbowR.bone.position).normalized;
                var palm=hand+axis*.09f;
                thumb.localPosition=palm+V(-.03f,.025f,.025f);
                thumb.localRotation=Quaternion.Euler(0,0,call?31:7);
                thumb.gameObject.SetActive(true);
                if(call)
                {
                    pinky.localPosition=palm+V(-.012f,-.015f,.042f);
                    pinky.localRotation=Quaternion.Euler(0,0,143);
                    pinky.gameObject.SetActive(true);
                }
            }

            void Perform(Worker player)
            {
                var id=(EmoteId)player.Emote;
                // Interpolate the phase between snapshots without accumulating drift.
                if(lastPose!=player.Emote||Abs(player.EmoteTime-poseClock)>.21f)poseClock=player.EmoteTime;
                else poseClock=MoveTowards(poseClock,player.EmoteTime,Time.deltaTime*1.45f);
                lastPose=player.Emote;
                float t=poseClock;
                float mix=SmoothStep(0,1,Min(t*4.8f,(CrewEmotes.Duration(id)-t)*4.5f));
                void Arm(bool right,Vector3 point,Vector3 pole)
                {
                    if(right)Reach(upperR.bone,elbowR.bone,wristR,point,pole,mix);
                    else Reach(upperL.bone,elbowL.bone,wristL,point,pole,mix);
                }
                bool sign=mix>.5f&&id is EmoteId.Like or EmoteId.Call;
                if(thumb&&thumb.gameObject.activeSelf&&!sign)thumb.gameObject.SetActive(false);
                if(pinky&&pinky.gameObject.activeSelf&&(!sign||id!=EmoteId.Call))pinky.gameObject.SetActive(false);
                float wave=Sin(t*5);
                switch(id)
                {
                    case EmoteId.Cinema:
                        head.Pose((-15+wave*3)*mix);
                        for(int side=-1;side<=1;side+=2)
                            Arm(side>0,V(side*(.548f+.033f*wave),1.51f+.043f*wave,.134f),V(side,-2,.18f));
                        break;
                    case EmoteId.Salute:
                        head.Pose(-5*mix,-9*mix);
                        Arm(true,V(.256f,1.605f,.267f),V(1,-.57f,.5f));
                        break;
                    case EmoteId.Like:
                        head.Pose((5+6*Sin(t*10))*mix,0,-6*mix);
                        Arm(true,V(.355f,1.285f+.043f*wave,.49f),V(.63f,-1,0));
                        if(mix>.5f)Sign(false);
                        break;
                    case EmoteId.Call:
                        head.Pose(0,6*mix,(-11+3*wave)*mix);
                        Arm(true,V(.363f+.04f*wave,1.404f,.21f),V(1,-1,.21f));
                        if(mix>.5f)Sign(true);
                        break;
                    case EmoteId.Tecktonik:
                    case EmoteId.Gallop:
                        bool gallop=id==EmoteId.Gallop;
                        float beat=t*(gallop?6.65f:7.4f);
                        float sideStep=Sin(beat)*mix,kick=Cos(beat*2)*mix;
                        float hop=Pow(Abs(Sin(beat)),3)*mix;
                        float low=mix-hop;
                        float lift=gallop?.144f*hop:.035f*hop;
                        model.localPosition=V(sideStep*(gallop?.084f:.141f),lift-(gallop?.082f:.045f)*low,0);
                        spine.Pose((gallop?9:1)*mix+kick*5,(gallop?11:22)*sideStep,-sideStep*11);
                        head.Pose(-kick*8,-12*sideStep,sideStep*6);
                        for(int side=-1;side<=1;side+=2)
                        {
                            float stride=Max(0,side*sideStep);
                            float bend=(gallop?45:30)*low+stride*(gallop?51:24);
                            (side==1?thighR:thighL).Pose(-bend*.56f-stride*14,side*10*mix,side*(10*mix+stride*15));
                            (side==1?kneeR:kneeL).Pose(bend);
                            (side==1?footR:footL).Pose(-bend*.44f,side*stride*14);
                            if(gallop)
                            {
                                // Cross the reins in front, then circle one arm overhead.
                                bool loop=side==1&&t%3.8f>1.96f;
                                float arc=loop?SmoothStep(0,1,Min(t%3.8f-1.96f,3.8f-t%3.8f)*5):0;
                                var reins=V(-side*.078f,1.166f-kick*.112f+side*.062f,.434f+side*.029f);
                                var rope=V(.344f+Cos(beat*2)*.256f,1.724f,.108f+.225f*Sin(beat*2));
                                Arm(side>0,Vector3.Lerp(reins,rope,arc),V(side,-1,0));
                            }
                            else
                            {
                                float phase=beat+side*PI*.5f;
                                float orbit=Sin(phase);
                                Arm(side>0,V(side*(.338f+.224f*Cos(phase)),1.371f+.381f*orbit,
                                    .285f+.122f*Cos(phase*2)),V(side,Sin(phase*2),-.24f));
                            }
                        }
                        break;
                }
            }
        }
    }
}
