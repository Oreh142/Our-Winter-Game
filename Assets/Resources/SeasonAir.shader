Shader "Vysota/SeasonAir"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+18" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _VysotaSeasons, _SeasonWind, _ShaftSun;
            float _DuskFactor;
            struct AirInput {
                float3 cell:POSITION;
                float2 corner:TEXCOORD0;
                float2 seed:TEXCOORD1;
            };
            struct AirOutput {
                float4 pos:SV_POSITION;
                half4 tint:COLOR;
                float2 uv:TEXCOORD0;
            };

            AirOutput Vert(AirInput i)
            {
                AirOutput o;
                float4 season=_VysotaSeasons;
                float night=_ShaftSun.w;
                float2 seed=i.seed;
                float t=floor(_SeasonWind.x*24)*.04166667;
                float pace=seed.x*5.07;
                float wave=t*(.96+seed.y)+pace;
                float phase=wave+i.cell.y*4;
                float gust=_SeasonWind.y;
                float autumn=season.w;
                float summer=season.z;
                float winter=season.x;
                float3 extent=float3(33,18,33);
                float3 origin=_WorldSpaceCameraPos+float3(0,2,0);
                float density=dot(season,float4(.93,.186,.075,.385));
                float alpha=saturate((density-seed.y)*54)*_SeasonWind.w;
                float fall=dot(season,float4(1.68,1.07,.018,1.33));
                float flutter=.34+.51*autumn+.49*summer;
                float3 drift=float3(t*(.59+.25*seed.x)+flutter*cos(wave)+gust*.51,
                    -t*fall*(.79+seed.x*.44)+flutter*.61*sin(phase*.93),
                    .18*t+flutter*.66*cos(phase*.69));
                float3 offset=(frac(i.cell+(drift-origin)/extent+.5)-.5)*extent;
                float3 world=origin+offset;
                float3 fromEye=world-_WorldSpaceCameraPos;
                float r=length(fromEye);

                // Fade at the wrapping planes. Roofed spaces, the return rooms
                // and the rolling cloud layer below the island remain clear.
                float3 box=abs(offset/extent);
                alpha*=1-smoothstep(.397,.499,max(box.x,max(box.y,box.z)));
                alpha*=smoothstep(.62,1.89,r)*(1-smoothstep(13,20,r));
                alpha*=smoothstep(-.22,.19,world.y)*smoothstep(-3,.5,_WorldSpaceCameraPos.y);
                alpha*=1-step(3.8,world.y)*summer*.94;
                if(abs(world.x-8.5)<3.22&&abs(world.z-4)<3.35&&world.y<3.58)alpha=0;
                alpha*=lerp(1,1-smoothstep(9,17,world.y),autumn+season.y+summer);
                float radius=dot(season,float4(.034,.044,.022,.093))*(.56+.92*seed.x);
                radius=max(radius,r*.00191)*smoothstep(0,.12,alpha);
                float angle=pace+t*(.67+seed.x*1.3)+sin(phase)*(.81+autumn);
                float edge=.42+.58*abs(cos(phase*1.23));
                float2 local=i.corner*radius;
                local.x*=lerp(edge,1,winter+summer);
                float sn=sin(angle),cs=cos(angle);
                float2 rotated=float2(cs*local.x-sn*local.y,sn*local.x+cs*local.y);
                world+=mul((float3x3)UNITY_MATRIX_I_V,float3(rotated,0));
                o.pos=TransformWorldToHClip(world);
                o.uv=i.corner;
                float3 snow=lerp(float3(.96,.982,1),float3(.49,.687,.89),night);
                float3 petal=lerp(float3(.93,.375,.41),float3(1,.865,.714),seed.x);
                float3 leaf=lerp(float3(.644,.075,.012),float3(1,.575,.043),seed.x);
                float3 daylight=lerp(float3(1,.93,.87),float3(.43,.48,.68),night);
                float3 tint=season.x*snow+(season.y*petal+autumn*leaf)*daylight;
                tint+=summer*lerp(float3(1,.79,.23),float3(.65,1,.35),night);
                tint+=_DuskFactor*float3(.095,.01,0);
                float blink=.84+.16*sin(phase*3.24);
                o.tint=half4(tint,alpha*blink);
                return o;
            }
            half4 Frag(AirOutput i):SV_Target
            {
                // Pixel silhouettes. Each leaf has an off-axis tip and a short stem.
                half2 q=floor(i.uv*3.5+.5)/3.5;
                half2 h=abs(q);
                half flake=step(h.x+h.y,1.17);
                half petal=step(h.x+abs(q.y+.16)*.61,.97);
                half leaf=step(abs(q.x-q.y*.14)+abs(q.y)*.49,.846)*step(-.71,q.y);
                leaf=max(leaf,step(h.x,.16)*step(q.y,-.61));
                half spark=saturate(1-dot(i.uv,i.uv));
                half opacity=dot(_VysotaSeasons,half4(flake,petal,spark,leaf));
                half3 tint=i.tint.rgb*(1-.27*_VysotaSeasons.w*step(q.x,0));
                return half4(tint,opacity*i.tint.a);
            }
            ENDHLSL
        }
    }
}
