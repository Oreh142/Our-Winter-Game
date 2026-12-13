Shader "Vysota/Print"
{
    Properties { _MainTex ("Frame",2D)="white"{} _Hurt ("Hurt",Float)=0 _Menu ("Menu",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            float _Hurt,_Menu;
            struct V { float4 pos:SV_POSITION;float2 uv:TEXCOORD0; };
            V Vert(float4 v:POSITION,float2 uv:TEXCOORD0){
                V o;o.pos=TransformObjectToHClip(v.xyz);o.uv=uv;return o;
            }
            half4 Frag(V i):SV_Target{
                float2 uv=i.uv;
                float3 c=LinearToSRGB(max(0,SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb));
                float2 xy=uv-.5;
                float vignette=dot(xy,xy);
                c*=1.026-.63*vignette;
                c=c*float3(1.035,1.016,.964)+float3(.009,.004,.027);
                c=lerp(c,float3(.9,.128,.042),_Hurt*saturate(vignette*2.9+.055));
                float title=smoothstep(.08,.6,uv.x);
                c=lerp(c,lerp(c*float3(.23,.28,.31)+float3(.041,.055,.048),c,title)*(.67+.33*smoothstep(0,.27,uv.y)),_Menu);
                float2 px=floor(uv*_MainTex_TexelSize.zw);
                float2 b=fmod(px,2),d=fmod(floor(px*.5),2);
                float bayer=((2*b.x+3*b.y-4*b.x*b.y)*4+2*d.x+3*d.y-4*d.x*d.y+.5)/16;
                float grain=frac(52.982*frac(dot(px+floor(_Time.y*17),float2(.0671,.00584))))-.5;
                c=floor(saturate(c)*31+bayer*.78+grain*.41+.11)/31;
                return half4(SRGBToLinear(saturate(c)),1);
            }
            ENDHLSL
        }
    }
}