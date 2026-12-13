Shader "Krungthep Native/Park Background Blend"
{
    Properties
    {
        [PerRendererData] _MainTex ("Background", 2D) = "white" {}
        _PreviousTex ("Previous Background", 2D) = "white" {}
        _NextTex ("Next Background", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_PreviousTex);
            SAMPLER(sampler_PreviousTex);
            TEXTURE2D(_NextTex);
            SAMPLER(sampler_NextTex);

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                SetUpSpriteInstanceProperties();
                output.positionCS = TransformObjectToHClip(UnityFlipSprite(input.positionOS, unity_SpriteProps.xy));
                output.color = input.color * unity_SpriteColor;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // These backgrounds use full-texture sprites. Each renderer draws
                // half of a shared transition, with both evaluating t = 0.5 at the seam.
                const float width = 0.055;
                const float scale = 1.0 / (1.0 + 2.0 * width);
                float2 uv = saturate(input.uv);
                // Map the artwork over the full chunk plus its overlap on
                // both sides so objects keep the same proportions near a seam.
                float2 sourceUV = float2((uv.x + width) * scale, uv.y);
                half4 current = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, sourceUV);
                half4 color;
                if (uv.x < width)
                {
                    float t = (uv.x + width) / (2.0 * width);
                    half4 left = SAMPLE_TEXTURE2D(_PreviousTex, sampler_PreviousTex, sourceUV + float2(scale, 0));
                    color = lerp(left, current, smoothstep(0.0, 0.85, t));
                }
                else if (uv.x > 1.0 - width)
                {
                    float t = (uv.x - (1.0 - width)) / (2.0 * width);
                    half4 right = SAMPLE_TEXTURE2D(_NextTex, sampler_NextTex, sourceUV - float2(scale, 0));
                    color = lerp(current, right, smoothstep(0.0, 0.85, t));
                }
                else
                {
                    color = current;
                }
                return color * input.color;
            }
            ENDHLSL
        }
    }
}
