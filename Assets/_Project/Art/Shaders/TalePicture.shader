// A painted page of the tale: lamps and embers in the painting flicker, and the page burns away to show the next one.
// Everything happens on the painting's own pixel grid, so nothing looks finer than the drawing.
Shader "SonKandil/TalePicture"
{
    Properties
    {
        [PerRendererData] _MainTex ("Painting", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Burn ("Burnt away", Range(0,1)) = 0
        [HDR] _EdgeColor ("Burning edge", Color) = (1.6,0.62,0.12,1)
        _Flicker ("Lamp flicker", Range(0,1)) = 0.35
        _Clock ("Clock", Float) = 0
        _Foot ("Dark foot for the words (height)", Range(0,1)) = 0.42
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            half4 _Color, _EdgeColor;
            float _Burn, _Flicker, _Clock, _Foot;

            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };

            V vert(A i)
            {
                V o;
                o.p = TransformObjectToHClip(i.p.xyz);
                o.c = i.c * _Color;
                o.uv = i.uv;
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }

            float Noise(float2 p)
            {
                float2 c = floor(p), f = p - c;
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(c), Hash(c + float2(1, 0)), f.x), lerp(Hash(c + float2(0, 1)), Hash(c + float2(1, 1)), f.x), f.y);
            }

            half4 frag(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float2 cell = floor(i.uv * _MainTex_TexelSize.zw);

                // Bright texels are flames and what they light: every patch breathes at its own pace.
                half peak = max(c.r, max(c.g, c.b));
                float2 patch = cell / 26.0;
                float breath = Noise(patch + float2(0, _Clock * 1.3)) + 0.5 * Noise(patch * 2.7 - float2(_Clock * 2.9, 0)) - 0.75;
                c.rgb *= 1.0 + breath * _Flicker * 2.0 * smoothstep(0.3, 0.85, peak);

                c.rgb *= lerp(0.16, 1.0, smoothstep(_Foot * 0.3, _Foot, (cell.y + 0.5) * _MainTex_TexelSize.y));

                float paper = Noise(cell / 58.0) * 0.6 + Noise(cell / 17.0) * 0.28 + Noise(cell / 5.0) * 0.09 + Hash(cell) * 0.03;
                float left = paper + 0.12 - _Burn * 1.24;       // how much of this texel's paper is still there
                clip(left);
                half burning = step(0.001, _Burn), ember = saturate(1.0 - left / 0.032) * burning;
                half charred = saturate(1.0 - left / 0.13) * burning;
                c.rgb = lerp(c.rgb * (1.0 - charred * 0.92), _EdgeColor.rgb, smoothstep(0.1, 0.75, ember));
                return half4(c.rgb * i.c.rgb, i.c.a);
            }
            ENDHLSL
        }
    }
}
