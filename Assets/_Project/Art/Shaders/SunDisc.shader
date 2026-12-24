// Son Kandil — the sun in all its states: swallowed (a black disc with a thin burning ring), cracking open,
// whole, and as the small glory around the wick of the kandil. A quad that always faces the camera,
// drawn on a coarse grid so it belongs to the same picture as everything else.
Shader "SonKandil/Sun Disc"
{
    Properties
    {
        [HDR] _Core ("Light inside", Color) = (5.5,4.1,1.9,1)
        [HDR] _Corona ("Corona", Color) = (2.6,1.05,0.22,1)
        _Dark ("Dead face", Color) = (0.012,0.004,0.010,1)
        _Size ("Share of the quad the disc fills", Range(0,0.95)) = 0.42
        _Crack ("Cracked open", Range(0,1)) = 1
        _Reach ("Corona reach", Range(0.02,1)) = 0.35
        _Rays ("Number of rays", Range(0,24)) = 11
        _RayPower ("Ray strength", Range(0,2)) = 0.7
        _Grid ("Pixels across", Range(16,256)) = 96
        _Alpha ("Strength", Range(0,1)) = 1
        [Toggle] _Fogged ("Hidden by fog", Float) = 0
        [Toggle] _Horizon ("Comes up behind the painted mountains", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+5" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Core, _Corona, _Dark;
                float _Size, _Crack, _Reach, _Rays, _RayPower, _Grid, _Alpha, _Fogged, _Horizon;
            CBUFFER_END
            struct Varyings { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; float3 way : TEXCOORD2; };

            Varyings Vert(float4 p : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 middle = TransformObjectToWorld(float3(0,0,0));
                float width = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                float height = length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21));
                float3 right = UNITY_MATRIX_I_V._m00_m10_m20, up = UNITY_MATRIX_I_V._m01_m11_m21;
                float3 ws = middle + right * (p.x * width) + up * (p.y * height);
                o.way = ws - GetCameraPositionWS();
                o.cs = TransformWorldToHClip(ws);
                o.uv = uv * 2 - 1;
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            float H(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float N(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(H(i), H(i + float2(1,0)), f.x), lerp(H(i + float2(0,1)), H(i + 1), f.x), f.y);
            }
            // Distance between the two nearest seeds: the seams of a broken plate.
            float Seam(float2 p)
            {
                float2 c = floor(p), f = p - c; float a = 9, b = 9;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                {
                    float2 g = float2(x, y), s = g + float2(H(c + g), H(c + g + 37.0)) * 0.9 - f;
                    float d = dot(s, s);
                    if (d < a) { b = a; a = d; } else b = min(b, d);
                }
                return sqrt(b) - sqrt(a);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_Horizon > 0.5) clip(normalize(i.way).y - 0.038);
                float t = floor(_Time.y * 12) / 12;
                float2 q = (floor(i.uv * _Grid * 0.5) + 0.5) / (_Grid * 0.5);
                float r = length(q), a = atan2(q.y, q.x);
                half3 color = 0;
                half alpha = 0;
                if (r < _Size)
                {
                    float2 p = q / _Size;
                    float open = _Crack * _Crack * 1.35;
                    float seam = min(Seam(p * 2.3 + 11.0), Seam(p * 5.1 + 3.0) + 0.10 * (1 - _Crack));
                    // The cracks start in the middle and run outwards.
                    half broken = step(seam, open * 0.62 - (r / _Size) * 0.22 * (1 - _Crack)) * step(0.001, _Crack);
                    broken = max(broken, step(0.93, _Crack));
                    half boil = 0.85h + 0.15h * step(0.5, N(p * 6 + t * 0.7));
                    half limb = smoothstep(1.0, 0.86, r / _Size);
                    half3 light = lerp(_Corona.rgb * 1.6h, _Core.rgb * boil, limb);
                    half ring = step(0.955, r / _Size);
                    color = lerp(_Dark.rgb, light, max(broken, ring));
                    alpha = 1;
                }
                else
                {
                    float d = (r - _Size) / _Reach;
                    float licks = N(float2(a * 3.0 + t * 0.4, r * 5 - t * 1.6)) * 0.6 + N(float2(a * 8.0 - t * 0.6, r * 9 - t * 2.4)) * 0.4;
                    float ray = pow(abs(sin(a * _Rays * 0.5 + 0.35 * sin(t * 0.5))), 7) * _RayPower * (0.7 + 0.3 * sin(t * 1.7 + a * 3));
                    float glow = saturate(1 - d * (1.35 - 0.65 * licks) / (1 + ray));
                    glow = floor(glow * glow * 9 + 0.35) / 9;                   // a few clear steps, no soft gradient
                    glow *= saturate((1 - r) * 6);
                    color = _Corona.rgb * glow * lerp(0.35, 1.15, _Crack);
                    alpha = 0;
                }
                half clear = _Fogged > 0.5 ? ComputeFogIntensity(i.fog) : 1;
                return half4(color, alpha) * (_Alpha * clear);
            }
            ENDHLSL
        }
    }
}
