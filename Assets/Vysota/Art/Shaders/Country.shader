Shader "Vysota/Country"
{
    Properties
    {
        [Toggle] _Island ("Island FBX", Float) = 0
        [Toggle] _Plants ("Live meadow", Float) = 0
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
            #include "SeasonPalette.hlsl"
            TEXTURE2D(_Loom); SAMPLER(sampler_Loom);
            TEXTURE2D(_Meadow); SAMPLER(sampler_Meadow);
            CBUFFER_START(UnityPerMaterial)
                float4 _Sun;
                float4 _Ambient;
                float _Island;
                float _Plants;
            CBUFFER_END
            float4 _VysotaSun, _VysotaAmbient;
            struct Input {
                float3 pos : POSITION;
                float3 normal : NORMAL;
                float4 uv : TEXCOORD0;
                float2 swatch : TEXCOORD1;
                half4 color : COLOR;
            };
            struct Output {
                float4 clipPos : SV_POSITION;
                float4 uv : TEXCOORD0;
                half3 lit : COLOR;
                float2 coord : TEXCOORD1;
                float3 surface : TEXCOORD2;
                half3 paint : TEXCOORD3;
            };
            Output Vert(Input a)
            {
                Output o;
                // FBX carries two pairs of UVs. Live vehicle meshes use a single float4.
                if (_Island > .5) a.uv.zw = a.swatch;
                bool daylight = (_Island > .5 || _Plants > .5) && _VysotaAmbient.w > 0;
                float4 sun = daylight ? _VysotaSun : _Sun;
                float3 ambient = daylight ? _VysotaAmbient.rgb : _Ambient.rgb;
                float3 world = TransformObjectToWorld(a.pos);
                // The farm has 64 px swatches. Enamel, wildlife and vehicles
                // use a separate 32 px atlas and must retain their own colours.
                uint width,height;
                _Loom.GetDimensions(width,height);
                float exposed=(width==256 || _Plants > .5) && daylight ? 1 : 0;
                if(_Plants<.5&&exposed>.5&&a.uv.z==5&&world.y>0&&world.y<.61)
                    world.y*=1-.59*_VysotaSeasons.x;
                // Only grass tips, leaves and pennants move. Quantize the breeze at 14 fps.
                float breeze = floor(_Time.y * 14.0) * (1.0 / 14.0);
                float gust = sin(dot(world.xz, float2(.78,.34)) + breeze * 1.8)
                           + .43 * sin(1.56 * world.z + breeze * 2.7);
                world.xz += float2(.085,.048) * gust * a.color.a;
                float3 n = TransformObjectToWorldNormal(a.normal);
                float facing = saturate(dot(n, float3(-.38,.63,.68)));
                float3 light = ambient * (.80 + .20 * n.y) + sun.rgb * facing;
                // Local station lights paint two small warm pools on the platform and meadow.
                float3 v = world - float3(.81,.9,17);
                float3 w = world - float3(-4.55,.85,1.5);
                float3 d = world - float3(8.5,1,0);
                float pools = saturate(1 - dot(v,v) * .104) + saturate(1 - dot(w,w) * .15)
                            + saturate(1 - dot(d,d) * .063);
                light += float3(1.30,.58,.19) * pools * pools * sun.w;
                float3 tint=a.color.rgb;
                if(exposed>.5&&a.uv.z==5)tint=SeasonalPlants(tint,world,n.y);
                o.lit=lerp(light,float3(1.35,1.24,1.09),a.uv.w);
                o.paint=tint*tint;
                o.surface=float3(world.y,n.y,exposed);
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
                float3 pigment=i.paint*(grain*1.38);
                float3 world=float3((i.coord.x-.5)*64,i.surface.x,(i.coord.y-.5)*64);
                if (i.uv.z < -.5)
                {
                    float3 soil=SAMPLE_TEXTURE2D(_Meadow,sampler_Meadow,i.coord).rgb;
                    pigment=i.surface.z>.5 ? SeasonalSoil(soil,world.xz,grain*1.38) : soil*(grain*1.38);
                }
                else if(i.surface.z>.5)
                    pigment=SeasonDeposit(pigment,world,i.surface.y,mat,grain*1.38,i.uv.w);
                half3 c=pigment*i.lit;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    c = sqrt(max(c,0));
                #endif
                if (_Island > .5 && _VysotaAmbient.w == 0) return half4(c, 1);
                return half4(AerialPerspective(c, i.clipPos), 1);
            }
            ENDHLSL
        }
    }
}
