Shader "Vysota/Country"
{
    Properties
    {
        _Loom ("Material grain", 2D) = "white" {}
        _Meadow ("Meadow", 2D) = "white" {}
        _Sun ("Sunlight", Vector) = (1,1,1,1)
        _Ambient ("Sky light", Vector) = (0.65,0.65,0.65,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Village"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "VysotaFog.hlsl"
            TEXTURE2D(_Loom); SAMPLER(sampler_Loom);
            TEXTURE2D(_Meadow); SAMPLER(sampler_Meadow);
            CBUFFER_START(UnityPerMaterial)
                float4 _Sun;
                float4 _Ambient;
            CBUFFER_END
            struct Input {
                float3 pos : POSITION;
                float3 normal : NORMAL;
                float4 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Output {
                float4 clipPos : SV_POSITION;
                float4 uv : TEXCOORD0;
                half3 lit : COLOR;
                float2 coord : TEXCOORD1;
            };
            Output Vert(Input a)
            {
                Output o;
                float3 world = TransformObjectToWorld(a.pos);
                // Only grass tips, leaves and pennants move. Quantize the breeze at 14 fps.
                float breeze = floor(_Time.y * 14.0) * (1.0 / 14.0);
                float gust = sin(dot(world.xz, float2(.78,.34)) + breeze * 1.8)
                           + .43 * sin(1.56 * world.z + breeze * 2.7);
                world.xz += float2(.085,.048) * gust * a.color.a;
                float3 n = TransformObjectToWorldNormal(a.normal);
                float facing = saturate(dot(n, float3(-.38,.63,.68)));
                float3 light = _Ambient.rgb * (.80 + .20 * n.y) + _Sun.rgb * facing;
                // Local station lights paint two small warm pools on the platform and meadow.
                float3 v = world - float3(.81,.9,17);
                float3 w = world - float3(-4.55,.85,1.5);
                float3 d = world - float3(8.5,1,0);
                float pools = saturate(1 - dot(v,v) * .104) + saturate(1 - dot(w,w) * .15)
                            + saturate(1 - dot(d,d) * .063);
                light += float3(1.30,.58,.19) * pools * pools * _Sun.w;
                float3 tint = a.color.rgb * a.color.rgb;
                o.lit = tint * lerp(light, float3(1.35,1.24,1.09), a.uv.w);
                o.clipPos = TransformWorldToHClip(world);
                o.coord = world.xz / 64 + .5;
                o.uv = a.uv;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                float mat = max(0, floor(i.uv.z+.5));
                float2 cell = float2(fmod(mat,4), floor(mat / 4));
                float2 uv = (cell + frac(i.uv.xy)) * float2(.25,.5);
                float grain = SAMPLE_TEXTURE2D(_Loom, sampler_Loom, uv).r;
                half3 c = i.lit * (grain * 1.38);
                if (i.uv.z < -.5)
                    c *= SAMPLE_TEXTURE2D(_Meadow, sampler_Meadow, i.coord).rgb;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    c = sqrt(max(c,0));
                #endif
                return half4(AerialPerspective(c, i.clipPos), 1);
            }
            ENDHLSL
        }
    }
}