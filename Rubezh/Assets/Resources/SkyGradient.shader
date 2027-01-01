Shader "Rubezh/SkyGradient"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (0.80, 0.85, 0.90, 1)
        _Zenith ("Zenith", Color) = (0.32, 0.45, 0.61, 1)
        _SunDir ("Sun direction", Vector) = (0.3, 0.42, 0.85, 0)
        _SunColor ("Sun color", Color) = (1, 0.95, 0.86, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Background" }

        Pass
        {
            Cull Front
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
            float4 _Horizon;
            float4 _Zenith;
            float4 _SunDir;
            float4 _SunColor;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                output.dirWS = posWS - _WorldSpaceCameraPos;
                output.positionCS = TransformWorldToHClip(posWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.dirWS);
                float h = saturate(dir.y * 1.35);
                float3 col = lerp(_Horizon.rgb, _Zenith.rgb, pow(h, 0.75));

                float3 sunDir = normalize(_SunDir.xyz);
                float glow = pow(saturate(dot(dir, sunDir)), 8.0) * 0.18;
                float disc = pow(saturate(dot(dir, sunDir)), 900.0);
                col += _SunColor.rgb * (glow + disc * 0.8);

                // лёгкий дизеринг: убирает полосы-бандинг на градиенте
                float2 px = input.positionCS.xy;
                float noise = frac(sin(dot(px, float2(12.9898, 78.233))) * 43758.5453);
                col += (noise - 0.5) / 255.0;

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
