// Procedural night & steppe sky: horizon-to-zenith gradient matching the fog colour,
// hashed star field that twinkles, chunky pixelated drifting cloud bands lit by the moon
// and horizon glow, and a moon/sun disc with a real crimson corona during Blood Moon eclipse.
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
        _CloudDensity ("Cloud density", Range(0, 1)) = 0.32
        _CloudSpeed ("Cloud drift speed", Range(0, 0.25)) = 0.016
        _Eclipse ("Eclipse amount", Range(0, 1)) = 0.0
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
                float _CloudDensity, _CloudSpeed, _Eclipse;
            CBUFFER_END

            float _PreDawnWarmth;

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

            float Hash2(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash2(i);
                float b = Hash2(i + float2(1.0, 0.0));
                float c = Hash2(i + float2(0.0, 1.0));
                float d = Hash2(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;

                half3 col = lerp(_HorizonColor.rgb, _ZenithColor.rgb, saturate(pow(max(h, 0), 0.55)));
                col = lerp(col, _GroundColor.rgb, saturate(-h * 6));
                col += _HorizonGlow.rgb * exp(-abs(h) / _GlowHeight) * 0.6;

                // Approaching Anatolian dawn glow rising along the steppe horizon during the final 24 seconds of night.
                if (_PreDawnWarmth > 0.001)
                {
                    float dawnBand = exp(-max(h, 0.0) * 6.5) * smoothstep(-0.08, 0.04, h);
                    float eastBias = saturate(0.55 + 0.45 * d.x);
                    half3 dawnCol = lerp(half3(0.85, 0.24, 0.14), half3(1.15, 0.66, 0.24), saturate(dawnBand * 1.4));
                    col += dawnCol * (dawnBand * eastBias * _PreDawnWarmth * 0.85);
                }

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

                // Blood Moon Eclipse: umbra darkens the moon centre leaving a blazing crimson corona ring.
                if (_Eclipse > 0.001)
                {
                    float umbra = smoothstep(1 - _MoonSize * 0.85, 1 - _MoonSize * 0.45, c) * _Eclipse;
                    float coronaRing = smoothstep(1 - _MoonSize * 2.6, 1 - _MoonSize * 1.05, c) * (1.0 - umbra * 0.92);
                    half3 eclipseCore = half3(0.06, 0.01, 0.015);
                    half3 coronaColor = half3(1.85, 0.22, 0.08);
                    half3 litDisc = lerp(_MoonColor.rgb * 1.4, eclipseCore, umbra);
                    col = lerp(col, litDisc, disc);
                    col += _MoonColor.rgb * halo * (1.0 - _Eclipse * 0.55);
                    col += coronaColor * (coronaRing * _Eclipse * 1.15 + pow(saturate(c), 42) * _Eclipse * 0.35);
                }
                else
                {
                    col = lerp(col, _MoonColor.rgb * 1.4, disc) + _MoonColor.rgb * halo;
                }

                // Chunky pixelated drifting steppe clouds above the horizon.
                if (_CloudDensity > 0.01 && h > 0.015)
                {
                    float2 proj = d.xz / (h + 0.22);
                    float2 quant = floor(proj * 18.0) / 18.0;
                    float2 drift = float2(_Time.y * _CloudSpeed, _Time.y * _CloudSpeed * 0.37);
                    float n1 = ValueNoise(quant * 1.35 + drift);
                    float n2 = ValueNoise(quant * 2.9 - drift * 0.65);
                    float cloud = saturate((n1 * 0.65 + n2 * 0.35) - (0.76 - _CloudDensity * 0.42));
                    cloud = smoothstep(0.0, 0.26, cloud) * smoothstep(0.015, 0.18, h) * (0.45 + 0.45 * _CloudDensity);

                    half3 cloudBase = lerp(_ZenithColor.rgb * 0.72, _HorizonColor.rgb * 1.18, saturate(1.0 - h * 1.4));
                    half moonRim = (half)(pow(saturate(c), 18) * (0.55 + _MoonHalo * 0.4));
                    half3 cloudTint = cloudBase + _MoonColor.rgb * moonRim * 0.45 + _HorizonGlow.rgb * exp(-h * 5.0) * 0.28;
                    col = lerp(col, cloudTint, cloud * 0.72);
                }

                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
