// Son Kandil — painted sky for the journey. The painting covers a wide arc around its focus (the black sun);
// the rest of the horizon mirrors its edges, so there is never a seam in sight. Texels stay crisp.
Shader "SonKandil/Panorama Sky"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Painting", 2D) = "black" {}
        [NoScaleOffset] _Second ("Painting of the next hour", 2D) = "black" {}
        _Blend ("Next hour", Range(0,1)) = 0
        _Yaw ("Focus direction (degrees, 0 = +Z)", Range(-180,180)) = 0
        _Arc ("Arc covered by the painting (degrees)", Range(120,360)) = 150
        _Bottom ("Lowest elevation (degrees)", Range(-60,10)) = -7
        _Top ("Highest elevation (degrees)", Range(20,90)) = 43
        _Zenith ("Colour overhead", Color) = (0.05,0.01,0.03,1)
        _Ground ("Colour below", Color) = (0.12,0.03,0.02,1)
        _Exposure ("Exposure", Range(0,4)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_Second);
            CBUFFER_START(UnityPerMaterial)
                float _Yaw, _Arc, _Bottom, _Top, _Exposure, _Blend;
                half4 _Zenith, _Ground;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }
            half3 Paint(float u, float v)
            {
                half3 now = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, float2(u, v), 0).rgb;
                [branch] if (_Blend <= 0.001) return now;
                // The light climbs: the horizon changes first, the zenith last.
                half k = smoothstep(0, 1, saturate(_Blend * 1.8 - v * 0.8));
                return lerp(now, SAMPLE_TEXTURE2D_LOD(_Second, sampler_MainTex, float2(u, v), 0).rgb, k);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float az = degrees(atan2(d.x, d.z)) - _Yaw;
                az -= 360 * floor((az + 180) / 360);
                float el = degrees(asin(clamp(d.y, -1, 1)));
                float v = saturate((el - _Bottom) / (_Top - _Bottom));
                // Inside the painting: as painted. Outside: bounce between its edge and the clouds beside the
                // focus, so the black sun is never repeated.
                float s = abs(az) / _Arc, side = az < 0 ? -1 : 1;
                const float inner = 0.2, span = 0.3;
                if (s > 0.5) { float k = (s - 0.5) / span; k = frac(k * 0.5) * 2; s = 0.5 - (k > 1 ? 2 - k : k) * span; }
                half3 c = Paint(0.5 + side * s, v);
                float back = smoothstep(158, 180, abs(az)) * 0.5;   // both halves meet behind
                if (back > 0) c = lerp(c, Paint(0.5 - side * s, v), back);
                c = lerp(c, lerp(_Zenith.rgb, half3(0.20, 0.36, 0.44), _Blend), smoothstep(0.72, 1.0, v));
                c = lerp(lerp(_Ground.rgb, half3(0.36, 0.34, 0.40), _Blend), c, smoothstep(_Bottom - 3, _Bottom + 2, el));
                return half4(c * _Exposure, 1);
            }
            ENDHLSL
        }
    }
}
