using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        sealed class RailRig
        {
            public Transform root, arms, legs;
            public readonly RailSide[] sides={new RailSide(-1),new RailSide(1)};
        }

        sealed class RailSide
        {
            public readonly int sign;
            public Transform sleeve, cuff, glove, thigh, shin, boot;
            public MeshFilter hand;
            public Mesh closed, open;
            public bool released;
            public RailSide(int sign){this.sign=sign;}
        }

        RailRig railView;
        Camera railCamera;
        static bool OnRail(Worker p)=>p.RailSeat!=0 || p.FallTime>0;
        static float Ramp(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

        RailRig MakeRailRig(Transform parent,bool firstPerson)
        {
            var rig=new RailRig {root=Node(firstPerson?"Срыв":"У поручня",parent)};
            rig.arms=Node("Хват",rig.root);
            rig.legs=Node("Сапоги",rig.root);
            foreach(var limb in rig.sides)
            {
                int s=limb.sign, key=s<0?434:436;
                limb.closed=Shape(key,"Хват",m=>Grasp(m,s,false));
                limb.open=Shape(key+1,"Открытая ладонь",m=>Grasp(m,s,true));
                limb.glove=Part("Рукавица",rig.arms,limb.closed);
                limb.hand=limb.glove.GetComponent<MeshFilter>();
                limb.sleeve=Part("Плечо",rig.arms,Shape(430,"Плечо",HangingShoulder));
                limb.cuff=Part("Предплечье",rig.arms,Shape(431,"Предплечье",HangingCuff));
                var mat=firstPerson?skin:fabric;
                limb.thigh=Part("Брюки",rig.legs,Shape(432,"Брюки",HangingThigh),default,mat);
                limb.shin=Part("Голенище",rig.legs,Shape(433,"Голенище",HangingShin),default,mat);
                limb.boot=Part("Сапог",rig.legs,Shape(s<0?438:439,"Сапог",m=>Shoe(m,s)),default,mat);
            }
            return rig;
        }

        Puppet MakeHanging(Worker p)
        {
            var v=new Puppet {
                root=Node("На подножке",stage,p.Pos),
                phase=(p.Id%53)*.803f
            };
            v.rail=MakeRailRig(v.root,false);
            v.body=Part("Плащ",v.rail.root,Shape(11,"Плащ",Coat));
            v.paint=v.body.GetComponent<MeshRenderer>();
            FitHood(v);
            return v;
        }

        // The hand pivots around the centre of the rail, not around the wrist.
        // A small gap between the palm and the fingers lets the actual handrail show.
        static void Grasp(Weave m,int sign,bool open)
        {
            var palm=V(0,.012f,-.062f);
            m.Oval(palm,V(.078f,.068f,.041f),Cord,9,5,31);
            m.Box(palm+V(0,.003f,-.039f),V(.106f,.057f,.01f),Wood,26);
            m.Box(palm+V(0,-.012f,-.047f),V(.079f,.009f,.007f),Sand,42);
            for(int j=0;j<4;j++)
            {
                float x=sign*(j-1.5f)*.034f;
                float pad=j==3?.014f:j==0?.007f:0;
                var a=V(x,.041f,-.066f);
                var b=open?V(x*1.2f,.095f-pad,-.044f):V(x,.065f-pad,-.015f);
                var c=open?V(x*1.53f,.139f-pad*1.7f,-.021f):V(x,.051f-pad,.039f);
                var d=open?V(x*1.74f,.164f-pad*2,.005f):V(x,.007f-pad,.059f);
                m.Rod(a,b,.021f,.02f,Wood,6,38);
                m.Rod(b,c,.02f,.019f,Cord,6,42);
                m.Rod(c,d,.019f,.014f,Wood,6,33);
                m.Rod(a+V(0,.003f,-.008f),a+V(0,.017f,-.009f),.014f,.014f,Sand,5);
            }
            var thumb=V(-.062f*sign,-.019f,-.069f);
            var joint=open?V(-.098f*sign,.012f,-.038f):V(-.07f*sign,-.038f,-.03f);
            var tip=open?V(-.115f*sign,.047f,-.012f):V(-.047f*sign,-.046f,.01f);
            m.Rod(thumb,joint,.027f,.025f,Wood,7,29);
            m.Rod(joint,tip,.025f,.02f,Cord,7,25);
        }

        static void HangingShoulder(Weave m)
        {
            m.Oval(Vector3.zero,V(.11f,.11f,.113f),Ochre);
            m.Rim(0,.3f,.111f,.085f,Ochre,9);
            m.Rim(.109f,.166f,.108f,.102f,Sand,9,27);
            m.Rim(.245f,.28f,.092f,.098f,Brass,9);
        }

        static void HangingCuff(Weave m)
        {
            m.Oval(Vector3.zero,V(.094f,.086f,.096f),Brass,8,5,27);
            m.Rim(-.008f,.24f,.093f,.069f,Ochre,10,32);
            m.Rim(.038f,.077f,.091f,.103f,Brass,10,33);
            m.Rim(.077f,.107f,.103f,.09f,Ochre,10,38);
            m.Rim(.126f,.154f,.082f,.09f,Brass,10,28);
            m.Rim(.189f,.262f,.083f,.069f,Sea,10,35);
            m.Rim(.211f,.231f,.085f,.081f,Sand,10,59);
            m.Rim(.261f,.317f,.061f,.057f,Cord,9,35);
        }

        static void HangingThigh(Weave m)
        {
            m.Rim(-.38f,.014f,.099f,.124f,Sea,9,27);
            m.Rim(-.294f,-.248f,.112f,.109f,Enamel,9,37);
            m.Rim(-.318f,-.29f,.11f,.116f,Sea,9);
            m.Oval(Up(-.374f),V(.101f,.097f,.106f),Sea,9);
        }

        static void HangingShin(Weave m)
        {
            m.Rim(-.156f,.006f,.082f,.096f,Sea,9,33);
            m.Rim(-.344f,-.089f,.076f,.104f,Ink,9,42);
            m.Rim(-.121f,-.056f,.107f,.11f,Tar,9,49);
            m.Rim(-.081f,-.067f,.113f,.111f,Brass,9,43);
            m.Rim(-.254f,-.212f,.089f,.092f,Slate,9,24);
            m.Rim(-.244f,-.21f,.079f,.093f,Ink,9);
            m.Rim(-.32f,-.284f,.081f,.085f,Slate,9,24);
        }

        static void Shoe(Weave m,int s)
        {
            // Rounded toecap, rubber welt, ridged sole and double buckle.
            m.Box(V(0,-.058f,.051f),V(.184f,.049f,.297f),Tar,42);
            m.Box(V(0,-.077f,-.043f),V(.18f,.035f,.106f),Ink,41);
            for(int j=0;j<5;j++)
                m.Box(V(0,-.084f,.047f+j*.032f),V(.174f,.021f,.017f),Ink,43);
            m.Oval(V(0,-.009f,.058f),V(.091f,.068f,.15f),Ink,9,6,46);
            m.Oval(V(0,.019f,-.006f),V(.087f,.093f,.088f),Ink,9,5,33);
            m.Oval(V(0,-.008f,.136f),V(.088f,.062f,.074f),0x30383c,9,5,64);
            m.Box(V(0,-.036f,.066f),V(.182f,.012f,.257f),Slate,31);
            m.Box(V(0,.049f,.067f),V(.141f,.027f,.043f),Cord,40);
            m.Box(V(s*.042f,.068f,.068f),V(.035f,.011f,.049f),Brass,43);
            m.Box(V(s*.042f,.074f,.068f),V(.019f,.009f,.028f),Ink);
            m.Rod(V(-.055f,.044f,.105f),V(.055f,.044f,.105f),.008f,.008f,Iron,6,24);
        }

        static void Span(Transform bone,Vector3 from,Vector3 to,bool arm,float length)
        {
            Vector3 d=to-from;
            bone.localPosition=from;
            bone.localRotation=Quaternion.FromToRotation(arm?Vector3.up:Vector3.down,d);
            bone.localScale=V(1,d.magnitude/length,1);
        }

        static void PlaceLeg(RailSide side,Vector3 hip,Vector3 knee,Vector3 foot,Quaternion shoe)
        {
            Span(side.thigh,hip,knee,false,.374f);
            Span(side.shin,knee,foot,false,.344f);
            side.boot.localPosition=foot;
            side.boot.localRotation=shoe;
        }

        static void Reach(RailSide side,Vector3 shoulder,Vector3 bar,float letGo,float wave)
        {
            int s=side.sign;
            var palm=bar+letGo*V(s*(.253f+.066f*wave),-.184f+.092f*wave,-.185f);
            var turn=Quaternion.Euler(-27*letGo,-s*17*letGo,-s*42*letGo);
            var wrist=palm+turn*V(0,-.038f,-.065f);
            Vector3 delta=wrist-shoulder;
            var bend=Vector3.ProjectOnPlane(V(s*.91f,-.47f,-.7f),delta).normalized;
            float arc=Sqrt(Max(.001f,.30f*.30f-delta.sqrMagnitude*.25f));
            var elbow=(shoulder+wrist)*.5f+bend*arc;
            Span(side.sleeve,shoulder,elbow,true,.30f);
            Span(side.cuff,elbow,wrist,true,.30f);
            side.glove.localPosition=palm;
            side.glove.localRotation=turn;
            bool open=letGo>.09f;
            if(open!=side.released)
            {
                side.hand.sharedMesh=open?side.open:side.closed;
                side.released=open;
            }
        }

        static Vector3 Handrail(int sign)=>V(sign*.401f,1.64f,.32f);

        void AnimateRail(Puppet v,Worker p)
        {
            var rig=v.rail;
            float fall=p.FallTime;
            float t=clock+v.phase;
            float slip=Ramp(0,.68f,fall);
            float spin=Ramp(1.38f,2.84f,fall);
            float swing=S(3.87f*t)+.19f*S(11.19f*t);
            // Match the train's rendered position exactly. Only the joints lag behind it.
            v.root.localPosition=p.Pos;
            const float pivot=.86f;
            rig.root.localPosition=Up(pivot);
            rig.root.localRotation=Quaternion.Euler(11*slip-61*spin,15*slip+74*spin,-14*slip-73*spin);
            v.body.localPosition=V(.029f*swing-.027f,.731f-pivot+.017f*S(t*4.1f),-.034f-.027f*S(t*2.7f));
            v.body.localRotation=Quaternion.Euler(4+S(3*t)*2,2*swing,2.7f*swing);
            v.head.localRotation=Quaternion.Euler(-10+4*S(t*2.3f)+31*slip,28+15*S(1.9f*t),-5*swing);
            foreach(var side in rig.sides)
            {
                int s=side.sign;
                float wave=S(t*4.6f+s*1.57f+fall*3);
                Vector3 AtBody(Vector3 offset)=>v.body.localPosition+v.body.localRotation*offset;
                var shoulder=AtBody(V(.254f*s,.451f,.014f));
                Reach(side,shoulder,Handrail(s)-Up(pivot),Ramp(s<0?0:.072f,.33f,fall),wave);
                var hip=AtBody(V(.127f*s,-.008f,.007f));
                var knee=hip+V(s*.048f-.036f,-.34f+.059f*slip*wave,.095f+.076f*wave);
                var ankle=knee+V(-.092f+.056f*swing,-.291f+.047f*wave,-.143f-.1f*slip);
                PlaceLeg(side,hip,knee,ankle,Quaternion.Euler(12+8*wave+11*slip,9*s,8*swing));
            }
        }

        void AnimateRailView(Worker p)
        {
            if(p==null || p.FallTime>=2.8f)
            {
                if(railView!=null && railView.root.gameObject.activeSelf) railView.root.gameObject.SetActive(false);
                return;
            }
            railView??=MakeRailRig(railCamera.transform,true);
            var rig=railView;
            if(!rig.root.gameObject.activeSelf) rig.root.gameObject.SetActive(true);
            float fall=p.FallTime;
            bool holding=fall<.265f, kicking=fall>.08f;
            if(rig.arms.gameObject.activeSelf!=holding) rig.arms.gameObject.SetActive(holding);
            if(rig.legs.gameObject.activeSelf!=kicking) rig.legs.gameObject.SetActive(kicking);
            if(holding)
            {
                float drop=Ramp(0,.265f,fall);
                // Hands stay on the real rail even when looking sideways. The released
                // grip drops below the near edge of the picture as the camera pitches.
                rig.arms.SetPositionAndRotation(p.Pos-railCamera.transform.up*(1.29f*drop),Quaternion.identity);
                foreach(var side in rig.sides)
                {
                    int s=side.sign;
                    // Extend the sleeve past the bottom of the near-field view.
                    // The eyes sit aft of the grip so the elbow clears the centre.
                    var shoulder=V(.221f*s-.143f,.985f+.016f*S(clock*4.21f),.065f);
                    Reach(side,shoulder,Handrail(s),Ramp(0,.149f,fall),S(clock*3.5f));
                }
            }
            if(!kicking) return;
            float halfHeight=Tan(railCamera.fieldOfView*Deg2Rad*.5f);
            float roll=Ramp(1.52f,2.35f,fall);
            rig.legs.localRotation=Quaternion.Euler(0,0,-5+13*roll+4*S(fall*5));
            foreach(var side in rig.sides)
            {
                int s=side.sign;
                float phase=fall*6.3f+s*1.43f;
                float kick=S(phase);
                float early=s>0?Ramp(.11f,.48f,fall)*(1-Ramp(1.17f,1.69f,fall)):0;
                float late=Ramp(s<0?1.64f:1.78f,s<0?2.01f:2.14f,fall)*(1-Ramp(2.6f,2.81f,fall));
                float lift=early+late;
                float depth=1.027f+.06f*Cos(phase);
                float height=-1.63f+(.91f+.121f*kick)*early+(1.14f+.138f*kick)*late;
                var heel=V(s*(.251f+.071f*late)+.097f*S(3.63f*fall)+.043f*kick,
                    depth*halfHeight*height,depth);
                var knee=V(s*.192f+.057f*kick,heel.y-.172f+.091f*lift+.06f*Cos(phase),depth-.347f);
                var hip=V(s*.146f,-.769f-(1-lift)*.78f,.267f);
                var toe=Quaternion.Euler(-67+14*kick,11*s+6*Cos(phase),8*s+11*S(fall*4));
                PlaceLeg(side,hip,knee,heel,toe);
            }
        }
    }
}
