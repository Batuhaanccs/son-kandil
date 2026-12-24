// Son Kandil — lit, fogged, instanced billboard sprite for enemies and characters.
// - Cylindrical billboard in the vertex stage (turns around Y only, stays upright).
// - Lit by the main light (with shadows) and additional lights through URP Forward+.
// - Alpha-tested ShadowCaster pass grounds 2D sprites onto the 3D courtyard and steppe.
// - Subtle pixel-edge rim silhouette catches moon and firelight so figures read cleanly.
// - Emission map (glowing eyes) pierces fog via ComputeFogIntensity and scales with _EyeBoost.
// - Per-instance flipbook frame, hit flash, ember dissolve and eye boost via GPU instancing.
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
        _MaxLight ("Maximum Light", Range(0.5,16)) = 16
        _Wrap ("Diffuse Wrap", Range(0,1)) = 0.5
        _FogEmissionKeep ("Emission Kept Through Fog", Range(0,1)) = 0.85
        [HDR] _FlashColor ("Hit Flash Color", Color) = (3,3,3,1)
        _FlashKeep ("Drawing Kept In Flash", Range(0,1)) = 0
        _RimStrength ("Edge Rim Strength", Range(0,1)) = 0.22
        _RimColor ("Edge Rim Tint", Color) = (0.72, 0.78, 0.95, 1)
        _OutlineColor ("Silhouette Line (alpha = strength, off by default)", Color) = (1, 0.86, 0.62, 0)
        _OutlineFar ("Silhouette Line: near, full (metres)", Vector) = (6, 24, 0, 0)
        _FarLift ("Brighter When Far", Range(0,2)) = 0
        [HDR] _DissolveColor ("Dissolve Ember Color", Color) = (3.4, 1.05, 0.18, 1)
        _DissolveWidth ("Dissolve Edge Width", Range(0.02, 0.3)) = 0.12
        // Per-instance (set from script via MaterialPropertyBlock)
        _Frame ("Frame", Float) = 0
        _Flash ("Flash", Range(0,1)) = 0
        _Dissolve ("Dissolve", Range(0,1)) = 0
        _EyeBoost ("Eye Boost", Float) = 1
        [Toggle] _Free ("Turned by script, not by the shader", Float) = 0
        [HideInInspector] _Flip ("Mirrored", Float) = 0
        [HideInInspector] _Shard ("Torn Piece (middle, roll, number)", Vector) = (0,0,0,0)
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
            float4 _BaseMap_TexelSize;
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _FlashColor;
            half _FlashKeep;
            half4 _RimColor;
            half4 _OutlineColor;
            float4 _OutlineFar;
            half _FarLift;
            half4 _DissolveColor;
            float4 _Frames;
            float4 _OmitRect;
            half _Cutoff;
            half _Wrap;
            half _MinLight;
            half _MaxLight;
            half _FogEmissionKeep;
            half _RimStrength;
            half _DissolveWidth;
            half _Free;
        CBUFFER_END

        UNITY_INSTANCING_BUFFER_START(PerInstance)
            UNITY_DEFINE_INSTANCED_PROP(float, _Frame)
            UNITY_DEFINE_INSTANCED_PROP(float, _Flash)
            UNITY_DEFINE_INSTANCED_PROP(float, _Dissolve)
            UNITY_DEFINE_INSTANCED_PROP(float, _EyeBoost)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Shard)
            UNITY_DEFINE_INSTANCED_PROP(float, _Flip)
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
            if (_Free > 0.5) return TransformObjectToWorld(positionOS);
            return originWS + right * positionOS.x * scale.x + float3(0, 1, 0) * positionOS.y * scale.y;
        }

        float2 Mirrored(float2 uv) { return float2(UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Flip) > 0.5 ? 1 - uv.x : uv.x, uv.y); }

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

        // A torn piece of the drawing: xy = its middle, z = roll, w = piece number (0 = whole drawing)
        // plus how brightly its torn edge glows (.0 to .99).
        float2 ShardCorner(float2 positionOS, float2 uv, float4 shard)
        {
            if (shard.w < 0.5) return positionOS;
            float2 p = uv - shard.xy;
            float s = sin(shard.z), c = cos(shard.z);
            return float2(p.x * c - p.y * s, p.x * s + p.y * c);
        }

        static const float2 ShardMiddles[7] = { float2(0.50, 0.80), float2(0.27, 0.62), float2(0.73, 0.62), float2(0.50, 0.55), float2(0.36, 0.33), float2(0.64, 0.33), float2(0.50, 0.12) };

        // Cuts one piece out of the drawing and returns the glow of its torn edge.
        half ClipShard(float2 uv, float4 shard)
        {
            if (shard.w < 0.5) return 0;
            float2 cell = floor(uv * 48.0);
            float2 p = (cell + 0.5) / 48.0 + (frac(sin(float2(dot(floor(cell / 3), float2(12.9, 78.2)), dot(floor(cell / 3), float2(39.3, 11.1)))) * 43758.5) - 0.5) * 0.055;
            int nearest = 0;
            float best = 9, second = 9;
            for (int k = 0; k < 7; k++)
            {
                float2 d = p - ShardMiddles[k];
                float q = dot(d, d);
                if (q < best) { second = best; best = q; nearest = k; }
                else second = min(second, q);
            }
            if (nearest != (int)floor(shard.w) - 1) discard;
            float edge = sqrt(second) - sqrt(best);
            return (half)(step(edge, 0.055) * (edge < 0.024 ? 1.0 : 0.4) * frac(shard.w));
        }

        half PixelHash(float2 uv)
        {
            float2 cell = floor(uv * 36.0);
            float h = frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
            return (half)h;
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
                float2 localUV    : TEXCOORD4;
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
                input.positionOS.xy = ShardCorner(input.positionOS.xy, input.uv, UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Shard));
                float3 originWS, normalWS;
                float3 positionWS = BillboardWorldPosition(input.positionOS.xyz, originWS, normalWS);
                o.positionWS = positionWS;
                o.normalWS = normalWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.localUV = input.uv;
                o.uv = FrameUV(Mirrored(input.uv), UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Frame));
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
                half torn = ClipShard(input.localUV, UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Shard));
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                clip(albedo.a - _Cutoff);

                // Pixelated ash/ember dissolve (for death and dawn sunlight burning)
                half dissolve = (half)UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Dissolve);
                half dissolveEdge = 0;
                if (dissolve > 0.001h)
                {
                    half noise = PixelHash(input.localUV) * 0.72h + (1.0h - (half)input.localUV.y) * 0.28h;
                    half threshold = dissolve * (1.0h + _DissolveWidth);
                    clip(noise - threshold);
                    dissolveEdge = 1.0h - saturate((noise - threshold) / max(_DissolveWidth, 0.001h));
                }

                half3 n = normalize(input.normalWS);

                // Main light (moon/sun) with shadows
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

                half3 color = albedo.rgb * clamp(lighting, _MinLight, _MaxLight);

                // Crisp 1-texel silhouette rim along top/side alpha edges so 2D sprites read clearly in fog
                if (_RimStrength > 0.001h)
                {
                    float2 stepUV = _BaseMap_TexelSize.xy;
                    float2 grid = max(_Frames.xy, 1);
                    float2 cellMin = floor(input.uv * grid) / grid;
                    float2 cellMax = cellMin + 1.0 / grid - stepUV * 0.5;
                    half aUp = input.uv.y + stepUV.y < cellMax.y ? SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv + float2(0, stepUV.y)).a : 0;
                    half aL  = input.uv.x - stepUV.x > cellMin.x ? SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv - float2(stepUV.x, 0)).a : 0;
                    half aR  = input.uv.x + stepUV.x < cellMax.x ? SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv + float2(stepUV.x, 0)).a : 0;
                    half edge = saturate((1.0h - aUp) * 0.9h + (1.0h - min(aL, aR)) * 0.45h);
                    half3 rimLight = max(mainLight.color * 0.55h + lighting * 0.35h, half3(0.08h, 0.1h, 0.16h));
                    color += rimLight * _RimColor.rgb * (edge * _RimStrength);
                }

                // Far away a figure is a handful of pixels: it is lifted off the rock behind it and drawn round with a pale line,
                // never thinner than one pixel of the screen.
                half away = 0;
                if (_OutlineColor.a > 0.001h)
                {
                    away = (half)smoothstep(_OutlineFar.x, _OutlineFar.y, distance(input.positionWS, GetCameraPositionWS()));
                    color *= 1.0h + _FarLift * away;
                }

                color = MixFog(color, input.fogFactor);

                if (_OutlineColor.a > 0.001h)
                {
                    float2 cells = max(_Frames.xy, 1), lo = floor(input.uv * cells) / cells, hi = lo + 1.0 / cells;
                    float2 w = max(_BaseMap_TexelSize.xy, fwidth(input.localUV) / cells);
                    float2 u0 = input.uv + float2(0, w.y), u1 = input.uv - float2(0, w.y), u2 = input.uv + float2(w.x, 0), u3 = input.uv - float2(w.x, 0);
                    half solid = 1;
                    solid = min(solid, u0.y < hi.y ? SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, u0, 0).a : 0);
                    solid = min(solid, u1.y > lo.y ? SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, u1, 0).a : 1);
                    solid = min(solid, u2.x < hi.x ? SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, u2, 0).a : 0);
                    solid = min(solid, u3.x > lo.x ? SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, u3, 0).a : 0);
                    half lineHere = step(solid, _Cutoff) * _OutlineColor.a * lerp(0.3h, 1.0h, away) * (1.0h - dissolve);
                    color = lerp(color, _OutlineColor.rgb, lineHere);
                }

                // Glowing eyes: added after fog using ComputeFogIntensity so Exp/Exp2 fog preserves eye glow.
                half eyeBoost = max(0.0h, (half)UNITY_ACCESS_INSTANCED_PROP(PerInstance, _EyeBoost));
                half3 eyeTint = eyeBoost > 1.05h ? lerp(_EmissionColor.rgb, half3(3.2h, 0.25h, 0.12h), saturate((eyeBoost - 1.0h) * 0.65h)) : _EmissionColor.rgb;
                half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * eyeTint * eyeBoost;
                half fogKeep = lerp(1.0h, (half)ComputeFogIntensity(input.fogFactor), 1.0h - _FogEmissionKeep);
                color += emission * fogKeep;

                // Glowing ember edge while dissolving
                if (dissolveEdge + torn > 0.001h)
                    color = lerp(color, _DissolveColor.rgb, max(dissolveEdge * dissolveEdge, torn));

                // Hit flash
                half flash = (half)UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Flash);
                half3 struck = _FlashColor.rgb * lerp(half3(1, 1, 1), albedo.rgb * 1.6h + 0.04h, _FlashKeep);
                color = lerp(color, struck, flash);

                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            Cull Off
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _OMIT_ATLAS_REGION
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float2 localUV    : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                input.positionOS.xy = ShardCorner(input.positionOS.xy, input.uv, UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Shard));
                float3 originWS = TransformObjectToWorld(float3(0, 0, 0));
                float3 scale = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), 1);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirWS = normalize(_LightPosition - originWS);
                #else
                    float3 lightDirWS = _LightDirection;
                #endif
                float3 flatDir = float3(lightDirWS.x, 0, lightDirWS.z);
                float3 forward = length(flatDir) > 1e-4 ? normalize(flatDir) : float3(0, 0, 1);
                float3 right = float3(forward.z, 0, -forward.x);
                float3 positionWS = originWS + right * input.positionOS.x * scale.x + float3(0, 1, 0) * input.positionOS.y * scale.y;
                if (_Free > 0.5) positionWS = TransformObjectToWorld(input.positionOS.xyz);
                positionWS = ApplyShadowBias(positionWS, forward, lightDirWS);
                o.positionCS = TransformWorldToHClip(positionWS);
                #if UNITY_REVERSED_Z
                    o.positionCS.z = min(o.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    o.positionCS.z = max(o.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.localUV = input.uv;
                o.uv = FrameUV(Mirrored(input.uv), UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Frame));
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                ClipProp(input.uv);
                ClipShard(input.localUV, UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Shard));
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a - _Cutoff);
                half dissolve = (half)UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Dissolve);
                if (dissolve > 0.001h)
                {
                    half noise = PixelHash(input.localUV) * 0.72h + (1.0h - (half)input.localUV.y) * 0.28h;
                    clip(noise - dissolve * (1.0h + _DissolveWidth));
                }
                return 0;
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
                float2 localUV    : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                input.positionOS.xy = ShardCorner(input.positionOS.xy, input.uv, UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Shard));
                float3 originWS, normalWS;
                o.positionCS = TransformWorldToHClip(BillboardWorldPosition(input.positionOS.xyz, originWS, normalWS));
                o.localUV = input.uv;
                o.uv = FrameUV(Mirrored(input.uv), UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Frame));
                return o;
            }

            half Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                ClipProp(input.uv);
                ClipShard(input.localUV, UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Shard));
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a - _Cutoff);
                half dissolve = (half)UNITY_ACCESS_INSTANCED_PROP(PerInstance, _Dissolve);
                if (dissolve > 0.001h)
                {
                    half noise = PixelHash(input.localUV) * 0.72h + (1.0h - (half)input.localUV.y) * 0.28h;
                    clip(noise - dissolve * (1.0h + _DissolveWidth));
                }
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
