Shader "Vysota/Backrooms"
{
    Properties
    {
        _Corners ("Distance to partitions",2D)="white" {}
        _Lamplights ("Fixtures",2D)="white" {}
        _PassageTime ("Seconds",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Corners);
            SAMPLER(sampler_Corners);
            TEXTURE2D(_Lamplights);
            SAMPLER(sampler_Lamplights);
            CBUFFER_START(UnityPerMaterial)
                float _PassageTime;
            CBUFFER_END
            struct InputDataSet
            {
                float3 pos:POSITION;
                float3 n:NORMAL;
                float4 uv:TEXCOORD0;
                float4 tint:COLOR;
            };
            struct Passage
            {
                float4 clipPos:SV_POSITION;
                float3 p:TEXCOORD0;
                float3 n:TEXCOORD1;
                float2 kind:TEXCOORD2;
                float3 tint:TEXCOORD3;
            };
            Passage Vert(InputDataSet v)
            {
                Passage o;
                o.clipPos=TransformObjectToHClip(v.pos);
                o.p=v.pos;
                o.n=v.n;
                o.kind=v.uv.zw;
                o.tint=v.tint.rgb;
                return o;
            }

            float Dust(float2 uv)
            {
                float3 q=frac(uv.xyx*float3(.1031,.103,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float Mottle(float2 uv)
            {
                float2 b=floor(uv), f=frac(uv);
                f=f*f*(3-2*f);
                return lerp(lerp(Dust(b),Dust(b+float2(1,0)),f.x),
                            lerp(Dust(b+float2(0,1)),Dust(b+1),f.x),f.y);
            }
            // The bulb and its pool of light share a failing ballast.
            float Current(float2 cell)
            {
                float onState=SAMPLE_TEXTURE2D_LOD(_Lamplights,sampler_Lamplights,(cell+.5)/float2(9,15),0).r;
                float id=cell.x+9*cell.y;
                float t=_PassageTime;
                float stutter=Dust(float2(id,floor(t*17)));
                float worn=step(.84,frac(id*.618)) + (id==94 ? 1 : 0);
                float drop=step(.74,stutter)*step(.52,sin(t*3.87+id*1.78))*saturate(worn);
                return onState*(.96+.04*sin(t*31+id*13)-.73*drop);
            }

            float4 Frag(Passage i):SV_Target
            {
                float3 p=i.p;
                float2 g=(p.xz-float2(0,.6))/float2(4.8,2.4)+float2(4,7);
                float2 nearCell=floor(g+.5);
                float2 occl=SAMPLE_TEXTURE2D(_Corners,sampler_Corners,p.xz/36+.5).rg;
                int k=(int)round(i.kind.x);
                float3 rgb=i.tint*i.tint*float3(1,.949,.61);
                float2 faceUV=float2(abs(i.n.z)>.5?p.x:p.z,p.y);
                float illum=.0;
                float dy=2.66-p.y;
                [unroll] for(int x=-1;x<=1;x++)
                [unroll] for(int z=-1;z<=1;z++)
                {
                    float2 cell=nearCell+float2(x,z);
                    float2 d=(cell-g)*float2(4.8,2.4);
                    float facing=saturate(dot(d,i.n.xz)*.61+.14);
                    float dist2=dot(d,d);
                    float bulb=Current(cell);
                    float pool=exp2(-.195*dist2);
                    float wallLight=exp2(-.17*dist2-.16*dy*dy)*(.083+1.34*facing);
                    illum+=bulb*(k==0?pool:wallLight);
                }
                if(k==0)
                {
                    // Two scales of tuft, worn traffic lanes and old moisture marks.
                    float tufts=Dust(floor(p.xz*float2(235,345)));
                    float nap=Mottle(p.xz*float2(105,82));
                    float patch=Mottle(p.xz*12.7);
                    float wear=Mottle(p.xz*float2(2.3,1.4)+patch*.22);
                    float fabric=.43+.39*tufts+.39*nap+.24*patch+.17*wear;
                    fabric*=1-.28*smoothstep(.65,.83,wear);
                    float shade=.25+.75*smoothstep(0,1,sqrt(occl.r));
                    rgb*=fabric*shade*(.27+illum*.48);
                }
                else if(k==1)
                {
                    float2 repeatUV=faceUV*float2(6.4,8.8);
                    float leaf=abs(frac(repeatUV.x)-.5);
                    float band=abs(frac(repeatUV.y+.82*leaf)-.5);
                    float pattern=smoothstep(.26,.36,band)*(1-smoothstep(.32,.46,leaf));
                    float seam=step(.493,abs(frac(faceUV.x/.58)-.5));
                    float spots=Mottle(faceUV*4)+.41*Mottle(faceUV*31);
                    float grime=saturate(spots-.49)*exp2(-p.y*2.8);
                    float edge=min(p.y,2.74-p.y);
                    float shade=(.44+.56*smoothstep(0,.67,occl.g))*(.51+.49*smoothstep(0,.52,edge));
                    rgb*=shade*(.33+illum*.76)*(1.05-.115*pattern-.12*seam-.32*grime+.06*(spots-.72));
                }
                else if(k==2)
                {
                    float2 f=p.xz/.6;
                    float2 e=abs(frac(f+.5)-.5);
                    float grid=smoothstep(.467,.497,max(e.x,e.y));
                    float acoustic=.82+.15*Dust(floor(f+.5))+.11*Dust(floor(f*70));
                    float2 gap=max(abs((g-nearCell)*float2(4.8,2.4))-float2(.85,.25),0);
                    float haze=Current(nearCell)*exp2(-4.7*length(gap));
                    rgb*=acoustic*(1-.58*grid)*(.24+illum*.7+.82*haze)*(.44+.56*sqrt(occl.r));
                    rgb+=haze*float3(.27,.215,.115);
                }
                else if(k==4)
                {
                    float id=round(i.kind.y);
                    float onState=Current(float2(fmod(id,9),floor(id/9)));
                    float diff=.965+.035*sin(p.z*70);
                    rgb=float3(1,.931,.691)*(.124+onState*1.86*diff);
                }
                else
                {
                    rgb*=.39+illum*.65;
                    if(k==7) rgb*=.26+.56*step(.49,frac(p.z*27));
                    if(k==6) rgb+=Current(nearCell)*float3(.34,.25,.16);
                }
                rgb*=1-.54*smoothstep(5,18,length(p.xz));
                // The eyes adapt to the fluorescent light after the blackout.
                if(k!=4)rgb*=lerp(.52,.79,smoothstep(7.,10.,_PassageTime));
                #if defined(UNITY_COLORSPACE_GAMMA)
                    rgb=sqrt(max(0,rgb));
                #endif
                return float4(rgb,1);
            }
            ENDHLSL
        }
    }
}
