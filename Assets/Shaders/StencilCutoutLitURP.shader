Shader "Custom/StencilCutoutLitURP"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        
        [HideInInspector] _TilingModeX ("Tiling Mode X", Float) = 0
        [HideInInspector] _TilingModeY ("Tiling Mode Y", Float) = 0
        
        _DynamicTilingX ("Dynamic Tiling X", Float) = 1
        _DynamicTilingY ("Dynamic Tiling Y", Float) = 1
        
        // Toggle to protect frame objects from self-clipping
        [Toggle] _IgnorePortalClipping ("Ignore Portal Clipping", Float) = 0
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

            /*
            Stencil
            {
                Ref 1
                Comp NotEqual
                Pass Keep
            }*/

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            
            #pragma shader_feature_local _TILINGMODEX_DYNAMIC
            #pragma shader_feature_local _TILINGMODEY_DYNAMIC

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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                float _TilingModeX;
                float _TilingModeY;
                float _DynamicTilingX;
                float _DynamicTilingY;
                float _IgnorePortalClipping;
            CBUFFER_END
            
            // --- Geometric Portal Clipping ---
            int _PortalCount;
            float4 _PortalPositions[2];
            float4 _PortalRight[2];
            float4 _PortalUp[2];
            float4 _PortalSizes[2];
            
            void ClipPortals(float3 worldPos)
            {
                if (_IgnorePortalClipping > 0.5) return;

                // Use fixed loop count with break for better compiler support
                [unroll(2)]
                for (int i = 0; i < 2; i++)
                {
                    if (i >= _PortalCount) break;
                    
                    float3 center = _PortalPositions[i].xyz;
                    float3 offset = worldPos - center;
                    
                    float3 rightDir = _PortalRight[i].xyz;
                    float3 upDir = _PortalUp[i].xyz;
                    
                    // Calculate normal from right/up basis (assuming orthogonal)
                    float3 normalDir = cross(rightDir, upDir);
                    
                    float dx = dot(offset, rightDir);
                    float dy = dot(offset, upDir);
                    float dz = dot(offset, normalDir);
                    
                    float radX = _PortalSizes[i].x;
                    float radY = _PortalSizes[i].y;
                    
                    // Safety check
                    if (radX < 0.001 || radY < 0.001) continue;
                    
                    // Box Check: Rectangular Portal
                    // Check if point is within the box defined by radX, radY
                    bool insideBox = abs(dx) < radX && abs(dy) < radY;
                    
                    // Discard if inside box AND within depth threshold
                    // Increased from 0.5 to 2.0 to handle slight floor tilts/misalignments
                    // Since we constrain Width/Height, a deeper cylinder is safe.
                    if (insideBox && abs(dz) < 2.0)
                    {
                        discard;
                    }
                }
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                
                // --- Face Awareness & Scale Calculation ---
                // Calculate World Scale from the ObjectToWorld matrix columns
                float4x4 m = GetObjectToWorldMatrix();
                float3 worldScale = float3(
                    length(float3(m[0].x, m[1].x, m[2].x)), 
                    length(float3(m[0].y, m[1].y, m[2].y)), 
                    length(float3(m[0].z, m[1].z, m[2].z))
                );
                
                float3 absNorm = abs(IN.normalOS);
                float2 faceScale = worldScale.xy; // Default to Front/Back (Normal Z)

                if (absNorm.y > absNorm.x && absNorm.y > absNorm.z) // Top/Bottom (Normal Y)
                {
                    faceScale = worldScale.xz; 
                }
                else if (absNorm.x > absNorm.y && absNorm.x > absNorm.z) // Left/Right (Normal X)
                {
                    faceScale = worldScale.zy;
                }
                
                // --- Independent Tiling Logic ---
                float2 finalUV;

                // X Axis
                #if defined(_TILINGMODEX_DYNAMIC)
                    finalUV.x = IN.uv.x * faceScale.x / _DynamicTilingX;
                #else
                    finalUV.x = IN.uv.x * _MainTex_ST.x + _MainTex_ST.z;
                #endif

                // Y Axis
                #if defined(_TILINGMODEY_DYNAMIC)
                    finalUV.y = IN.uv.y * faceScale.y / _DynamicTilingY;
                #else
                    finalUV.y = IN.uv.y * _MainTex_ST.y + _MainTex_ST.w;
                #endif

                OUT.uv = finalUV;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Geometric Clipping
                ClipPortals(IN.positionWS);
                
                half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half4 albedo = texCol * _Color;

                float3 normalWS = normalize(IN.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS + normalWS * 0.01);
                Light mainLight = GetMainLight(shadowCoord);
                half NdotL = saturate(dot(normalWS, mainLight.direction));
                half3 ambient = SampleSH(normalWS) * albedo.rgb;
                half3 diffuse = mainLight.color * albedo.rgb * NdotL * mainLight.shadowAttenuation;

                // Add minimum ambient light to prevent pure black (makes surfaces more grey)
                half3 minAmbient = albedo.rgb * 0.3;
                
                return half4(ambient + diffuse + minAmbient, albedo.a);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
    CustomEditor "StencilCutoutLitShaderGUI"
}