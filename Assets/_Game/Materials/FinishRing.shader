Shader "Boutta Blow/Finish Ring"
{
    Properties
    {
        [HDR] _RingColor ("Ring Color", Color) = (1, 0.59, 0.22, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _RingColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float distanceFromRing = abs(length(input.uv * 2.0 - 1.0) - 0.70);
                float edge = max(fwidth(distanceFromRing), 0.005);
                float stroke = 1.0 - smoothstep(0.020, 0.020 + edge, distanceFromRing);
                float glow = 1.0 - smoothstep(0.026, 0.23, distanceFromRing);
                float pulse = 0.89 + 0.11 * sin(_Time.y * 2.8);
                half alpha = saturate(stroke * 0.82 + glow * glow * 0.27) * pulse * _RingColor.a;
                return half4(_RingColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
