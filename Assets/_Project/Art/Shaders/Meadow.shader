// Son Kandil — grass, flowers and blossoms. Every plant is folded into its root and unfolds when the land
// under it wakes (Wake.hlsl). Vertex: position = root, uv1 = corner seen from the root + moment of birth,
// uv2 = own rhythm + how far it bends. Lit like the ground it stands on, so it never looks pasted.
Shader "SonKandil/Meadow"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Sheet (4 x 2)", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0.45
        _Wind ("Wind (metres, speed)", Vector) = (0.16, 1.5, 0, 0)
        _Through ("Light that shines through", Range(0,2)) = 0.7
        [HDR] _Birth ("Glow while it unfolds", Color) = (1.5,0.95,0.3,1)
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint, _Birth;
            float4 _Wind;
            half _Cutoff, _Through;
        CBUFFER_END
        #include "Wake.hlsl"
        struct A { float3 root : POSITION; float2 uv : TEXCOORD0; float4 reach : TEXCOORD1; float2 sway : TEXCOORD2; };
        struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; float3 look : TEXCOORD2; };   // look: fog, freshness, height share

        V Unfold(A v)
        {
            V o;
            float3 root = TransformObjectToWorld(v.root);
            float g = saturate((WakeAt(root) - v.reach.w) / 0.3);
            float open = g * g * (3 - 2 * g) * (1 + 0.22 * sin(g * 3.14159));          // a little too far, then back
            float3 p = root + v.reach.xyz * open;
            float t = _Time.y * _Wind.y + root.x * 0.31 + root.z * 0.23;
            float gust = 0.6 + 0.4 * sin(_Time.y * 0.45 + root.x * 0.05 - root.z * 0.07);
            p.xz += (float2(sin(t), cos(t * 0.8 + 1.0)) * 0.6 + sin(t * 2.3 + v.sway.x * 6.28) * 0.4) * _Wind.x * gust * v.sway.y * open;
            // It gives way to the feet of the watchman.
            float2 off = root.xz - _WakeLamp.xz;
            float near = saturate(1 - length(off) / 1.3) * step(abs(root.y - _WakeLamp.y), 1.5);
            p.xz += normalize(off + 1e-4) * near * 0.7 * v.sway.y;
            p.y -= near * 0.45 * v.sway.y * v.reach.y;
            o.ws = p;
            o.cs = TransformWorldToHClip(p);
            o.uv = v.uv;
            o.look = float3(ComputeFogFactor(o.cs.z), 1 - g, v.sway.y);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Unfold
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            half4 Frag(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(c.a - _Cutoff);
                half3 albedo = c.rgb * _Tint.rgb * lerp(0.55h, 1.0h, saturate(i.look.z + 0.15h));    // darker near the ground
                Light main = GetMainLight(TransformWorldToShadowCoord(i.ws));
                half3 view = normalize(GetCameraPositionWS() - i.ws);
                half through = pow(saturate(dot(-view, main.direction)), 3) * _Through;
                half3 light = main.color * main.shadowAttenuation * (0.35h + 0.5h * saturate(main.direction.y) + through) + SampleSH(half3(0, 1, 0));
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.ws;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.ws, half4(1,1,1,1));
                    light += l.color * (l.distanceAttenuation * (0.45h + 0.4h * saturate(l.direction.y)));
                LIGHT_LOOP_END
                #endif
                half peak = max(light.r, max(light.g, light.b));
                light *= peak > 1.0h ? (1.0h + 0.45h * (1.0h - exp((1.0h - peak) * 0.55h))) / peak : 1.0h;
                half3 color = albedo * light + _Birth.rgb * (c.g * i.look.y * i.look.y);
                return half4(MixFog(color, i.look.x), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Unfold
            #pragma fragment Frag
            half4 Frag(V i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff);
                return i.cs.z;
            }
            ENDHLSL
        }
    }
}
