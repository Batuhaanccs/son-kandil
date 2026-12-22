// Son Kandil — the gate of the iron mountain. _Heat opens glowing cracks in cold iron, _Melt eats the slab
// from its middle outward behind a white-hot edge while what is left sags. Lit like the rest of the journey.
Shader "SonKandil/Molten Iron"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "grey" {}
        _BaseColor ("Colour", Color) = (0.62,0.68,0.78,1)
        [HDR] _Ember ("Crack colour", Color) = (3.6,0.85,0.12,1)
        [HDR] _White ("Melting edge", Color) = (5.0,2.6,0.8,1)
        _Middle ("Middle and half size (object x, z, half width, half height)", Vector) = (0,5,6,6)
        _Sag ("How far the last iron sags (metres)", Range(0,4)) = 1.6
        _Heat ("Heat", Range(0,1)) = 0
        _Melt ("Melted", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _Ember, _White;
            float4 _Middle;
            float _Sag, _Heat, _Melt;
        CBUFFER_END

        float Hash3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float Noise(float3 p)
        {
            float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
            return lerp(lerp(lerp(Hash3(i), Hash3(i + float3(1,0,0)), f.x), lerp(Hash3(i + float3(0,1,0)), Hash3(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(Hash3(i + float3(0,0,1)), Hash3(i + float3(1,0,1)), f.x), lerp(Hash3(i + float3(0,1,1)), Hash3(i + float3(1,1,1)), f.x), f.y), f.z);
        }
        // World position measured from the gate's own middle: 0 there, 1 at the rim.
        float2 FromMiddle(float3 ws)
        {
            float3 o = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
            return (float2(ws.x - o.x, ws.y - o.y) - _Middle.xy) / _Middle.zw;
        }
        float3 Sag(float3 ws)
        {
            float k = saturate(1.3 - length(FromMiddle(ws)));
            ws.y -= _Melt * _Melt * _Sag * k * (0.6 + 0.8 * Noise(float3(ws.x * 1.3, 0, 0)));
            return ws;
        }
        // Below zero: gone.
        float Left(float3 ws)
        {
            float3 cell = floor(ws * 14.0) / 14.0;
            float grain = Noise(cell * 1.1) * 0.65 + Noise(cell * 3.7) * 0.35;
            return length(FromMiddle(cell)) * 0.62 + grain * 0.5 + 0.04 - _Melt * 1.45;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; float fog : TEXCOORD3; float3 solidWS : TEXCOORD4; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.solidWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionWS = Sag(o.solidWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float left = _Melt > 0 ? Left(i.solidWS) : 1;
                clip(left);
                float3 n = normalize(i.normalWS) * (front ? 1 : -1);
                half3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                Light main = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 light = main.color * (saturate(dot(n, main.direction)) * main.shadowAttenuation) + SampleSH(n);
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1,1,1,1));
                    light += l.color * (saturate(dot(n, l.direction) * 0.7h + 0.3h) * l.distanceAttenuation);
                LIGHT_LOOP_END
                #endif
                half peak = max(light.r, max(light.g, light.b));
                light *= peak > 1.0h ? (1.0h + 0.5h * (1.0h - exp((1.0h - peak) * 0.5h))) / peak : 1.0h;

                // Cracks: thin where the iron is cool, wide and joined where the heat has soaked in.
                float3 p = floor(i.solidWS * 18.0) / 18.0;
                float ridge = abs(Noise(p * 0.9) * 0.6 + Noise(p * 2.3) * 0.4 - 0.5) * 2;
                float reach = saturate(1.35 - length(FromMiddle(p)));
                float soak = _Heat * (0.35 + 0.9 * reach);
                half crack = saturate((soak * 0.42 - ridge) * 9.0) * step(0.02, _Heat);
                half warm = saturate(soak * 1.25 - 0.45);
                half pulse = 0.86h + 0.14h * sin(_Time.y * 2.1 + i.solidWS.x * 0.8 + i.solidWS.y * 1.1);
                half edge = _Melt > 0 ? smoothstep(0.16, 0.0, left) : 0;
                half3 glow = _Ember.rgb * ((crack + warm * 0.30h) * pulse) + _White.rgb * edge;
                half3 color = MixFog(base * light * (1 - 0.6h * warm), i.fog) + glow * lerp(0.55h, 1.0h, ComputeFogIntensity(i.fog));
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V Vert(A v)
            {
                V o; o.ws = TransformObjectToWorld(v.p.xyz); float3 n = TransformObjectToWorldNormal(v.n);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 dir = normalize(_LightPosition - o.ws);
                #else
                float3 dir = _LightDirection;
                #endif
                o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(Sag(o.ws), n, dir)));
                return o;
            }
            half4 Frag(V i) : SV_Target { if (_Melt > 0) clip(Left(i.ws)); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct A { float4 p : POSITION; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V Vert(A v) { V o; o.ws = TransformObjectToWorld(v.p.xyz); o.cs = TransformWorldToHClip(Sag(o.ws)); return o; }
            half4 Frag(V i) : SV_Target { if (_Melt > 0) clip(Left(i.ws)); return i.cs.z; }
            ENDHLSL
        }
    }
}
