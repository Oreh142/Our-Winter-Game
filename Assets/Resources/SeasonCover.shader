Shader "Vysota/SeasonCover"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "VysotaFog.hlsl"
            float4 _VysotaSeasons, _SeasonWind, _VysotaSun, _VysotaAmbient;
            CBUFFER_START(UnityPerMaterial)
                float4 _Boots[32];
            CBUFFER_END
            struct CoverInput {
                float3 pos:POSITION;
                float3 n:NORMAL;
                float4 uv:TEXCOORD0;
                half4 color:COLOR;
            };
            struct CoverOutput {
                float4 pos:SV_POSITION;
                float4 tint:TEXCOORD0;
                float3 space:TEXCOORD1;
            };

            CoverOutput Vert(CoverInput a)
            {
                CoverOutput o;
                int k=(int)round(a.uv.z);
                float winter=_VysotaSeasons.x;
                float bloom=_VysotaSeasons.y+.38*_VysotaSeasons.z;
                float3 world=a.pos;
                float3 tint=a.color.rgb*a.color.rgb;
                float opacity=winter;
                if(k==0)
                {
                    world.y=world.y*winter-(1-winter)*.13;
                    opacity=saturate(winter*1.5);
                }
                if(k==1&&a.uv.w>1)
                {
                    world.y=lerp(a.uv.w,world.y,winter);
                }
                if(k==2||k==3)
                {
                    opacity=bloom;
                    world.y*=.46+.54*bloom;
                    world.x+=world.y*.08*sin(floor(_SeasonWind.x*14)/8+world.z*.4+world.x*.62);
                }
                if(k==4)opacity=_VysotaSeasons.w;
                if(k==6)
                {
                    float4 stamp=_Boots[(int)round(a.uv.w)];
                    float s=sin(stamp.z),c=cos(stamp.z);
                    world.xz=stamp.xy+float2(c*a.pos.x+s*a.pos.z,-s*a.pos.x+c*a.pos.z);
                    world.y=.013;
                    float age=1+_SeasonWind.x-stamp.w;
                    opacity=step(.5,stamp.w)*smoothstep(.21,.9,winter)*(1-smoothstep(4,14,age));
                }
                float facing=saturate(dot(a.n,float3(-.38,.63,.68)));
                float3 light=_VysotaAmbient.rgb*(.8+.2*a.n.y)+_VysotaSun.rgb*facing;
                if(k==0||k==1||k==6)
                {
                    float glow=saturate(dot(a.n,float3(-.21,.86,.44)));
                    light=light*float3(.78,.9,1.03)+glow*float3(.03,.044,.082);
                }
                o.tint=float4(tint*light,opacity);
                o.space=world;
                o.pos=TransformWorldToHClip(world);
                return o;
            }
            half4 Frag(CoverOutput i):SV_Target
            {
                // A world-aligned stipple recedes with thaw instead of swimming with the lens.
                float2 cell=floor((i.space.xz+i.space.y*float2(.71,.51))*21);
                float speck=frac(52.982*frac(dot(cell,float2(.06711056,.00583715))));
                clip(i.tint.a-speck-.001);
                float3 c=i.tint.rgb*(.89+.17*speck);
                #if defined(UNITY_COLORSPACE_GAMMA)
                    c=sqrt(max(0,c));
                #endif
                return half4(AerialPerspective(c,i.pos),1);
            }
            ENDHLSL
        }
    }
}
