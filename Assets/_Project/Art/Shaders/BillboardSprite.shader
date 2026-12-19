// Son Kandil — lit, fogged, instanced billboard sprite for enemies.
// - Cylindrical billboard in the vertex stage (turns around Y only, stays upright), so no
//   per-agent script has to rotate transforms.
// - Lit by the main light (with shadows) and every additional light (kandil, torches, muzzle
//   flashes) through URP's Forward+ cluster loop; wrapped diffuse keeps silhouettes readable.
// - Emission map (glowing eyes) is added after lighting and is not dimmed by darkness or fog.
// - Per-instance flipbook frame and hit flash via GPU instancing properties.
Shader "SonKandil/Billboard Sprite"
{
    Properties
    {
        [MainTexture] _BaseMap ("Sprite Atlas", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        _EmissionMap ("Emission Mask (eyes)", 2D) = "black" {}
        [HDR] _EmissionColor ("Emission Color", Color) = (2, 0.6, 0.1, 1)
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        _Frames ("Atlas Columns (x) / Rows (y)", Vector) = (1,1,0,0)
        [Toggle(_OMIT_ATLAS_REGION)] _Omit ("Replace painted prop with projectile", Float) = 0
        _OmitRect ("Prop bounds in atlas UV (min XY, max XY)", Vector) = (0,0,0,0)
        _MinLight ("Minimum Light", Range(0,1)) = 0
        _Wrap ("Diffuse Wrap", Range(0,1)) = 0.5
        _FogEmissionKeep ("Emission Kept Through Fog", Range(0,1)) = 0.85
        [HDR] _FlashColor ("Hit Flash Color", Color) = (3,3,3,1)
        // Per-instance (set from script via MaterialPropertyBlock)
        _Frame ("Frame", Float) = 0
        _Flash ("Flash", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);      SAMPLER(sampler_BaseMap);
        TEXTURE2D(_EmissionMap);  SAMPLER(sampler_EmissionMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _FlashColor;
            float4 _Frames;
            float4 _OmitRect;
            half _Cutoff;
            half _Wrap;
            half _MinLight;
            half _FogEmissionKeep;
        CBUFFER_END

        UNITY_INSTANCING_BUFFER_START(PerInstance)
            UNITY_DEFINE_INSTANCED_PROP(float, _Frame)
            UNITY_DEFINE_INSTANCED_PROP(float, _Flash)
        UNITY_INSTANCING_BUFFER_END(PerInstance)

        struct Attributes
        {
            float4 positionOS : POSITION;
            float2 uv         : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // Billboard: quad vertices are laid out in the camera's horizontal right axis and world up.
        float3 BillboardWorldPosition(float3 positionOS, out float3 originWS, out float3 normalWS)
        {
            originWS = TransformObjectToWorld(float3(0, 0, 0));
            float3 scale = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), 1);
            float3 toCamera = GetCameraPositionWS() - originWS;
            toCamera.y = 0;
            float3 forward = normalize(toCamera + float3(0, 0, 1e-5));
            float3 right = float3(forward.z, 0, -forward.x);
            normalWS = forward;
            return originWS + right * positionOS.x * scale.x + float3(0, 1, 0) * positionOS.y * scale.y;
        }

        float2 FrameUV(float2 uv, float frame)
        {
            float2 grid = max(_Frames.xy, 1);
            float f = floor(frame);
            float col = fmod(f, grid.x);
            float row = grid.y - 1 - floor(f / grid.x);   // frame 0 = top-left
            return (uv + float2(col, row)) / grid;
        }
        void ClipProp(float2 uv)
        {
            #if defined(_OMIT_ATLAS_REGION)
            if (all(uv >= _OmitRect.xy) && all(uv < _OmitRect.zw)) discard;
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _OMIT_ATLAS_REGION
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                float3 originWS, normalWS;
                float3 positionWS = BillboardWorldPosition(input.positionOS.xyz, originWS, normalWS);
                o.positionWS = positionWS;
                o.normalWS = normalWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = FrameUV(input.uv, UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Frame));
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half WrapDiffuse(half3 n, half3 l)
            {
                return saturate((dot(n, l) + _Wrap) / (1 + _Wrap));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                ClipProp(input.uv);
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                clip(albedo.a - _Cutoff);

                half3 n = normalize(input.normalWS);

                // Main light (moon) with shadows
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 lighting = mainLight.color * (WrapDiffuse(n, mainLight.direction) * mainLight.shadowAttenuation);

                // Ambient
                lighting += SampleSH(n);

                // Additional lights (Forward+ cluster loop or classic loop)
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();

                #if USE_CLUSTER_LIGHT_LOOP
                for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    Light light = GetAdditionalLight(lightIndex, input.positionWS);
                    lighting += light.color * (WrapDiffuse(n, light.direction) * light.distanceAttenuation);
                }
                #endif

                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS);
                    lighting += light.color * (WrapDiffuse(n, light.direction) * light.distanceAttenuation);
                LIGHT_LOOP_END
                #endif

                half3 color = albedo.rgb * max(lighting, _MinLight);
                color = MixFog(color, input.fogFactor);

                // Glowing eyes: added after fog, mostly unaffected by it, so they read in the dark.
                half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb;
                half fogKeep = lerp(1, saturate(input.fogFactor), 1 - _FogEmissionKeep);
                color += emission * fogKeep;

                // Hit flash
                half flash = UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Flash);
                color = lerp(color, _FlashColor.rgb, flash);

                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            Cull Off
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _OMIT_ATLAS_REGION

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                float3 originWS, normalWS;
                o.positionCS = TransformWorldToHClip(BillboardWorldPosition(input.positionOS.xyz, originWS, normalWS));
                o.uv = FrameUV(input.uv, UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Frame));
                return o;
            }

            half Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                ClipProp(input.uv);
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a - _Cutoff);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
