using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Vysota
{
    public sealed partial class StationUI
    {
        readonly Dictionary<int,Sprite> sprites=new();
        public void Dispose()
        {
            DisposeTuning();
            foreach(var s in sprites.Values){Object.Destroy(s.texture);Object.Destroy(s);}
            sprites.Clear();
        }
        // One native-resolution, point-sampled sprite per item. Outline and the
        // offset underside keep metal and pale seeds legible over both skies.
        Sprite Stamp(int id)
        {
            if(sprites.TryGetValue(id,out var sprite))return sprite;
            const int N=24;
            var px=new Color32[N*N];
            void Dot(int x,int y,int c){
                if(x>=0&&y>=0&&x<N&&y<N)px[x+(N-1-y)*N]=C(c);
            }
            void Bar(int x,int y,int w,int h,int c){
                for(int i=0;i<w;i++)for(int j=0;j<h;j++)Dot(x+i,y+j,c);
            }
            void Line(int x,int y,int u,int v,int c,int thickness=1){
                int n=Max(1,Max(Abs(x-u),Abs(y-v)));
                for(int i=0;i<=n;i++)Bar(RoundToInt(Lerp(x,u,i/(float)n)),RoundToInt(Lerp(y,v,i/(float)n)),thickness,thickness,c);
            }
            void Oval(int x,int y,int w,int h,int c){
                for(int i=-w;i<=w;i++)for(int j=-h;j<=h;j++)if(i*i*h*h+j*j*w*w<=w*w*h*h)Dot(i+x,y+j,c);
            }
            const int cream=0xffedbe, dark=0x443329, green=0x94c94e, leaf=0x328364,blue=0x5dadd5,
                ice=0xb7fff0, metal=0x72869b, edge=0xc9d6c5, orange=0xf59436, gold=0xffce56, red=0xea4b32, bark=0x9e5133;
            switch(id){
                case 0:
                    Line(5,20,16,4,bark,2);Line(5,19,16,3,gold);
                    for(int i=0;i<4;i++){
                        int x=8+2*i,y=15-i*3;
                        Line(x,y,x-1,y-4,orange,2);Line(x-1,y-4,x,y-2,cream);
                        Line(x+1,y,x+6,y-1,gold,2);Line(x+3,y,x+6,y-1,cream);
                    }
                    Line(15,6,18,2,gold,2);break;
                case 1:
                    Oval(7,6,4,2,leaf);Oval(16,5,4,3,green);
                    Line(11,10,5,5,green);Line(11,9,16,5,leaf,2);Line(12,8,11,3,green,2);
                    Oval(11,13,7,5,0x8e2e55);Oval(10,12,6,4,0xef4564);Line(11,16,14,20,0xce4566,2);
                    Bar(6,11,4,2,0xffb6ae);break;
                case 2:
                    Line(11,10,11,20,leaf,2);Line(10,18,4,14,green,2);Line(12,17,18,13,leaf,2);
                    for(int i=0;i<6;i++)Oval(11+RoundToInt(5*Sin(i*PI/3)),8+RoundToInt(4*Cos(i*PI/3)),3,3,i%2==0?ice:0x5ee9d2);
                    Oval(11,8,3,3,0x28a8c4);Bar(10,7,2,2,cream);break;
                case 3:
                    Bar(10,8,4,10,metal);Bar(10,8,1,9,cream);Bar(5,17,14,3,blue);Bar(7,16,10,2,edge);
                    Bar(5,8,14,3,orange);Bar(6,8,12,1,gold);Bar(9,6,6,3,edge);
                    for(int i=-1;i<=1;i+=2){
                        Line(11+i*4,6,11+i*7,3,ice);Bar(i<0?2:19,5,2,3,blue);
                    }break;
                case 4:
                    Bar(5,18,14,3,metal);Line(7,18,11,6,edge,2);Line(16,18,12,6,metal,2);Bar(8,13,8,2,orange);
                    Oval(12,6,5,4,red);Oval(12,6,3,3,gold);Bar(11,4,2,3,cream);
                    for(int i=0;i<2;i++)Bar(2+18*i,4,2,4,gold);break;
                case 5:
                    Oval(12,13,9,6,bark);Oval(11,11,9,6,orange);Oval(10,10,7,4,gold);
                    for(int i=0;i<3;i++)Line(6+i*4,10,9+i*4,6,cream,2);break;
                case 6:
                    Line(5,19,14,10,bark,3);Line(4,19,13,10,orange,2);
                    for(int i=0;i<16;i++){
                        float a=i*.20f-.56f;
                        Bar(12+RoundToInt(Sin(a)*7),10-RoundToInt(Cos(a)*7),3,3,metal);
                        Bar(12+RoundToInt(Sin(a)*8),10-RoundToInt(Cos(a)*8),2,2,cream);
                    }break;
                case 7:case 8:
                    int fabric=id==8?0x4c9273:0xb49260;
                    Bar(7,3,9,4,dark);Bar(8,2,7,2,cream);Bar(4,6,16,14,dark);Bar(4,5,15,14,fabric);
                    Bar(3,5,17,6,id==8?0x77b385:cream);Bar(9,10,5,4,gold);Bar(8,15,8,3,id==8?0x316154:leaf);
                    Bar(3,13,3,7,bark);Bar(17,13,3,7,bark);break;
                case 9:
                    for(int j=0;j<2;j++){
                        int y=12+j*6;
                        Line(4,y,15,y-7,bark,5);Line(5,y,16,y-7,orange);Oval(6,y+2,3,3,0xefab58);Oval(6,y+2,1,1,bark);
                    }break;
                case 10:
                    for(int i=0;i<9;i++)Bar(3+i,10-i/2,8,8,metal);
                    for(int i=0;i<9;i++)Bar(4+i,9-i/2,7,4,edge);Bar(4,10,7,2,cream);Bar(4,14,7,3,0x44566b);break;
                case 11:
                    // Short orange perch with a forked tail and three sparks.
                    for(int j=0;j<6;j++)Bar(2+j,6+j,1,12-2*j,0xde5a36);
                    Line(9,9,7,5,red,2);Line(8,5,14,8,orange,2);
                    Oval(13,12,8,5,0xaf3b3a);Oval(13,11,8,4,orange);
                    Bar(10,14,7,2,gold);Bar(16,9,3,3,dark);Dot(17,9,cream);
                    for(int j=0;j<3;j++)Bar(8+j*2,10+j%2,1,2,cream);
                    break;
                case 12:
                    // Broad whale with a luminous flank, wing and lantern.
                    Line(2,6,6,11,blue,2);Line(3,14,7,10,0x428596,2);
                    Line(6,10,13,12,0x428596,4);
                    Oval(14,12,8,6,0x305777);Oval(15,14,7,3,ice);
                    Oval(14,11,8,4,blue);Line(10,10,16,8,0x70eed8);
                    Line(13,12,9,18,0x337386,2);Line(13,12,8,17,0x65dfcb);
                    Bar(17,10,3,3,0x152536);Dot(18,10,ice);
                    Line(17,7,16,4,blue);Bar(15,3,3,2,ice);
                    break;
                case 13:
                    Oval(8,9,5,5,red);Oval(15,9,5,5,red);
                    for(int j=0;j<9;j++)Bar(3+j,11+j,18-j*2,1,j<6?red:0x9f382c);
                    Bar(6,6,3,2,cream);break;
                case 14:
                    for(int j=0;j<9;j++)Bar(11-j/2,3+j,2+j,1,blue);
                    Oval(12,14,6,6,blue);Bar(8,12,2,4,ice);Dot(10,10,ice);break;
                case 15:
                    Oval(12,12,9,9,orange);Oval(11,11,8,8,gold);Oval(11,11,6,6,orange);
                    Bar(9,7,2,10,cream);Bar(10,7,5,2,cream);Bar(14,8,2,4,cream);Bar(7,11,8,2,cream);Bar(7,14,6,1,cream);break;
                case 16:
                    Bar(4,3,16,14,red);Bar(6,5,12,6,ice);Bar(11,4,2,8,metal);Bar(6,18,4,2,edge);Bar(14,18,4,2,edge);
                    Bar(6,13,3,2,cream);Bar(15,13,3,2,cream);break;
                case 20:
                    Bar(3,4,11,10,red);Bar(4,5,8,6,ice);Bar(9,5,1,6,dark);
                    Bar(17,6,2,6,metal);Bar(2,3,13,2,gold);Bar(11,11,11,6,red);Bar(13,12,8,1,orange);
                    Oval(7,16,5,5,dark);Oval(7,16,3,3,gold);Oval(7,16,1,1,metal);
                    Oval(18,18,3,3,dark);Oval(18,18,1,1,gold);Bar(19,12,2,2,cream);break;
                case 21:
                    for(int row=0;row<3;row++){
                        int x=2+row%2*2,y=5+row*5;
                        Bar(x,y,18,5,dark);Bar(x,y,18,4,bark);Bar(x,y,17,3,orange);
                        Bar(x+1,y,15,1,cream);Bar(x+3+2*row,y+2,4,1,bark);
                    }
                    break;
                case 22:
                    for(int side=0;side<2;side++){
                        int u=3+side*14;
                        Bar(u,3,4,18,bark);Bar(u+1,3,2,18,orange);
                        Bar(3,u,18,4,bark);Bar(4,u,16,2,gold);
                    }
                    Line(5,17,17,5,orange,2);
                    for(int i=0;i<4;i++)Bar(4+i%2*14,4+i/2*14,2,2,cream);
                    break;
                case 23:
                    for(int i=0;i<3;i++){
                        int u=2+i,v=11-i*4;
                        Bar(u,v,16,9,0x455368);Bar(u,v,16,7,metal);Bar(u,v,16,2,edge);
                        Bar(u+1,v+6,14,1,0xaacbcd);Bar(u+2,v+3,2,2,dark);Bar(u+12,v+3,2,2,dark);
                    }
                    break;
                case 24:
                    Bar(1,10,22,4,metal);Bar(1,10,22,1,ice);Bar(3,7,17,10,0x26535b);
                    for(int i=0;i<3;i++){Bar(10+i*3,6,2,12,0x57a693);Bar(10+i*3,7,2,3,ice);}
                    Oval(7,11,5,7,dark);Oval(7,11,4,6,orange);Oval(7,11,3,4,gold);
                    Oval(7,11,2,3,dark);Bar(5,10,3,3,metal);Bar(5,10,3,1,ice);
                    break;
                case 17:case 18:case 19:
                    int seed=id==17?gold:id==18?0xf45165:0x84e2fe;
                    Bar(5,3,14,18,bark);Bar(5,3,13,17,0xcc9360);
                    Bar(5,2,14,4,cream);Bar(6,6,12,2,0x886337);Bar(6,17,12,2,cream);
                    Bar(6,8,12,9,0x354340);Bar(7,3,10,2,seed);
                    if(id==17){Line(9,14,13,10,gold,2);Bar(11,10,2,2,cream);}
                    else if(id==18){Oval(11,13,3,2,seed);Bar(11,9,2,2,green);Bar(10,13,2,1,cream);}
                    else{Bar(9,11,6,3,seed);Bar(11,9,2,7,seed);Bar(11,12,2,1,ice);}
                    break;
            }
            var fill=(Color32[])px.Clone();
            for(int y=1;y<N-1;y++)for(int x=1;x<N-1;x++){
                int j=x+y*N;
                if(fill[j].a==0&&(fill[j-1].a+fill[j+1].a+fill[j+N].a+fill[j-N].a)>0)px[j]=C(0x151921);
            }
            var tex=new Texture2D(N,N,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(px);tex.Apply(false,true);
            return sprites[id]=Sprite.Create(tex,new Rect(0,0,N,N),Vector2.one*.5f,N,0,SpriteMeshType.FullRect);
        }
        Image Icon(Transform parent,int id,float x,float y,int size)
        {
            var image=Box(parent,x,y,size,size,Color.white);
            image.sprite=Stamp(id);return image;
        }
        static void Bevel(Transform parent,float w,float h)
        {
            Box(parent,0,0,w,2,C(0xfff0ce,.27f));Box(parent,0,2,2,h-4,C(0xfde8b9,.12f));
            Box(parent,0,h-3,w,3,C(0x070c14,.52f));Box(parent,w-2,2,2,h-5,C(0x070c14,.29f));
        }
    }
}
