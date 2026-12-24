// Son Kandil — a small light that flies: additive, drawn over fog, thinned out right in front of the eyes.
Shader "SonKandil/Soul Light"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Shape (brightness)", 2D) = "white" {}
        [HDR] _Tint ("Light", Color) = (2.4,2.4,2.4,1)
        _Near ("Gone at / whole at (metres from the eye)", Vector) = (0.6,2.2,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+6" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float4 _Near;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            V Vert(A v)
            {
                V o;
                float3 ws = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(ws);
                o.color = v.color;
                o.color.a *= smoothstep(_Near.x, _Near.y, distance(ws, GetCameraPositionWS()));
                o.uv = v.uv;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half3 shape = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb;
                // The heart of the light is white, only its skirt has a colour.
                half heart = saturate(shape.g * 1.6h - 0.75h);
                return half4(lerp(i.color.rgb, 1.0h, heart) * shape.r * _Tint.rgb * i.color.a, 0);
            }
            ENDHLSL
        }
    }
}
