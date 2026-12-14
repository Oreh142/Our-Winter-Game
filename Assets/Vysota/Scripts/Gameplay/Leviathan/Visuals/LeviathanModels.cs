using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        const int Oxide=0x513832, Curry=0x493937, Primer=0x585050, Chalk=0xa89887;
        const int Glazing=0x292125, Reflection=0x73595a, Weathered=0x574742;
        const int Velvet=0x0d0b11, BoneSteel=0x30282a, Lip=0x897169;

        // Cross sections along the cabin. The forward hemisphere shares its
        // last hoop with the saloon, but has its own window cutouts.
        readonly struct Bulkhead
        {
            readonly float z, y, width, height;
            public Bulkhead(float z,float y,float width,float height)
            { this.z=z; this.y=y; this.width=width; this.height=height; }
            public Vector3 Point(float n,float inset=0)
            {
                float a=n*Mathf.PI/8;
                return V((width+inset)*Mathf.Sin(a),y+(height+inset)*Mathf.Cos(a),z);
            }
        }

        static void Nose(Weave m)
        {
            // Longitude 0 looks forward. The broken lower panes open into a
            // recessed cockpit, so the sill and the jagged glass have parallax.
            Vector3 P(float x,float y,float gap=0)
            {
                float a=x*Mathf.PI/14, b=y*Mathf.PI/8;
                float r=Mathf.Cos(b);
                return V((1.137f+gap)*Mathf.Sin(a)*r,(1.11f+gap)*Mathf.Sin(b),
                    1.28f+(1.37f+gap)*Mathf.Cos(a)*r);
            }
            void Seal(float x,float y,float u,float v,float thickness=.023f)=>
                m.Rod(P(x,y,.008f),P(u,v,.008f),thickness,thickness,BoneSteel,5);
            for(int i=-7;i<7;i++)
            for(int j=-4;j<4;j++)
            {
                float side=Mathf.Abs(i+.5f);
                if(side<2 && j>=-2 && j<0)continue;
                bool glass=j>=0 && j<2 && side<6;
                int paint=glass?(j==0?Glazing:0x45363a):(j<=-3?0x423639:0x685957);
                m.Quad(P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1),paint);
                if(glass)
                {
                    if(i%2==0)Seal(i,j,i,j+1);
                    if(i==5)Seal(6,j,6,j+1);
                    if(j==0)Seal(i,0,i+1,0,.031f);
                    if(j==1)Seal(i,2,i+1,2,.036f);
                    if(j==1 && i>=0 && i<5)
                        m.Quad(P(i,1.6f,.029f),P(i+1,1.78f,.03f),P(i+1,1.93f,.03f),
                            P(i,1.93f,.029f),Reflection,26,true);
                }
                if(j==0 && i==3)
                    m.Quad(P(3.26f,.08f,.027f),P(3.83f,.08f,.027f),P(3.76f,1.60f,.027f),P(3.49f,1.45f,.027f),0xa48e81,42,true);
                if(j==-1 && side>=2)Seal(i,-1,i+1,-1,.011f);
            }
            m.Box(V(0,-.343f,1.91f),V(1.29f,1.08f,.086f),Velvet);
            for(int i=-2;i<2;i++)
            {
                var a=P(i,-2);var b=P(i+1,-2);
                m.Quad(a,b,V(b.x,-.73f,1.9f),V(a.x,-.73f,1.9f),Oxide,0,true);
                m.Quad(P(i,0),P(i+1,0),V(b.x,.019f,1.9f),V(a.x,.019f,1.9f),Velvet,0,true);
                Seal(i,-2,i+1,-2);
                float nick=i==-2?.69f:i==0?.28f:.12f;
                m.Face(P(i,0),P(i+1,0),P(i+.29f,-nick,-.041f),0x3b3038,0,true);
                m.Face(a,P(i+.37f,-1.7f+.19f*Mathf.Sin(i*4),-.02f),b,0x392d34,0,true);
            }
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=-2;j<0;j++){
                    var a=P(s*2,j);var b=P(s*2,j+1);
                    m.Quad(a,b,V(b.x,b.y,1.9f),V(a.x,a.y,1.9f),BoneSteel,0,true);
                    Seal(2*s,j,2*s,j+1,.032f);
                }
                m.Rod(V(.37f*s,-.72f,2.04f),V(.3f*s,-.5f,2.24f),.04f,.023f,Velvet);
                // Rounded side blisters and the recessed rings at the lower corners.
                var cheek=V(1.046f*s,-.686f,1.62f);
                m.Rod(cheek-Vector3.forward*2.45f,cheek,.209f,.339f,Weathered,12);
                m.Oval(cheek,V(.344f,.357f,.433f),Weathered,12,8);
                var end=cheek+V(.023f*s,.051f,.375f);
                m.Rod(end-Vector3.forward*.064f,end,.209f,.214f,Lip,12);
                m.Rod(end,end+Vector3.forward*.026f,.177f,.161f,BoneSteel,12);
                m.Rod(end+Vector3.forward*.025f,end+Vector3.forward*.034f,.136f,.136f,Glazing,12);
                m.Rod(cheek+V(.083f*s,-.298f,.021f),cheek+V(.144f*s,-.46f,.193f),.026f,.007f,BoneSteel);
            }
            m.Box(V(0,-.449f,2.096f),V(.853f,.184f,.227f),0x191219);
        }

        static void LeviathanHull(Weave m)
        {
            var frames=new[]{
                new Bulkhead(-2.78f,.27f,.446f,.489f),
                new Bulkhead(-2.315f,.046f,.819f,.805f),
                new Bulkhead(-1.894f,0,1.063f,.966f),
                new Bulkhead(-1.64f,0,1.137f,1.074f),
                new Bulkhead(.661f,0,1.137f,1.074f),
                new Bulkhead(1.28f,0,1.137f,1.11f)
            };
            for(int i=0;i<frames.Length-1;i++)
            for(int n=-8;n<8;n++)
            {
                float side=Mathf.Abs(n+.5f);
                var a=frames[i].Point(n); var b=frames[i+1].Point(n);
                var c=frames[i+1].Point(n+1); var d=frames[i].Point(n+1);
                m.Quad(a,b,c,d,side>5?Curry:side>4?0x574541:Primer);
                if(i==0) m.Face(a,d,V(0,.27f,-2.78f),BoneSteel);
                if(i==2||i==4)m.Rod(a,d,.014f,.014f,Weathered,5,0,false);
            }
            Nose(m);

            for(int s=-1;s<=1;s+=2)
            {
                var lateral=Vector3.right*s;
                // Round cabin ports, a sliding door, vented nacelles and a
                // battered lower fairing give the flank its transport silhouette.
                for(int j=0;j<4;j++)
                {
                    var p=V(1.095f*s,.181f,-1.431f+j*.563f);
                    m.Rod(p-lateral*.039f,p+lateral*.062f,.191f,.191f,Ink,10);
                    m.Rod(p+lateral*.061f,p+lateral*.079f,.151f,.151f,Glazing,10);
                    m.Rod(p+lateral*.079f+Up(.066f),p+lateral*.085f+Up(.066f),.054f,.054f,Reflection,7,19);
                }
                var jamb=V(1.114f*s,.015f,.367f);
                m.Box(jamb+Up(.484f),V(.047f,.04f,.871f),Rust);
                m.Box(jamb+Up(-.391f),V(.056f,.043f,.858f),Oxide);
                for(int k=-1;k<=1;k+=2)
                    m.Box(jamb+V(0,.052f,.358f*k),V(.031f,.845f,.028f),Oxide);
                m.Box(jamb+V(.047f*s,-.146f,.165f),V(.039f,.031f,.164f),Iron);
                m.Rod(V(.893f*s,-.607f,-1.92f),V(.893f*s,-.607f,.673f),.211f,.224f,Weathered,8);
                for(int j=0;j<4;j++)
                {
                    var p=V(.893f*s,-.607f,-1.859f+j*.776f);
                    m.Rod(p,p+V(0,0,.081f),.234f,.234f,Slate,8);
                }
                // Deep paired circular openings above the windscreen.
                var intake=V(.376f*s,1.142f,1.816f);
                var housing=V(.376f*s,1.111f,-.854f);
                m.Rod(housing,intake,.345f,.355f,Primer,14);
                m.Rod(intake,intake+V(0,0,.108f),.365f,.364f,Lip,14);
                m.Rod(intake+V(0,0,.108f),intake+V(0,0,.168f),.364f,.321f,0xa08777,14);
                m.Rod(intake+V(0,0,.165f),intake+V(0,0,.191f),.28f,.259f,0x372930,14);
                m.Rod(intake+V(0,0,.192f),intake+V(0,0,.2f),.214f,.215f,Velvet,14);
                for(int j=0;j<5;j++)
                    m.Box(V(.728f*s,1.093f,.274f-j*.178f),V(.042f,.122f,.08f),Ink);
                var outflow=V(.84f*s,1.13f,-1.519f);
                var elbow=housing+V(.14f*s,.027f,-.046f);
                m.Rod(housing,elbow,.299f,.262f,Cord,9);
                m.Rod(elbow,outflow,.254f,.224f,Iron,9);
                m.Rod(outflow,outflow+(outflow-elbow)*.029f,.187f,.187f,Ink,9);
                // Small inspection steps and bent handrails below the sliding door.
                m.Rod(V(.832f*s,-.679f,.66f),V(1.189f*s,-1.039f,.667f),.036f,.033f,Iron,5);
                m.Rod(V(.832f*s,-.679f,-.13f),V(1.189f*s,-1.039f,-.136f),.036f,.033f,Iron,5);
                m.Box(V(1.185f*s,-1.031f,.254f),V(.192f,.066f,.898f),Ink);
                m.Box(V(1.282f*s,-1.014f,.254f),V(.022f,.033f,.903f),Lip);
            }

            for(int side=-1;side<=1;side+=2)
            {
                // Weathered aircraft stencil on each side of the boom root.
                var plate=V(side*1.037f,.114f,-2.037f);
                var axis=V(side*.557f,0,.836f);
                var normal=V(side*.836f,0,-.557f);
                Vector3 Tag(float z,float h)=>plate+axis*z+Up(h)+normal*.026f;
                void Bar(float x,float y,float w,float h,int hue)
                {
                    m.Quad(Tag(x,y),Tag(x+w,y),Tag(x+w,y+h),Tag(x,y+h),hue,33,true);
                }
                // Paint on an inset access panel to keep the digits away from rivets.
                Bar(-.192f,-.162f,.384f,.324f,Slate);
                plate+=normal*.006f;
                for(int n=0;n<2;n++)
                {
                    float x=side==1?.023f-.177f*n:-.153f+.177f*n;
                    Bar(x,-.11f,.028f,.22f,Chalk);
                    Bar(x+.104f,-.11f,.028f,.22f,Chalk);
                    Bar(x,-.11f,.132f,.028f,Chalk);
                    Bar(x,.082f,.132f,.028f,Chalk);
                    if(n!=0) Bar(x,-.015f,.132f,.03f,Chalk);
                }
            }

            // Worn paint, broken into sparse, coherent flecks along the belly.
            var wear=new System.Random(810);
            for(int i=0;i<48;i++)
            {
                float t=(float)wear.NextDouble();
                float lane=i%2==0?3.8f:4.133f;
                float sign=i%4<2?1:-1;
                var a=frames[3].Point(lane*sign,.012f)+Vector3.forward*t*2.19f;
                m.Face(a,a+V(0,0,.07f+t*.12f),a+V(0,.048f,t*.055f),i%3==0?Weathered:Oxide,0,true);
            }

            m.Box(V(0,.988f,-.21f),V(1.142f,.531f,1.432f),Primer);
            m.Rim(1.132f,1.426f,.507f,.356f,Slate,10);
            m.Rim(1.366f,1.564f,.213f,.172f,Iron,9);
            m.Rim(1.489f,1.613f,.239f,.239f,Oxide,10);
            m.Rim(1.582f,HubBase+.043f,.177f,.172f,BoneSteel,10);
            m.Rod(V(.11f,-1f,-1.672f),V(.126f,-1.405f,-1.892f),.023f,.008f,BoneSteel,5);
        }
    }
}
