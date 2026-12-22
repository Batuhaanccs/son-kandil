// Son Kandil — a wall of living dark. Smoke hangs in several depths behind each other, something looks out
// of it, and it thins and glows where the kandil comes near. The burst tears it open.
Shader "SonKandil/Shadow Ward"
{
    Properties
    {
        _Dark ("Dark", Color) = (0.012,0.004,0.022,1)
        _Smoke ("Smoke", Color) = (0.12,0.03,0.17,1)
        [HDR] _Edge ("Ragged edge", Color) = (0.42,0.035,0.30,1)
        [HDR] _Eyes ("Eyes", Color) = (3.4,0.9,0.12,1)
        [HDR] _Burn ("Burning edge", Color) = (5,1.7,0.3,1)
        _Reach ("Distance at which light bites it", Float) = 4.5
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
                half4 _Dark, _Smoke, _Edge, _Eyes, _Burn;
                float _Reach, _Dissolve;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 m : TEXCOORD0; float3 ws : TEXCOORD1; nointerpolation float2 size : TEXCOORD2; };

            V Vert(A v)
            {
                V o;
                o.ws = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.size = float2(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21));
                o.m = v.uv * o.size;
                return o;
            }

            float H(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float N(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(H(i), H(i + float2(1,0)), f.x), lerp(H(i + float2(0,1)), H(i + 1), f.x), f.y);
            }

            // Long rising strands: noise stretched upright and folded into ridges.
            float Strands(float2 p, float t)
            {
                p.x += (N(p * float2(.9, .6) - float2(0, t * .5)) - .5) * 1.3;
                float a = 1 - abs(2 * N(p * float2(1.5, .42) - float2(0, t * .55)) - 1);
                float b = 1 - abs(2 * N(p * float2(3.6, 1.1) - float2(t * .15, t * 1.1)) - 1);
                return a * a * .7 + b * b * a * .5;
            }

            // Slanted pairs that open, look for a while and close again.
            float Eyes(float2 p, float2 size, float t)
            {
                float2 cell = float2(1.7, 1.15), id = floor(p / cell), q = p - (id + .5) * cell;
                float h = H(id + 3.7);
                float2 middle = (id + .5) * cell;
                if (h < .5 || middle.y < .7 || middle.y > size.y * .7 || middle.x < 1.2 || middle.x > size.x - 1.2) return 0;
                q -= (float2(H(id + 9.1), H(id + 5.3)) - .5) * .5;
                float scale = lerp(.75, 1.5, H(id + 1.9));
                float2 e = float2(abs(q.x) - .15 * scale, q.y) / scale;
                float open = smoothstep(.15, .3, sin(t * (.35 + h * .4) + h * 40));
                e.y -= e.x * .45;
                float lid = .034 * open * (1 - abs(e.x) / .1);
                return (abs(e.x) < .1 && abs(e.y) < lid && abs(e.x - .01) > .012) ? 1 : 0;
            }

            half4 Frag(V i) : SV_Target
            {
                float2 p = (floor(i.m * 20) + .5) / 20;
                float t = floor(_Time.y * 14) / 14;
                float3 look = i.ws - GetCameraPositionWS();
                float dist = length(look);
                look /= max(dist, .01);
                float3 right = normalize(UNITY_MATRIX_M._m00_m10_m20), up = normalize(UNITY_MATRIX_M._m01_m11_m21), into = normalize(UNITY_MATRIX_M._m02_m12_m22);
                float2 slide = float2(dot(look, right), dot(look, up)) / max(abs(dot(look, into)), .35);

                // The rim: tongues of dark that lick upward and sideways.
                float n = N(p * float2(1.2, .8) - float2(0, t * .9)) * .6 + N(p * float2(3.1, 2.1) + float2(t * .25, -t * 1.6)) * .4;
                float rim = min(min(p.x, i.size.x - p.x), (i.size.y - p.y) * .7) - n * 1.5;
                // Light bites holes into it when the kandil is near.
                float heat = saturate((_Reach - dist) / _Reach);
                float body = min(rim, (n - heat * .42) * 2.2);
                clip(body);
                float d = _Dissolve * 1.25;
                clip(n - d + .06);

                half3 c = _Dark.rgb;
                [unroll] for (int k = 3; k >= 0; k--)
                {
                    float s = Strands(p + slide * (.25 + k * .8) + k * 13.7, t * (1 - k * .15));
                    c = lerp(c, _Smoke.rgb * (1 - k * .2), saturate(s * 1.5 - .55) * .55);
                }
                float2 fine = (floor(i.m * 40) + .5) / 40;
                c = lerp(c, _Eyes.rgb, Eyes(fine + slide * .5, i.size, _Time.y));
                c = lerp(c, _Edge.rgb, step(body, .11) * .35 + step(body, .04) * .65);
                c += _Edge.rgb * heat * heat * .3 * n;
                c = lerp(c, _Burn.rgb, (d > 0) * step(n, d + .08));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
