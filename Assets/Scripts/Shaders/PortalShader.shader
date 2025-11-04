Shader "Custom/Portal"
{
    Properties
    {
        _InactiveColour ("Inactive Colour", Color) = (1, 1, 1, 1)
        // (nessuna nuova proprietà necessaria)
    }
    SubShader
    {
        // Facoltativo ma consigliato: esplicitare la coda.
        // Il padre userà Geometry+1 (2001) per leggere lo stencil già scritto dal figlio.
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100
        Cull Off

        Pass
        {
            // === Aggiunta: scrivi nello stencil dove il figlio viene renderizzato ===
            // Scrive il valore 1 in ogni pixel che passa ZTest.
            Stencil {
                Ref 1
                Comp Always
                Pass Replace
            }
            // Manteniamo depth test/write invariati (default): ZTest LEqual, ZWrite On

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

                //#if UNITY_UV_STARTS_AT_TOP
                //    sp.y = 1 - sp.y;
                //#endif

                if (sp.w < 0)
                {
                    sp.w = -sp.w;
                    sp.x = 1.0 - sp.x;
                }

                fixed4 portalCol = tex2Dproj(_MainTex, UNITY_PROJ_COORD(sp));

                // LOGICA ESISTENTE INVARIATA
                return portalCol * displayMask + _InactiveColour * (1 - displayMask);
            }

            ENDCG
        }
    }
    Fallback "Standard"
}