using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using static Vysota.StationUI;

namespace Vysota
{
    // All six silhouettes share one UI mesh. Angles advance clockwise from twelve.
    public sealed class EmoteDial : MaskableGraphic
    {
        int selected;
        Vector2 pointer;
        TMP_Text title,detail,guide;
        readonly TMP_Text[] names=new TMP_Text[CrewEmotes.Count];
        static Vector2 Axis(float degrees)=>new(Sin(degrees*Deg2Rad),Cos(degrees*Deg2Rad));

        internal static EmoteDial Create(HUDView hud)
        {
            var go=new GameObject("Emote dial",typeof(RectTransform),typeof(EmoteDial));
            go.transform.SetParent(hud.transform,false);
            var dial=go.GetComponent<EmoteDial>();
            dial.raycastTarget=false;
            dial.rectTransform.sizeDelta=new Vector2(600,600);
            TMP_Text Label(string value,Vector2 at,int points,float width)
            {
                var tr=new GameObject("Caption",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<RectTransform>();
                tr.SetParent(go.transform,false);
                tr.anchoredPosition=at;
                tr.sizeDelta=new Vector2(width,34);
                var t=tr.GetComponent<TMP_Text>();
                t.font=hud.Day.font;
                t.fontSize=points;
                t.alignment=TextAlignmentOptions.Center;
                t.raycastTarget=false;t.color=Paper;
                t.text=value;
                return t;
            }
            string[] labels={Loc.Get("Crew.Cinema"),Loc.Get("Crew.Salute"),Loc.Get("Crew.Like"),
                Loc.Get("Crew.Call"),Loc.Get("Crew.Tecktonik"),Loc.Get("Crew.Gallop")};
            for(int i=0;i<labels.Length;i++)
                dial.names[i]=Label(labels[i],Axis(i*60)*183+Vector2.down*42+Vector2.right*(i==5?-13:i==1?9:0),15,185);
            dial.title=Label("",new Vector2(0,10),19,196);
            dial.detail=Label("",new Vector2(0,-16),14,182);
            dial.detail.color=Sky;
            dial.guide=Label("",new Vector2(0,-300),16,540);
            go.SetActive(false);
            return dial;
        }

        internal void Display(int choice,Vector2 direction,bool pad,Rect canvas)
        {
            bool opening=!gameObject.activeSelf;
            if(opening)gameObject.SetActive(true);
            transform.localScale=Vector3.one*Min(Min(canvas.width/640f,canvas.height/695f),1.24f);
            if(opening||choice!=selected||direction!=pointer)
            {
                pointer=direction;
                selected=choice;
                for(int i=0;i<names.Length;i++)names[i].color=i+1==choice?Ink:Paper;
                title.text=choice==0?Loc.Get("Crew.Emotes"):names[choice-1].text;
                title.color=choice==0?Paper:Amber;
                detail.text=choice==0?Loc.Get("Crew.Pick"):CrewEmotes.Dance((EmoteId)choice)?
                    Loc.Get("Crew.Stationary"):Loc.Get("Crew.Mobile");
                guide.text=pad?Loc.Get("Crew.Pad"):Loc.Get("Crew.Mouse");
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tone)
            {
                int n=vh.currentVertCount;
                vh.AddVert(a,tone,default);vh.AddVert(b,tone,default);
                vh.AddVert(c,tone,default);vh.AddVert(d,tone,default);
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
            void Arc(Vector2 at,float angle,float span,float inner,float outer,Color tone,int count=16)
            {
                Vector2 a=Axis(angle-span*.5f);
                for(int i=1;i<=count;i++)
                {
                    Vector2 b=Axis(angle-span*.5f+span*i/count);
                    Quad(at+a*inner,at+a*outer,at+b*outer,at+b*inner,tone);
                    a=b;
                }
            }
            void Dot(Vector2 p,float r,Color c)=>Arc(p,0,360,0,r,c,12);
            void Bar(Vector2 a,Vector2 b,float width,Color c)
            {
                Vector2 n=Vector2.Perpendicular(b-a).normalized*width*.5f;
                Quad(a+n,b+n,b-n,a-n,c);
            }
            Bar(new Vector2(-1800,0),new Vector2(1800,0),3600,C(0x09171b,.48f));
            Bar(new Vector2(-264,-300),new Vector2(264,-300),36,C(0x102323,.93f));
            Arc(default,0,360,0,104,C(0x142526,.98f),64);
            Arc(default,0,360,102,104,Amber,64);
            for(int i=0;i<names.Length;i++)
            {
                bool chosen=selected==i+1;
                float angle=i*60,r=chosen?269:258;
                var fg=chosen?Ink:Paper;
                var trim=chosen?C(0xa54425):Sky;
                Arc(default,angle,58,110,r,chosen?Amber:C(0x1a3436,.96f));
                Arc(default,angle,58,r-4,r,chosen?Paper:C(0x638882));
                Arc(default,angle,12,110,114,trim);
                var mid=Axis(angle)*183+Vector2.up*6;
                Vector2 P(float x,float y)=>mid+new Vector2(x,y);
                void Chain(Vector2 a,Vector2 b,Vector2 c,float width=8)
                {
                    Bar(a,b,width,fg);Bar(b,c,width,fg);
                    Dot(b,width*.5f,fg);Dot(c,width*.63f,fg);
                }
                int lean=i==4?-8:i==5?6:0;
                Dot(P(lean,25),10,fg);
                Bar(P(lean,12),P(0,-10),19,fg);
                Bar(P(lean-10,11),P(lean+10,11),9,fg);
                Bar(P(lean-7,10),P(lean+6,10),4,trim);
                Vector2 left=P(lean-8,11),right=P(lean+8,11);
                switch((EmoteId)(i+1))
                {
                    case EmoteId.Cinema:
                        Chain(left,P(-27,8),P(-33,28));Chain(right,P(27,8),P(33,28));
                        for(int s=-1;s<=1;s+=2)for(int j=-1;j<=1;j++)Bar(P(33*s,28),P(33*s+j*5,38),3,fg);
                        break;
                    case EmoteId.Salute:
                        Chain(left,P(-33,16),P(-10,28));Chain(right,P(15,0),P(15,-13));
                        Bar(P(-20,30),P(9,30),3,fg);break;
                    case EmoteId.Like:
                        Chain(left,P(-20,-2),P(-35,12));Chain(right,P(14,-2),P(14,-13));
                        Bar(P(-34,12),P(-32,24),5,fg);
                        Bar(P(-45,23),P(-50,28),3,trim);Bar(P(-46,13),P(-53,13),3,trim);break;
                    case EmoteId.Call:
                        Chain(left,P(-27,-2),P(-19,19));Chain(right,P(19,-1),P(11,-9));
                        Bar(P(-22,19),P(-19,30),4,fg);Bar(P(-20,17),P(-12,14),4,fg);
                        Arc(P(-24,22),-78,67,7,10,trim);Arc(P(-24,22),-78,67,14,17,trim);break;
                    case EmoteId.Tecktonik:
                        Chain(left,P(-36,24),P(-15,42));Chain(right,P(27,29),P(37,11));
                        Arc(P(-7,22),0,70,27,30,trim);break;
                    case EmoteId.Gallop:
                        Chain(left,P(-18,0),P(14,5));Chain(right,P(33,1),P(-4,8));
                        Bar(P(-15,-3),P(11,6),3,trim);break;
                }
                Chain(P(-4,-8),P(i==5?-21:-9,i==5?-13:-20),P(i==4?-25:i==5?-17:-10,i==5?-25:-32),9);
                Chain(P(4,-8),P(i==5?20:10,-21),P(i==4?23:13,i==4?-27:-32),9);
            }
            var tip=pointer.normalized*Min(96,65+31*pointer.magnitude);
            if(selected!=0)
            {
                Dot(tip,8,Ink);Dot(tip,5,Paper);
            }
        }
    }
}
