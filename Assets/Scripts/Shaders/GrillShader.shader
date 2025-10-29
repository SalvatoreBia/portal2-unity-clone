Shader "Custom/GrillShader"
{
    // Properties are the variables you can edit in the Unity Inspector
    Properties
    {
        _Color ("Color", Color) = (0.0, 0.0, 1.0, 1.0) // Default to solid blue
        _MainTex ("Alpha Mask (A)", 2D) = "white" {}     // The texture. We only care about its Alpha channel.
        _AlphaScale ("Overall Transparency", Range(0, 1)) = 0.5 // Master transparency slider

        // Wave 1 (Vertical)
        _WaveFrequency ("Wave 1 Frequency (Y)", Range(1, 100)) = 10.0 // How many waves
        _WaveSpeed ("Wave 1 Speed", Range(0.1, 10)) = 2.0     // How fast they move
        _WaveAmplitude ("Wave 1 Amplitude", Range(0, 0.5)) = 0.2 // How strong the wave effect is

        // Wave 2 (Horizontal)
        _Wave2Frequency ("Wave 2 Frequency (X)", Range(1, 100)) = 15.0 // How many waves
        _Wave2Speed ("Wave 2 Speed", Range(0.1, 10)) = -2.5     // How fast they move (negative = other direction)
        _Wave2Amplitude ("Wave 2 Amplitude", Range(0, 0.5)) = 0.2 // How strong the wave effect is
    }
    SubShader
    {
        // Tags are essential for transparency
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 100

        Pass
        {
            // Blending mode for standard alpha transparency
            Blend SrcAlpha OneMinusSrcAlpha
            // Don't write to the depth buffer, so objects behind can show through
            ZWrite Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            // Link our properties to HLSL variables
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed _AlphaScale;
            fixed _WaveFrequency;
            fixed _WaveSpeed;
            fixed _WaveAmplitude;
            fixed _Wave2Frequency;
            fixed _Wave2Speed;
            fixed _Wave2Amplitude;


            // Input struct for the vertex shader
            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            // Output struct for the vertex shader (and input for fragment)
            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            // Vertex Shader: Calculates screen position and passes UVs
            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            // Fragment (Pixel) Shader: This is where the color is set
            fixed4 frag (v2f i) : SV_Target
            {
                // 1. Sample the texture to get its color and alpha
                fixed textureAlpha = tex2D(_MainTex, i.uv).a;

                // 2. Start with the solid color from the inspector
                fixed4 finalColor = _Color;

                // 3. Calculate Wave 1 (moving along Y axis)
                float wave1 = sin(i.uv.y * _WaveFrequency + _Time.y * _WaveSpeed) * _WaveAmplitude;
                
                // 4. Calculate Wave 2 (moving along X axis)
                float wave2 = sin(i.uv.x * _Wave2Frequency + _Time.y * _Wave2Speed) * _Wave2Amplitude;

                // 5. Calculate the alpha modulation by adding the waves together
                // This creates the interference pattern
                float waveAlpha = _AlphaScale + wave1 + wave2;

                // 6. Set the final alpha.
                // We multiply the color's alpha by the texture's alpha and our new animated alpha.
                // saturate() clamps the value between 0 and 1, which is crucial for alpha.
                finalColor.a = saturate(_Color.a * textureAlpha * waveAlpha);

                // 7. Return the final pixel color
                return finalColor;
            }
            ENDCG
        }
    }
}