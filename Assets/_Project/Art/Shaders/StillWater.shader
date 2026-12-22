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
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _Shine, _Heat;
                float _Texel, _Flow;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float fog : TEXCOORD1; };
            V Vert(float4 p : POSITION)
            {
                V o; o.ws = TransformObjectToWorld(p.xyz); o.cs = TransformWorldToHClip(o.ws); o.fog = ComputeFogFactor(o.cs.z); return o;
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
                float2 p = floor(i.ws.xz * _Texel) / _Texel;
                float t = floor(_Time.y * 10) / 10 * _Flow;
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
