Shader "Custom/FluidGoo"
{
    Properties
    {
        _MainTex ("Noise Texture", 2D) = "white" {}
        _Speed1 ("Flow Speed 1", Vector) = (0.08, 0.05, 0, 0)
        _Speed2 ("Flow Speed 2", Vector) = (-0.08, -0.04, 0, 0)
        _NoiseScale ("Noise Scale", Float) = 1.0
        _FlowStrength ("Flow Strength", Range(0, 0.5)) = 0.1
    }
    
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalRenderPipeline" }
        
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };
            
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };
            
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Speed1;
                float4 _Speed2;
                float _NoiseScale;
                float _FlowStrength;
            CBUFFER_END
            
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }
            
            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv1 = IN.uv * _NoiseScale + _Speed1.xy * _Time.y;
                float2 uv2 = IN.uv * _NoiseScale + _Speed2.xy * _Time.y;
                
                float4 noise1 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv1);
                float4 noise2 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv2);
                
                float2 distortion = float2(noise1.r - 0.5, noise2.g - 0.5) * _FlowStrength;
                
                float4 finalTexture = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv * _NoiseScale + distortion);
                
                half3 finalColor = lerp(noise1.rgb, noise2.rgb, 0.5) * 0.5 + finalTexture.rgb * 0.5;
                
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
        
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            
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
                float4 positionHCS : SV_POSITION;
            };
            
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }
            
            half4 frag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
