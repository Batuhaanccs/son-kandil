// Procedural night sky for the steppe: horizon-to-zenith gradient that matches the fog colour,
// hashed star field that twinkles, a soft moon disc with a halo, and a faint glow band low on the
// horizon. Point-sampled star cells keep it in line with the game's chunky pixel look.
Shader "SonKandil/NightSky"
{
    Properties
    {
        _ZenithColor ("Zenith", Color) = (0.02, 0.025, 0.06, 1)
        _HorizonColor ("Horizon", Color) = (0.07, 0.08, 0.13, 1)
        _GroundColor ("Below horizon", Color) = (0.04, 0.045, 0.07, 1)
        _HorizonGlow ("Horizon glow", Color) = (0.18, 0.12, 0.12, 1)
        _GlowHeight ("Glow height", Range(0.01, 0.5)) = 0.12
        _StarDensity ("Star cells", Range(50, 800)) = 320
        _StarThreshold ("Star rarity", Range(0.9, 0.999)) = 0.985
        _StarBrightness ("Star brightness", Range(0, 4)) = 1.6
        _TwinkleSpeed ("Twinkle speed", Range(0, 10)) = 2.5
        _MoonDirection ("Moon direction", Vector) = (-0.35, 0.45, 0.82, 0)
        _MoonColor ("Moon", Color) = (0.85, 0.88, 1.0, 1)
        _MoonSize ("Moon size", Range(0.0002, 0.02)) = 0.0008
        _MoonHalo ("Moon halo", Range(0, 2)) = 0.45
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor, _HorizonColor, _GroundColor, _HorizonGlow, _MoonColor;
                float4 _MoonDirection;
                float _GlowHeight, _StarDensity, _StarThreshold, _StarBrightness, _TwinkleSpeed, _MoonSize, _MoonHalo;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;

                half3 col = lerp(_HorizonColor.rgb, _ZenithColor.rgb, saturate(pow(max(h, 0), 0.55)));
                col = lerp(col, _GroundColor.rgb, saturate(-h * 6));
                col += _HorizonGlow.rgb * exp(-abs(h) / _GlowHeight) * 0.6;

                // Stars: one candidate per cubic cell, fading out near the horizon haze.
                float3 cell = floor(d * _StarDensity);
                float r = Hash(cell);
                if (r > _StarThreshold && h > 0.02)
                {
                    float tw = 0.65 + 0.35 * sin(_Time.y * _TwinkleSpeed * (0.5 + r) + r * 80.0);
                    float bright = (r - _StarThreshold) / (1 - _StarThreshold);
                    col += _StarBrightness * bright * tw * saturate(h * 5) * half3(0.9, 0.92, 1.0);
                }

                float3 md = normalize(_MoonDirection.xyz);
                float c = dot(d, md);
                float disc = smoothstep(1 - _MoonSize, 1 - _MoonSize * 0.7, c);
                float halo = pow(saturate(c), 180) * _MoonHalo + pow(saturate(c), 12) * _MoonHalo * 0.15;
                col = lerp(col, _MoonColor.rgb * 1.4, disc) + _MoonColor.rgb * halo;

                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
