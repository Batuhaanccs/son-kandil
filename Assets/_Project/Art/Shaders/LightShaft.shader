// Son Kandil — a column of light with dust in it: the way up. The quad turns around its own axis towards the camera.
Shader "SonKandil/Light Shaft"
{
    Properties
    {
        [HDR] _Color ("Light", Color) = (1.5,1.05,0.5,1)
        _Strength ("Strength", Range(0,1)) = 1
        _Grid ("Pixels (across, up)", Vector) = (26,120,0,0)
        _Foot ("Fades above the floor (share)", Range(0,0.5)) = 0.03
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+4" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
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
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Grid;
                float _Strength, _Foot;
            CBUFFER_END
            struct Varyings { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(float4 p : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 foot = TransformObjectToWorld(float3(0,0,0));
                float3 up = TransformObjectToWorldDir(float3(0,1,0)), look = GetCameraPositionWS() - foot;
                float3 right = normalize(cross(up, look));
                float width = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                float height = length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21));
                o.cs = TransformWorldToHClip(foot + right * ((uv.x - 0.5) * width) + up * (uv.y * height));
                o.uv = uv;
                return o;
            }
            float H(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float N(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(H(i), H(i + float2(1,0)), f.x), lerp(H(i + float2(0,1)), H(i + 1), f.x), f.y);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = (floor(i.uv * _Grid.xy) + 0.5) / _Grid.xy;
                float t = floor(_Time.y * 10) / 10, side = abs(uv.x * 2 - 1);
                float beam = pow(saturate(1 - side), 1.4) * (0.55 + 0.45 * N(float2(uv.x * 9 + t * 0.15, 3)));
                float2 cell = floor(float2(uv.x * _Grid.x, uv.y * _Grid.y - t * 5));   // rising dust
                float dust = step(0.985, H(cell)) * saturate(1.2 - side) * 2.2;
                float ends = smoothstep(0, max(_Foot, 0.001), uv.y) * smoothstep(1, 0.72, uv.y);
                return half4(_Color.rgb * ((beam + dust * beam) * ends * _Strength), 0);
            }
            ENDHLSL
        }
    }
}
