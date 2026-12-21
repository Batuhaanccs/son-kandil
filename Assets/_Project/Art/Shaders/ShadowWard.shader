// Son Kandil — a curtain of living dark. Chunky noise crawls upward; the edge burns when the kandil tears it.
Shader "SonKandil/Shadow Ward"
{
    Properties
    {
        _Dark ("Dark", Color) = (0.015,0.005,0.03,1)
        [HDR] _Edge ("Glow", Color) = (0.75,0.06,0.30,1)
        [HDR] _Burn ("Burning edge", Color) = (5,1.7,0.3,1)
        _Dissolve ("Dissolve", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest+10" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Dark, _Edge, _Burn;
                float _Dissolve;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float2 m : TEXCOORD1; };
            V Vert(A v)
            {
                V o;
                o.cs = TransformObjectToHClip(v.p.xyz);
                o.uv = v.uv;
                o.m = v.uv * float2(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21));
                return o;
            }
            float H(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float N(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(H(i), H(i + float2(1,0)), f.x), lerp(H(i + float2(0,1)), H(i + 1), f.x), f.y);
            }
            half4 Frag(V i) : SV_Target
            {
                float2 p = floor(i.m * 14) / 14;
                float t = floor(_Time.y * 12) / 12;
                float n = N(p * 1.1 - float2(0, t * .7)) * .6 + N(p * 2.7 + float2(t * .3, -t * 1.3)) * .4;
                float2 e = min(i.uv, 1 - i.uv);
                float hem = smoothstep(0, .16, min(e.x, 1 - i.uv.y));
                clip(n + hem * .8 - .42);
                float d = _Dissolve * 1.25;
                clip(n - d + .06);
                // Smoke bands with thin glowing seams, like a curtain of coal about to catch.
                float seam = abs(n - .60);
                half3 c = _Dark.rgb * (1 + 3 * step(.5, n));
                c = lerp(c, _Edge.rgb * .22, step(seam, .055));
                c = lerp(c, _Edge.rgb, step(seam, .018));
                c = lerp(c, _Burn.rgb, (d > 0) * step(n, d + .08));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
