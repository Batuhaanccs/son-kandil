// Son Kandil — pixelated PSX boiling pitch & ember puddle shader for the gatehouse PitchPool.
// Organic noisy puddle edge, dark bubbling obsidian tar crust, glowing molten-fire veins and flames.
Shader "SonKandil/PitchPool"
{
    Properties
    {
        _TarColor ("Tar Crust Color", Color) = (0.05, 0.03, 0.03, 1)
        [HDR] _FireColor ("Molten Vein Color", Color) = (2.8, 0.72, 0.10, 1)
        [HDR] _HotColor ("Core Ember Color", Color) = (3.4, 1.55, 0.25, 1)
        _Fade ("Fade", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TarColor;
                half4 _FireColor;
                half4 _HotColor;
                half _Fade;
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

            float Hash2(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash2(i), Hash2(i + float2(1, 0)), f.x),
                            lerp(Hash2(i + float2(0, 1)), Hash2(i + float2(1, 1)), f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Chunky PSX texel grid across the puddle
                float2 q = floor(i.uv * 48.0) / 48.0;
                float2 c = q * 2.0 - 1.0;
                float r = length(c);

                float edgeNoise = Noise(c * 3.8 + float2(1.7, -2.3)) * 0.26 + Noise(c * 7.5) * 0.10;
                float mask = 1.0 - smoothstep(0.68, 0.94, r + edgeNoise - 0.16);
                if (mask < 0.05) discard;

                // Animated bubbling fire veins across dark tar
                float t = _Time.y;
                float n1 = Noise(c * 4.5 + float2(t * 0.45, -t * 0.35));
                float n2 = Noise(c * 8.2 + float2(-t * 0.6, t * 0.5));
                float swirl = n1 * 0.6 + n2 * 0.4;

                float veins = smoothstep(0.42, 0.72, swirl);
                float hotSpots = smoothstep(0.66, 0.86, swirl);
                float rimBurn = smoothstep(0.45, 0.85, r + edgeNoise * 0.5) * mask;

                half3 col = lerp(_TarColor.rgb, _FireColor.rgb, saturate((half)(veins * 0.88 + rimBurn * 0.65)));
                col = lerp(col, _HotColor.rgb, saturate((half)hotSpots));

                half alpha = saturate((half)mask * _Fade * 0.94h);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
