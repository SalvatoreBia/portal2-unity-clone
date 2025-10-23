Shader "Custom/Portal"
{
    Properties
    {
        _InactiveColour ("Inactive Colour", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 screenPos : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _InactiveColour;
            int displayMask;
            
            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.screenPos = ComputeScreenPos(o.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float4 sp = i.screenPos;

                #if UNITY_UV_STARTS_AT_TOP
                    sp.y = 1 - sp.y;
                #endif

                if (sp.w < 0)
                {
                    sp.w = -sp.w;
                    sp.x = 1.0 - sp.x;
                }

                fixed4 portalCol = tex2Dproj(_MainTex, UNITY_PROJ_COORD(sp));

                return portalCol * displayMask + _InactiveColour * (1 - displayMask);
            }

            ENDCG
        }
    }
    Fallback "Standard"
}
