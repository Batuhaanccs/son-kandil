// Son Kandil — what the watchman holds. Polished metal is painted rather than simulated: the reflected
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
            half _Polish, _Steps;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS), v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;

                Light main = GetMainLight();
                half3 light = main.color * (saturate(dot(n, main.direction) * 0.7h + 0.3h) * 0.6h) + SampleSH(n);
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

                // The kandil hangs to the left of everything he holds.
                float3 lampDir = normalize(mul((float3x3)UNITY_MATRIX_I_V, _LampDir.xyz));
                half lamp = saturate(dot(n, lampDir) * 0.65h + 0.35h);
                half3 all = light * 0.8h + _LampColor.rgb * lamp * lamp;

                float3 r = reflect(-v, n);
                half floorTone = lerp(0.12h, 0.46h, saturate(-r.y)), skyTone = lerp(1.0h, 0.26h, sqrt(saturate(r.y)));
                half tone = lerp(floorTone, skyTone, smoothstep(-0.05, 0.12, r.y));
                tone += 0.12h * sin(atan2(r.x, r.z) * 3.0h + r.y * 4.0h);
                tone = floor(saturate(tone) * _Steps + 0.5h) / _Steps;
                half3 metal = lerp(_Deep.rgb, base, tone) * (0.40h + 0.95h * tone);
                half spark = saturate(dot(r, lampDir));
                half glint = step(0.93h, spark) * 0.55h + step(0.982h, spark) * 0.9h;
                half rim = step(0.80h, 1.0h - saturate(dot(n, v))) * 0.10h;

                half3 color = lerp(base, metal, _Polish) * all + _Glint.rgb * ((glint + rim) * _Polish * saturate(0.25h + dot(all, 0.4h)));
                return half4(color + _Emission.rgb, 1);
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
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
