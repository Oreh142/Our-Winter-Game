Shader "Vysota/FarmWeave"
{
    Properties
    {
        [Toggle(_PAINTED)] _Painted("Use diffuse atlas", Float) = 0
        _MainTex("Diffuse", 2D) = "white" {}
        _Tint("Diffuse tint", Color) = (1,1,1,1)
        _Light("Painted emission", Range(0,1)) = 0
        _Opacity("Coverage", Range(0, 1)) = 1
        _Hands("Foreground", Float) = 0
        _Sail("High wind", Float) = 0
        _Patina("Metal edge", Float) = 0
        _Flash("Hit flash", Range(0, 1)) = 0
        _Guide("Building preview", Color) = (0,0,0,0)
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Source", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Destination", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _PAINTED
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "VysotaFog.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Opacity, _Hands, _Sail, _Flash, _Patina;
                half4 _Guide, _Tint;
                half _Light;
            CBUFFER_END
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _VysotaSun, _VysotaAmbient;
            struct Input
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };
            struct Output
            {
                float4 positionCS : SV_POSITION;

                float2 print : TEXCOORD0;
                half4 paint : COLOR;
            };

            Output Vert(Input v)
            {
                Output o;
                float3 p = v.positionOS.xyz;
                if (_Sail > 0)
                {
                    float h = max(-p.y - .25, 0.);
                    p.xz += h * float2(.21 * sin(2.3*h + p.z + _Time.y * .65),
                                       .18 * cos(1.7*h + p.x + _Time.y * .71));
                }
                float3 world = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(world);

                // Preserve the relative depth of the hand and blade at walls.
                if (_Hands > 0)
                {
                    #if UNITY_REVERSED_Z
                        o.positionCS.z = lerp(o.positionCS.w, o.positionCS.z, .08);
                    #else
                        o.positionCS.z = lerp(UNITY_NEAR_CLIP_VALUE * o.positionCS.w, o.positionCS.z, .08);
                    #endif
                }
                half3 n = TransformObjectToWorldNormal(v.normalOS);
                half3 sun = _VysotaSun.rgb;
                half3 ambient = max(_VysotaAmbient.rgb,half3(.18,.235,.37));
                half lambert = saturate(dot(n, half3(-.38,.63,.68)));
                half3 lit = ambient * (.80h + .2h*n.y) + sun * floor(lambert * 5.99h) * .185h;
                #if defined(_PAINTED)
                o.paint = half4(lerp(lit, 1.22h, _Light), 1);
                o.print = v.uv;
                #else
                o.paint = v.color;
                o.paint.rgb = v.color.rgb * v.color.rgb * lerp(lit, 1.22h, v.color.a);
                if (_Patina > 0)
                {
                    // A fine copper rim against the sky, with broad dark faces.
                    half3 view = GetWorldSpaceNormalizeViewDir(world);
                    half grazing = 1.0h - saturate(dot(n, view));
                    half rim = grazing * grazing;
                    half gleam = rim * rim * (.26h + .74h * saturate(-n.x - .37h*n.y));
                    half edge = saturate(dot(n, normalize(half3(.75h,.27h,-.4h))));
                    half sheen = edge * edge * edge * edge * saturate(v.color.r * 3.3h);
                    o.paint.rgb = o.paint.rgb * .78h + gleam * (.119h*sun + .04h*ambient)
                        + sheen * (.115h*sun + .046h*ambient);
                }
                o.paint.rgb = lerp(o.paint.rgb, _Guide.rgb * (.62h + .57h*lambert), _Guide.a);
                o.print = v.uv * (_Hands > 0 ? 126 : 33);
                #endif
                return o;
            }
            float Noise(float2 p)
            {
                float3 h = frac(p.xyx * float3(.1031,.11369,.13787));
                h += dot(h, h.yzx + 19.19);
                return frac((h.x+h.y)*h.z);
            }
            half4 Frag(Output i) : SV_Target
            {

                #if defined(_PAINTED)
                half3 paint = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.print).rgb * _Tint.rgb;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    paint *= paint;
                #endif
                half3 rgb = paint * i.paint.rgb;
                #else
                // Printed imperfections adhere to each triangle as it moves.
                half n = Noise(floor(i.print));
                half blot = Noise(floor(i.print * float2(.22,.42)));
                half fleck = .79h + floor(n * 5) * .052h + floor(blot * 3) * .097h;
                half3 rgb = i.paint.rgb * lerp(fleck, 1.0h, i.paint.a);
                #endif
                rgb = lerp(rgb, half3(1,.49,.24), _Flash);
                #if defined(UNITY_COLORSPACE_GAMMA)
                    rgb = sqrt(max(rgb,0));
                #endif
                return half4(AerialPerspective(rgb,i.positionCS), _Opacity);
            }
            ENDHLSL
        }
    }
}
