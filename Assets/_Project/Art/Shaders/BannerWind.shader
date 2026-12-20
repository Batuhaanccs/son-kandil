// Son Kandil — wind-animated Seljuk cloth banner shader (URP Forward+ lit, fogged, alpha-cutout).
// Anchored at top edge (uv.y == 1) and driven globally by _BannerWindStrength / _BannerWindSpeed
// so banners gently sway on Durgun Ay and whip fiercely in Karayel & Kara Firtina.
Shader "SonKandil/BannerWind"
{
    Properties
    {
        [MainTexture] _BaseMap ("Banner Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        _MinLight ("Minimum Light", Range(0,1)) = 0.08
        _Wrap ("Diffuse Wrap", Range(0,1)) = 0.55
    }

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite On

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Cutoff;
                half _MinLight;
                half _Wrap;
            CBUFFER_END

            float _BannerWindStrength;
            float _BannerWindSpeed;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 posOS = v.positionOS.xyz;
                float3 rootWS = TransformObjectToWorld(float3(0, 0, 0));
                float phase = rootWS.x * 0.37 + rootWS.z * 0.29;

                float strength = max(0.14, _BannerWindStrength);
                float speed = max(1.6, _BannerWindSpeed);
                // Pinned at top (uv.y == 1), free at bottom (uv.y == 0).
                float flex = saturate(1.0 - v.uv.y);
                float flex2 = flex * flex;

                float wave1 = sin(_Time.y * speed - flex * 4.2 + phase);
                float wave2 = sin(_Time.y * (speed * 1.73) - flex * 7.8 + v.uv.x * 2.4 + phase * 1.7) * 0.38;
                float gust = 0.65 + 0.35 * sin(_Time.y * 0.85 + phase * 0.5);

                posOS.z += (wave1 + wave2) * 0.32 * strength * gust * flex2;
                posOS.x += sin(_Time.y * (speed * 0.7) + flex * 2.5 + phase) * 0.12 * strength * flex2;

                VertexPositionInputs vp = GetVertexPositionInputs(posOS);
                o.positionCS = vp.positionCS;
                o.positionWS = vp.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half WrapDiffuse(half3 n, half3 l)
            {
                return saturate((abs(dot(n, l)) + _Wrap) / (1.0h + _Wrap));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                clip(tex.a - _Cutoff);

                half3 n = normalize(i.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 lighting = mainLight.color * (WrapDiffuse(n, mainLight.direction) * mainLight.shadowAttenuation);
                lighting += SampleSH(n);

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    Light light = GetAdditionalLight(lightIndex, i.positionWS);
                    lighting += light.color * (WrapDiffuse(n, light.direction) * light.distanceAttenuation);
                }
                #endif
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, i.positionWS);
                    lighting += light.color * (WrapDiffuse(n, light.direction) * light.distanceAttenuation);
                LIGHT_LOOP_END
                #endif

                half3 color = tex.rgb * max(lighting, _MinLight);
                color = MixFog(color, i.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
