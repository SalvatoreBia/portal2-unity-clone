Shader "Custom/StencilGridCutout"
{
    Properties
    {
        // [MainColor] allows the Material Inspector to pick this up as the primary color
        [MainColor] _BaseColor("Base Color", Color) = (1,0,0,1)
        
        // CHANGED: Default to "black" {} so unassigned textures have 0 Alpha and don't hide the object
        _GridTexture("Grid Texture", 2D) = "black" {}
        _GridColor("Grid Color", Color) = (1,1,1,1)
        
        _OverlayTexture("Overlay Texture", 2D) = "black" {}
        _OverlayColor("Overlay Color", Color) = (1,1,1,1)
        
        _Tiling("Tiling", Vector) = (1, 1, 0, 0)
        _Offset("Offset", Vector) = (0, 0, 0, 0)

        _Smoothness("Smoothness", Range(0, 1)) = 0.5
        _Metallic("Metallic", Range(0, 1)) = 0.0
    }
    SubShader
    {
        Tags 
        { 
            "RenderType" = "Opaque" 
            "Queue" = "Geometry+1" 
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite On
            ZTest LEqual

            Stencil
            {
                Ref 1
                Comp NotEqual
                Pass Keep
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            // ---------------------------------------------------------
            // URP Keywords (Crucial for Lighting to work)
            // ---------------------------------------------------------
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            // Define Textures
            TEXTURE2D(_GridTexture); SAMPLER(sampler_GridTexture);
            TEXTURE2D(_OverlayTexture); SAMPLER(sampler_OverlayTexture);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _GridColor;
                half4 _OverlayColor;
                float4 _Tiling;
                float4 _Offset;
                half _Smoothness;
                half _Metallic;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                
                // Apply Tiling and Offset
                OUT.uv = IN.uv * _Tiling.xy + _Offset.xy;
                
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // --- 1. Texture Blending ---
                
                // Start with Base Color
                half3 finalAlbedo = _BaseColor.rgb;
                
                // Sample Grid
                half4 gridTex = SAMPLE_TEXTURE2D(_GridTexture, sampler_GridTexture, IN.uv);
                // Simple Alpha Blend: If gridTex alpha is high, show GridColor
                finalAlbedo = lerp(finalAlbedo, _GridColor.rgb, gridTex.a * _GridColor.a);

                // Sample Overlay
                half4 overlayTex = SAMPLE_TEXTURE2D(_OverlayTexture, sampler_OverlayTexture, IN.uv);
                // Blend Overlay on top
                finalAlbedo = lerp(finalAlbedo, _OverlayColor.rgb, overlayTex.a * _OverlayColor.a);

                // --- 2. Lighting ---
                
                float3 normalWS = normalize(IN.normalWS);
                
                // Shadow Coord Calculation
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                // Diffuse
                half NdotL = saturate(dot(normalWS, mainLight.direction));
                
                // Ambient (Global Illumination) - Prevents pitch black shadows
                half3 ambient = SampleSH(normalWS) * finalAlbedo;
                
                // Combine
                half3 diffuse = mainLight.color * finalAlbedo * NdotL * mainLight.shadowAttenuation;
                
                return half4(ambient + diffuse, _BaseColor.a);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}