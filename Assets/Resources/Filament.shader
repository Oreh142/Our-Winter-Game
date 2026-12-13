Shader "Vysota/Filament" {
    SubShader {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; half4 col:COLOR; };
            V Vert(float3 v:POSITION, half4 tint:COLOR) {
                V o; o.pos=TransformObjectToHClip(v);o.col=tint;return o;
            }
            half4 Frag(V i):SV_Target {return i.col;}
            ENDHLSL
        }
    }
}