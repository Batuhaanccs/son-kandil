// Son Kandil — the flame on the wick: a quad that faces the camera around its own foot, drawn on a
// coarse grid with a handful of colours so it burns like the painted one on the title screen.
Shader "SonKandil/Wick Flame"
{
    Properties
    {
        [HDR] _Core ("Core", Color) = (3.2,2.6,1.5,1)
        [HDR] _Body ("Body", Color) = (2.6,1.25,0.22,1)
        [HDR] _Edge ("Edge", Color) = (1.5,0.34,0.04,1)
        _Foot ("Foot", Color) = (0.25,0.35,0.9,1)
        _Size ("Width, height", Vector) = (0.05,0.08,0,0)
        _Grid ("Pixels across, up", Vector) = (15,24,0,0)
        _Sway ("Sway", Range(0,1)) = 0.35
        _Rate ("Frames per second", Range(4,30)) = 14
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Core, _Body, _Edge, _Foot;
                float4 _Size, _Grid;
                float _Sway, _Rate;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(float4 p : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 foot = TransformObjectToWorld(float3(0,0,0));
                float scale = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                float3 right = UNITY_MATRIX_I_V._m00_m10_m20;
                float3 at = foot + (right * ((uv.x - 0.5) * _Size.x) + float3(0,1,0) * (uv.y * _Size.y)) * scale;
                o.positionCS = TransformWorldToHClip(at);
                o.uv = uv;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + float2(1,1)), f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = floor(_Time.y * _Rate) / _Rate;
                float2 uv = (floor(i.uv * _Grid.xy) + 0.5) / _Grid.xy;
                float y = uv.y, lick = Noise(float2(uv.x * 4.0, y * 4.0 - t * 5.5));
                float bend = (sin(t * 3.1) * 0.6 + sin(t * 7.3 + 1.7) * 0.4 + (lick - 0.5) * 1.6) * _Sway * y * y;
                float height = 0.86 + 0.14 * sin(t * 5.0) * sin(t * 8.7);
                float k = saturate(y / height);
                float width = pow(k + 0.02, 0.42) * pow(1.0 - k, 0.85) * 1.62;
                float d = abs(uv.x * 2.0 - 1.0 - bend) / max(width, 0.001) + (lick - 0.45) * 0.55 * k;
                clip(1.0 - d);
                half4 c = d < 0.42 && k < 0.62 ? _Core : d < 0.74 && k < 0.86 ? _Body : _Edge;
                if (k < 0.10) c = lerp(_Foot, c, 0.35);
                return half4(c.rgb, 1);
            }
            ENDHLSL
        }
    }
}
