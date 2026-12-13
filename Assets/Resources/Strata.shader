Shader "Vysota/Strata"
{
    Properties { _Night ("Night",Float)=0 _Dusk ("Dusk",Float)=0 _Clock ("Time",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "VysotaFog.hlsl"
            float _Night, _Dusk, _Clock;
            struct V {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
            V Vert(float3 v:POSITION){
                V o;
                o.pos=TransformObjectToHClip(v);
                o.dir=v;
                return o;
            }
            float hash(float2 p){
                float3 q=frac(float3(p.x,p.y,p.x)*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noise(float2 p){
                float2 f=frac(p),i=floor(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                    lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            float cotton(float2 p){
                float n=0;
                for(int k=0;k<5;k++){n+=noise(p)*(.5/(1<<k));p=mul(float2x2(1.8,1.1,-1.1,1.8),p)+7.42;}
                return n;
            }
            half4 Frag(V i):SV_Target{
                float3 ray=normalize(i.dir);
                float h=ray.y;
                float dusk=_Dusk,night=_Night;
                float3 sun=_ShaftSun.xyz;
                float dist=length(sun-ray);
                float3 horizon=lerp(lerp(float3(.98,.85,.64),float3(1,.56,.33),dusk),float3(.32,.39,.48),night);
                float3 top=lerp(lerp(float3(.195,.433,.538),float3(.274,.318,.43),dusk),float3(.035,.071,.139),night);
                horizon=lerp(horizon,float3(1.,.805,.531),_FirstLight);
                top=lerp(top,float3(.355,.357,.539),_FirstLight);
                float blend=saturate(h*1.78);
                float3 col=lerp(horizon,top,sqrt(blend));
                float2 uv=ray.xz/(abs(h)+.078);
                float t=_Clock*.009;
                float2 p=uv*float2(.74,1.75)+float2(t,0);
                float clouds=cotton(p);
                float silver=cotton(p+float2(.08,.04));
                float c=floor(10*smoothstep(.422,.74,clouds))*.1;
                float3 bank=lerp(float3(1,.944,.816),float3(.90,.562,.411),dusk);
                float3 shade=lerp(float3(.53,.59,.608),float3(.398,.33,.38),dusk);
                bank=lerp(bank,float3(1.,.82,.598),_FirstLight);
                shade=lerp(shade,float3(.435,.342,.465),_FirstLight);
                float3 cc=lerp(bank,shade,saturate(.32+(clouds-silver)*3+c*.46));
                cc=lerp(cc,cc*float3(.21,.26,.39),night);
                float fade=smoothstep(0,.085,abs(h));
                float glow=exp(-dist*4.4);
                col+=glow*float3(.45,.324,.11)*(1-night);
                float star=step(.9975,hash(floor(uv*122)))*night*saturate(4*h)*.54;
                col+=star;
                float halo=exp(-dist*2.52)*_FirstLight;
                col=lerp(col,float3(1,.742,.376),halo*.72);
                col+=halo*float3(.22,.141,.085);
                if(h>0){
                    col=lerp(col,cc,saturate(c*1.5)*fade);
                    col+=float3(.29,.152,.04)*glow*(1-night);
                    float radius=lerp(.064,.084,_DuskFactor);
                    float3 disc=lerp(float3(1,.974,.726),float3(.81,.895,.96),night);
                    col=lerp(col,disc,step(dist,radius)*(1-.54*c));
                    col+=float3(.19,.118,.062)*halo;
                }else{
                    col=lerp(horizon,shade,saturate(-h)*.43);
                }
                float3 sky=Sea(SRGBToLinear(saturate(col)),ray,340,i.pos.xy);
                return half4(sky+ScatterAir(ray,65.,i.pos.xy),1);
            }
            ENDHLSL
        }
    }
}
