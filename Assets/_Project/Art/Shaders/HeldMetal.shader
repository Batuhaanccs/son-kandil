// Son Kandil — what the watchman holds, and the furniture of the levels. Polished metal is painted rather than simulated: the reflected
// direction picks a tone from a small banded horizon (floor, dark line, sky), so highlights slide over
// barrels and bowls as he turns, and stay readable at the game's low resolution.
Shader "SonKandil/Held Metal"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Colour", Color) = (1,1,1,1)
        _Deep ("Tone in the dark band", Color) = (0.1,0.05,0.05,1)
        [HDR] _Glint ("Glint", Color) = (1.6,1.2,0.7,1)
        _Polish ("Polish (0 = matte)", Range(0,1)) = 1
        _Steps ("Tone steps", Range(2,16)) = 7
        _LampDir ("Lamp direction in view space", Vector) = (-0.75,0.1,0.45,0)
        [HDR] _LampColor ("Lamp colour", Color) = (0.62,0.40,0.22,1)
        [HDR] _Emission ("Own light", Color) = (0,0,0,1)
        [Toggle] _Held ("In his hands (kandil light, no shadow, no fog)", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _Deep, _Glint, _LampColor, _Emission;
            float4 _LampDir;
            half _Polish, _Steps, _Held;
        CBUFFER_END
        #include "Devour.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _DEVOUR
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; float fog : TEXCOORD3; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                #if defined(_DEVOUR)
                float left = _Held > 0.5 ? 100.0 : DevourLeft(i.positionWS);
                clip(left);
                #endif
                float3 n = normalize(i.normalWS) * (front ? 1 : -1), v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;

                Light main = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half sun = lerp(saturate(dot(n, main.direction)) * main.shadowAttenuation, saturate(dot(n, main.direction) * 0.7h + 0.3h) * 0.6h, _Held);
                half3 light = main.color * sun + SampleSH(n);
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1,1,1,1));
                    light += l.color * (saturate(dot(n, l.direction) * 0.7h + 0.3h) * l.distanceAttenuation * lerp(l.shadowAttenuation, 1.0h, _Held));
                LIGHT_LOOP_END
                #endif
                half peak = max(light.r, max(light.g, light.b));
                light *= peak > 1.0h ? (1.0h + 0.5h * (1.0h - exp((1.0h - peak) * 0.5h))) / peak : 1.0h;

                // The kandil hangs to the left of everything he holds.
                float3 lampDir = normalize(mul((float3x3)UNITY_MATRIX_I_V, _LampDir.xyz));
                half lamp = saturate(dot(n, lampDir) * 0.65h + 0.35h);
                half3 all = light * lerp(1.0h, 0.8h, _Held) + _LampColor.rgb * (lamp * lamp * _Held);

                float3 r = reflect(-v, n);
                half floorTone = lerp(0.12h, 0.46h, saturate(-r.y)), skyTone = lerp(1.0h, 0.26h, sqrt(saturate(r.y)));
                half tone = lerp(floorTone, skyTone, smoothstep(-0.05, 0.12, r.y));
                tone += 0.12h * sin(atan2(r.x, r.z) * 3.0h + r.y * 4.0h);
                tone = floor(saturate(tone) * _Steps + 0.5h) / _Steps;
                half3 metal = lerp(_Deep.rgb, base, tone) * (0.40h + 0.95h * tone);
                half spark = saturate(dot(r, lampDir)) * _Held;
                half glint = step(0.93h, spark) * 0.55h + step(0.982h, spark) * 0.9h;
                half rim = step(0.80h, 1.0h - saturate(dot(n, v))) * 0.10h;

                half3 color = lerp(base, metal, _Polish) * all + _Glint.rgb * ((glint + rim) * _Polish * saturate(0.25h + dot(all, 0.4h)));
                color += _Emission.rgb;
                color = lerp(MixFog(color, i.fog), color, _Held);
                #if defined(_DEVOUR)
                color = DevourGlow(color, left, i.positionWS);
                #endif
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_fragment _ _DEVOUR
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V Vert(A v)
            {
                float3 ws = TransformObjectToWorld(v.p.xyz), n = TransformObjectToWorldNormal(v.n);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 dir = normalize(_LightPosition - ws);
                #else
                float3 dir = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, n, dir));
                #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                V o;
                o.cs = cs;
                o.ws = ws;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                #if defined(_DEVOUR)
                clip(_Held > 0.5 ? 1.0 : DevourLeft(i.ws));
                #endif
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _DEVOUR
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V Vert(float4 p : POSITION) { V o; o.ws = TransformObjectToWorld(p.xyz); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 Frag(V i) : SV_Target
            {
                #if defined(_DEVOUR)
                clip(_Held > 0.5 ? 1.0 : DevourLeft(i.ws));
                #endif
                return i.cs.z;
            }
            ENDHLSL
        }
    }
}
