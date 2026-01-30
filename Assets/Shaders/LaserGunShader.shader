Shader "Custom/LaserGunShader"
{
    Properties
    {
        // Colore Neutrale (61A6B7) come default
        _Color_Base ("Color Base", Color) = (0.380, 0.651, 0.718, 1)
        _Color_Target ("Color Target", Color) = (0.380, 0.651, 0.718, 1)
        
        // Range esteso per gestire la sfumatura fuori dai bordi
        _Progress ("Progress", Range(-0.5, 1.5)) = 1.0
        _Softness ("Softness", Range(0.01, 0.5)) = 0.2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float4 _Color_Base;
            float4 _Color_Target;
            float _Progress;
            float _Softness;

            Varyings vert (Attributes IN) {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target {
                // Creiamo la sfumatura basata sulla coordinata U (lunghezza rettangolo)
                // Se Progress aumenta, la maschera si sposta verso destra
                float mask = smoothstep(_Progress, _Progress + _Softness, IN.uv.x);
                
                // lerp(A, B, T): se T è 0, restituisce A. Se T è 1, restituisce B.
                // Quando la maschera è 0 (zona a sinistra di Progress), usiamo il TargetColor.
                // Quando la maschera è 1 (zona a destra di Progress), usiamo il BaseColor.
                return lerp(_Color_Target, _Color_Base, mask);
            }
            ENDHLSL
        }
    }
}