// Son Kandil — expanding sacred golden flame shockwave ring for [V] Kandil Parlamasi.
// Pixelated PSX noise edge, additive amber-gold core, fades smoothly with _Alpha.
Shader "SonKandil/KandilShockwave"
{
    Properties
    {
        [HDR] _CoreColor ("Core Color", Color) = (3.4, 2.05, 0.55, 1)
        [HDR] _EdgeColor ("Edge Color", Color) = (2.8, 0.72, 0.14, 1)
        _Alpha ("Alpha", Range(0,1)) = 1
        _Thickness ("Ring Thickness", Range(0.03, 0.45)) = 0.16
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend One One

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _EdgeColor;
                half _Alpha;
                half _Thickness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half Hash(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 19.19);
                return (half)frac(p.x * p.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 centered = i.uv * 2.0 - 1.0;
                float r = length(centered);
                if (r > 1.0) discard;

                float angle = atan2(centered.y, centered.x);
                float2 qCell = floor(float2(angle * 10.0, r * 18.0 - _Time.y * 8.0));
                half noise = Hash(qCell) * 0.08h;

                half inner = 1.0h - _Thickness;
                half ring = smoothstep(inner - 0.12h, inner + 0.02h, (half)r + noise) * (1.0h - smoothstep(0.92h, 1.0h, (half)r));
                half innerGlow = saturate((half)r * (half)r) * 0.22h * (1.0h - smoothstep(0.88h, 1.0h, (half)r));
                half3 col = lerp(_EdgeColor.rgb, _CoreColor.rgb, saturate(ring * 1.15h));
                half intensity = (ring + innerGlow) * _Alpha;
                return half4(col * intensity, intensity);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
