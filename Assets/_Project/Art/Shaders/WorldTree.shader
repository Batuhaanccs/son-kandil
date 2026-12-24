// Son Kandil — Ulu Kayin. uv1 holds the way from every vertex to the place it grows out of and the moment it is
// born; _Growth from 0 to 1 unfolds the whole tree. Vertex R = occlusion, G = how much the wind moves it, B = own shade.
Shader "SonKandil/World Tree"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Bark or leaves", 2D) = "white" {}
        [Toggle(_LEAVES)] _Leaves ("Leaves", Float) = 0
        _Growth ("Growth", Range(0,1)) = 1
        _Glow ("Light of the lamps inside", Range(0,1)) = 0
        _Heart ("Heart of the crown (metres above the root, radius)", Vector) = (26, 16, 0, 0)
        [HDR] _HeartColor ("Colour of the lamps", Color) = (1.5,0.85,0.3,1)
        _Wind ("Wind", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float _Growth, _Glow, _Wind;
            float4 _Heart;
            half4 _HeartColor;
        CBUFFER_END
        struct A { float3 p : POSITION; float3 n : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float4 slide : TEXCOORD1; };

        float3 Grown(A v, out float s)
        {
            s = smoothstep(v.slide.w, v.slide.w + 0.07, _Growth * 1.08);
            float3 p = v.p + v.slide.xyz * (1 - s);
            float t = _Time.y * 0.9 + p.x * 0.12 + p.z * 0.09;
            p.xz += float2(sin(t) + 0.4 * sin(t * 2.7 + p.y), cos(t * 0.8)) * (v.color.g * _Wind * 0.45 * s);
            return p;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _LEAVES
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 color : COLOR; float3 os : TEXCOORD3; float2 look : TEXCOORD4; };
            V Vert(A v)
            {
                V o;
                float s;
                o.os = Grown(v, s);
                o.ws = TransformObjectToWorld(o.os);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(v.n);
                o.uv = v.uv;
                o.color = v.color;
                o.look = float2(ComputeFogFactor(o.cs.z), s);
                return o;
            }
            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                clip(i.look.y - 0.002);
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float3 view = normalize(GetCameraPositionWS() - i.ws), n = normalize(i.n);
                #if defined(_LEAVES)
                clip(c.a - 0.5h);
                // A cluster seen edge-on would be a line.
                float3 face = normalize(cross(ddx(i.ws), ddy(i.ws)));
                clip(abs(dot(face, view)) - 0.2);
                c.rgb *= lerp(0.86h, 1.12h, i.color.b);
                #else
                c.rgb *= lerp(half3(1, 1, 1), half3(0.46h, 0.30h, 0.21h), i.color.b * i.color.b);
                #endif
                Light main = GetMainLight(TransformWorldToShadowCoord(i.ws));
                half d = dot(n, main.direction);
                #if defined(_LEAVES)
                half lit = saturate(d * 0.62h + 0.38h) * main.shadowAttenuation;
                half through = pow(saturate(dot(-view, main.direction)), 3) * 0.9h + 0.28h * saturate(-d);
                half3 light = main.color * (lit + through * lerp(0.25h, 1.0h, main.shadowAttenuation) * half3(1, 0.86h, 0.45h));
                #else
                half3 light = main.color * (saturate(d * 0.85h + 0.15h) * main.shadowAttenuation);
                #endif
                light += SampleSH(n) * i.color.r;
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.ws;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.ws, half4(1,1,1,1));
                    light += l.color * (saturate(dot(n, l.direction) * 0.7h + 0.3h) * l.distanceAttenuation);
                LIGHT_LOOP_END
                #endif
                // Seventy lamps would be seventy lights; the crown knows only their sum.
                float3 toHeart = float3(0, clamp(i.os.y, _Heart.x - 10, _Heart.x + 10), 0) - i.os;
                float r = length(toHeart);
                light += _HeartColor.rgb * (_Glow * pow(saturate(1 - r / _Heart.y), 1.5) * (0.6h + 0.4h * abs(dot(n, toHeart / max(r, 0.01)))));
                half peak = max(light.r, max(light.g, light.b));
                light *= peak > 1.0h ? (1.0h + 0.5h * (1.0h - exp((1.0h - peak) * 0.55h))) / peak : 1.0h;
                // Young wood glows where it is still growing.
                half3 young = half3(1.8h, 1.15h, 0.4h) * (1 - smoothstep(0.55, 1.0, i.look.y));
                return half4(MixFog(c.rgb * light + young * c.rgb, i.look.x), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _LEAVES
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(A v)
            {
                V o;
                float s;
                float3 ws = TransformObjectToWorld(Grown(v, s));
                o.cs = TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(v.n), _LightDirection));
                #if UNITY_REVERSED_Z
                o.cs.z = min(o.cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                o.cs.z = max(o.cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.uv = v.uv;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                #if defined(_LEAVES)
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - 0.5h);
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
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _LEAVES
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(A v) { V o; float s; o.cs = TransformWorldToHClip(TransformObjectToWorld(Grown(v, s))); o.uv = v.uv; return o; }
            half4 Frag(V i) : SV_Target
            {
                #if defined(_LEAVES)
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - 0.5h);
                #endif
                return i.cs.z;
            }
            ENDHLSL
        }
    }
}
