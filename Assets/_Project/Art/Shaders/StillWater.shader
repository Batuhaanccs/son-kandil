// Son Kandil — shallow dark water: pixel ripples, glints that follow the lights, soft shore from the depth buffer.
Shader "SonKandil/Still Water"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.01,0.05,0.06,0.86)
        _Shine ("Shine", Color) = (0.25,0.75,0.7,1)
        [HDR] _Heat ("Heat (lava)", Color) = (0,0,0,1)
        _Texel ("Texels per metre", Range(4,40)) = 12
        _Flow ("Flow", Range(0,2)) = 0.35
        [Toggle] _Fall ("Falls down a wall", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _DEVOUR
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _Shine, _Heat;
                float _Texel, _Flow, _Fall;
            CBUFFER_END
            #include "Devour.hlsl"
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float fog : TEXCOORD1; float2 uv : TEXCOORD2; };
            V Vert(float4 p : POSITION, float2 uv : TEXCOORD0)
            {
                V o; o.ws = TransformObjectToWorld(p.xyz); o.cs = TransformWorldToHClip(o.ws); o.fog = ComputeFogFactor(o.cs.z); o.uv = uv; return o;
            }
            float H(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float N(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(H(i), H(i + float2(1,0)), f.x), lerp(H(i + float2(0,1)), H(i + 1), f.x), f.y);
            }
            float Wave(float2 p, float t) { return N(p * 0.9 + t) * 0.6 + N(p * 2.3 - t * 1.4) * 0.4; }
            half4 Frag(V i) : SV_Target
            {
                #if defined(_DEVOUR)
                clip(DevourLeft(i.ws));
                #endif
                float2 p = floor(i.ws.xz * _Texel) / _Texel;
                float t = floor(_Time.y * 10) / 10 * _Flow;
                if (_Fall > 0.5)
                {
                    // Ropes of melt: stretched downwards, ragged at the sides, hottest in the middle.
                    float2 q = floor(float2(i.ws.x + i.ws.z, i.ws.y) * _Texel) / _Texel;
                    float ropes = N(float2(q.x * 2.4, q.y * 0.35 + t * 2.2)) * 0.6 + N(float2(q.x * 5.0, q.y * 0.8 + t * 3.4)) * 0.4;
                    float side = abs(i.uv.x - 0.5) * 2;
                    clip(1.02 - side - 0.45 * N(float2(q.x * 3.0, q.y * 0.7 + t * 1.7)));
                    half heat = saturate(ropes * 1.25 - side * 0.35);
                    half3 melt = _Deep.rgb + _Heat.rgb * (0.10 + heat * heat);
                    return half4(MixFog(melt, i.fog), 1);
                }
                float w = Wave(p, t);
                float2 slope = float2(Wave(p + float2(0.12, 0), t) - w, Wave(p + float2(0, 0.12), t) - w) * 2.2;
                float3 n = normalize(float3(-slope.x, 1, -slope.y));
                float3 view = normalize(GetCameraPositionWS() - i.ws);
                half3 lit = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.ws;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.ws, half4(1,1,1,1));
                    half s = pow(saturate(dot(n, normalize(l.direction + view))), 60);
                    lit += l.color * l.distanceAttenuation * (0.05 + 2.5 * step(0.35, s));
                LIGHT_LOOP_END
                #endif
                half rim = pow(1 - saturate(dot(view, n)), 4);
                half3 c = _Deep.rgb + _Shine.rgb * (step(0.67, w) * 0.10 + rim * 0.22) + lit * _Shine.rgb;
                // Molten: a dark crust drifts over the glow.
                half crust = smoothstep(0.42, 0.62, w);
                c += _Heat.rgb * (0.12 + 0.88 * crust) * (0.8 + 0.2 * step(0.7, w));
                return half4(MixFog(c, i.fog), saturate(_Deep.a + rim * 0.1));
            }
            ENDHLSL
        }
    }
}
