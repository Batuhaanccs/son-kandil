// Son Kandil — triplanar rock for carved levels. No UVs: walls, floor and ceiling are projected from
// world space and snapped to a fixed texel size. Vertex colour R = ambient occlusion, G = masonry blend,
// B = ember veins. Lit by the main light and every additional light (with shadows) under Forward+.
Shader "SonKandil/Carved Rock"
{
    Properties
    {
        _WallTex ("Wall", 2D) = "grey" {}
        _FloorTex ("Floor", 2D) = "grey" {}
        _MasonryTex ("Masonry (vertex G)", 2D) = "grey" {}
        _MasonryFloorTex ("Masonry floor", 2D) = "grey" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Scale ("Metres per tile (wall, floor, masonry, masonry floor)", Vector) = (4,4,4,4)
        [HDR] _EmberColor ("Ember colour", Color) = (2.6,0.55,0.07,1)
        _EmberThreshold ("Ember depth (share of the local brightness)", Range(0,1)) = 0.70
        _AOPower ("Occlusion strength", Range(0,2)) = 1
        _Ambient ("Extra ambient", Range(0,1)) = 0.0
        _Broad ("Broad stains and bands", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_WallTex); SAMPLER(sampler_WallTex);
        TEXTURE2D(_FloorTex); TEXTURE2D(_MasonryTex); TEXTURE2D(_MasonryFloorTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _WallTex_ST;
            half4 _Tint;
            float4 _Scale;
            half4 _EmberColor;
            half _EmberThreshold;
            half _AOPower;
            half _Ambient;
            half _Broad;
        CBUFFER_END
        #include "Devour.hlsl"
        #include "Wake.hlsl"
        ENDHLSL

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
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _DEVOUR _WAKE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                float fog : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = v.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float Hash3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise3(float3 p)
            {
                float3 c = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash3(c), Hash3(c + float3(1,0,0)), f.x), lerp(Hash3(c + float3(0,1,0)), Hash3(c + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(Hash3(c + float3(0,0,1)), Hash3(c + float3(1,0,1)), f.x), lerp(Hash3(c + float3(0,1,1)), Hash3(c + float3(1,1,1)), f.x), f.y), f.z);
            }

            half3 Tri(TEXTURE2D_PARAM(wall, s), TEXTURE2D(ground), float3 p, float3 n, float wallScale, float groundScale, float bias)
            {
                // Hard-edged weights keep texels crisp instead of cross-fading three pictures.
                float3 w = pow(abs(n), 20); w /= w.x + w.y + w.z;
                half3 c = 0;
                c += SAMPLE_TEXTURE2D_BIAS(wall, s, p.zy / wallScale, bias).rgb * w.x;
                c += SAMPLE_TEXTURE2D_BIAS(wall, s, p.xy / wallScale, bias).rgb * w.z;
                c += (n.y > 0 ? SAMPLE_TEXTURE2D_BIAS(ground, s, p.xz / groundScale, bias).rgb
                              : SAMPLE_TEXTURE2D_BIAS(wall, s, p.xz / wallScale, bias).rgb) * w.y;
                return c;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                #if defined(_DEVOUR)
                float left = DevourLeft(i.positionWS);
                clip(left);
                #endif
                float3 n = normalize(i.normalWS);
                // Far rock drops its fine grain, so cliffs read as masses and not as static.
                float far = distance(i.positionWS, _WorldSpaceCameraPos);
                float bias = smoothstep(18.0, 90.0, far) * 1.6;
                half3 rock = Tri(TEXTURE2D_ARGS(_WallTex, sampler_WallTex), _FloorTex, i.positionWS, n, _Scale.x, _Scale.y, bias);
                half3 stone = Tri(TEXTURE2D_ARGS(_MasonryTex, sampler_WallTex), _MasonryFloorTex, i.positionWS, n, _Scale.z, _Scale.w, bias);
                half blend = step(0.5h, i.color.g + (dot(rock, 0.333h) - 0.35h) * 0.7h);
                half3 albedo = lerp(rock, stone, blend) * _Tint.rgb;
                // Broad stains and sediment bands: no wall is one colour from end to end.
                float broad = Noise3(i.positionWS * float3(0.055, 0.09, 0.055)) * 0.65 + Noise3(i.positionWS * 0.19) * 0.35;
                float band = Noise3(float3(i.positionWS.x * 0.02, i.positionWS.y * 0.42, i.positionWS.z * 0.02));
                half shade = lerp(1.0h, 0.55h + 0.75h * smoothstep(0.25, 0.75, broad), _Broad) * lerp(1.0h, 0.80h + 0.36h * band, _Broad * saturate(1.0h - abs(n.y)));
                albedo *= shade;
                albedo = lerp(albedo, dot(albedo, half3(0.35h, 0.45h, 0.2h)) * half3(0.92h, 0.96h, 1.16h), _Broad * 0.42h * smoothstep(0.52, 0.22, broad));
                half ao = pow(saturate(i.color.r), _AOPower);
                #if defined(_WAKE)
                // Ash turns into meadow in ragged patches; paving keeps its stones and only its joints turn green.
                float wake = WakeAt(i.positionWS);
                float3 q = floor(i.positionWS * 7.0) / 7.0;
                float late = DevourNoise(q * 0.42) * 0.5 + DevourNoise(q * 2.1) * 0.22;
                half grown = smoothstep(late, late + 0.05, wake) * step(0.004, wake);
                half3 grass = SAMPLE_TEXTURE2D_BIAS(_WakeMeadow, sampler_WallTex, i.positionWS.xz / _WakeMeadowScale, bias).rgb * lerp(1.0h, 1.5h, broad);
                half level = smoothstep(0.52, 0.74, n.y + (dot(rock, 0.333h) - 0.3h) * 0.3h);
                half joints = lerp(1.0h, step(dot(stone, 0.333h), lerp(0.050h, 0.082h, broad)), blend);
                albedo = lerp(albedo, albedo * 1.9h + 0.012h, grown * blend);        // the ash is washed off the paving
                albedo = lerp(albedo, grass, grown * level * joints);
                albedo = lerp(albedo, albedo * half3(0.82h, 1.12h, 0.62h), grown * (1.0h - level) * 0.6h);
                half fresh = grown * (1.0h - smoothstep(0.0, 0.22, wake - late)) * WakeFresh(i.positionWS) * level * saturate(grass.g * 5.0h - 0.25h);
                #endif

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);

                Light main = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 light = main.color * saturate(dot(n, main.direction)) * main.shadowAttenuation;
                light += (SampleSH(n) + _Ambient) * ao;

                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1,1,1,1));
                    light += l.color * (saturate(dot(n, l.direction)) * l.distanceAttenuation * l.shadowAttenuation);
                }
                #endif
                { InputData inputData = d;
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1,1,1,1));
                    // Half-Lambert wrap: lamp light bends around carved corners.
                    half w = saturate(dot(n, l.direction) * 0.75h + 0.25h);
                    light += l.color * (w * l.distanceAttenuation * l.shadowAttenuation * lerp(0.55h, 1.0h, ao));
                LIGHT_LOOP_END }
                #endif

                // A lamp held against the wall must not bleach it: strong light is rolled off by its peak.
                half peak = max(light.r, max(light.g, light.b));
                light *= peak > 1.0h ? (1.0h + 0.45h * (1.0h - exp((1.0h - peak) * 0.55h))) / peak : 1.0h;
                half3 color = albedo * light;
                // Ember veins glow in the dark joints of the texture.
                // "Dark" is measured against the texture's own blurred self, so black ash cracks as finely as pale stone.
                half vein = 0, hot = smoothstep(0.35h, 0.9h, i.color.b);
                #if defined(_WAKE)
                hot *= 1.0h - grown;
                #endif
                [branch] if (hot > 0.01h)
                {
                    half3 around = Tri(TEXTURE2D_ARGS(_WallTex, sampler_WallTex), _FloorTex, i.positionWS, n, _Scale.x, _Scale.y, 6.0);
                    half depth = dot(rock, 0.333h) / max(dot(around, 0.333h), 0.004h);
                    vein = (saturate((_EmberThreshold * lerp(0.55h, 1.0h, hot) - depth) * 5.0h) + 0.035h) * hot;   // cooler rock has thinner cracks
                }
                half pulse = 0.75h + 0.25h * sin(_Time.y * 1.7 + i.positionWS.x * 0.7 + i.positionWS.z * 0.9);
                color = MixFog(color, i.fog) + _EmberColor.rgb * vein * pulse * ComputeFogIntensity(i.fog);
                #if defined(_WAKE)
                color += half3(0.95h, 0.50h, 0.09h) * fresh;
                #endif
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
                clip(DevourLeft(i.ws));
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
            #pragma multi_compile_fragment _ _DEVOUR
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V Vert(float4 p : POSITION) { V o; o.ws = TransformObjectToWorld(p.xyz); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 Frag(V i) : SV_Target
            {
                #if defined(_DEVOUR)
                clip(DevourLeft(i.ws));
                #endif
                return i.cs.z;
            }
            ENDHLSL
        }
    }
}
