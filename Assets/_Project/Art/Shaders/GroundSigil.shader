// Son Kandil — fire drawn on the floor: a running ring (_Radius, _Width) and a slowly filling sign (_Fill), in square pixels.
Shader "SonKandil/Ground Sigil"
{
    Properties
    {
        [HDR] _Hot ("Hot", Color) = (4,2.2,.7,1)
        [HDR] _Edge ("Edge", Color) = (2.2,.35,.08,1)
        _Radius ("Radius", Range(0,1)) = .8
        _Width ("Half width", Range(0,1)) = .05
        _Fill ("Fill", Range(0,1)) = 0
        _Fade ("Fade", Range(0,1)) = 1
        _Texel ("Texels per metre", Range(4,40)) = 11
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -2, -2
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Hot, _Edge;
                float _Radius, _Width, _Fill, _Fade, _Texel;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float2 p : TEXCOORD0; float2 size : TEXCOORD1; };
            V Vert(float4 v : POSITION, float2 uv : TEXCOORD0)
            {
                V o;
                o.cs = TransformObjectToHClip(v.xyz);
                float scale = length(float3(UNITY_MATRIX_M[0].x, UNITY_MATRIX_M[1].x, UNITY_MATRIX_M[2].x));
                o.size = scale.xx * .5;
                o.p = (uv * 2 - 1) * o.size;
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
                float2 p = (floor(i.p * _Texel) + .5) / _Texel;
                float t = floor(_Time.y * 14) / 14;
                float q = length(p) / i.size.x;
                float n = N(p * 2.6 + t * float2(1.7, -2.3)) * .65 + N(p * 6.1 - t * 3.1) * .35;
                float ring = 1 - abs(q - _Radius) / max(_Width * (.7 + n * .9), 1e-4);
                float inside = step(q, _Radius);
                // The sign fills from the middle outward; spokes keep it from reading as a plain disc.
                float a = atan2(p.y, p.x);
                float spokes = step(.55, abs(sin(a * 4 + q * 5))) * .35;
                float fill = inside * step(q, _Radius * _Fill) * (.45 + n * .5) + inside * step(.001, _Fill) * spokes * .5;
                float heat = max(saturate(ring), fill) * _Fade;
                clip(heat - .12);
                half3 c = lerp(_Edge.rgb, _Hot.rgb, smoothstep(.35, .95, heat + n * .2));
                return half4(c * saturate(heat * 1.6), saturate(heat));
            }
            ENDHLSL
        }
    }
}
