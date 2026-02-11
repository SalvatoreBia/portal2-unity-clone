Shader "Custom/NewGrillShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1,1,1,1)
        _SpeedX ("Speed X", Range(-5, 5)) = 0.1
        _SpeedY ("Speed Y", Range(-5, 5)) = 0.1
        _Transparency ("Transparency Multiplier", Range(0, 1)) = 0.2
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 100

        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _SpeedX;
            float _SpeedY;
            float _Transparency;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                // Apply texture tiling/offset if needed, though we primarily handle offset in frag or here for movement
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Calculate offset based on time
                float2 offset = float2(_Time.y * _SpeedX, _Time.y * _SpeedY);
                float2 uv = i.uv + offset;

                // Sample using the moving UVs
                fixed4 col = tex2D(_MainTex, uv) * _Color;

                // Apply transparency multiplier
                col.a *= _Transparency;

                return col;
            }
            ENDCG
        }
    }
}