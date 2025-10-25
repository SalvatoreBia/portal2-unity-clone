Shader "Custom/StencilCutout"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _Color   ("Color", Color) = (1,1,1,1)   // <- mantiene/usa il colore del material
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+1" } // dopo il figlio che scrive stencil
        ZWrite On
        ZTest LEqual

        Pass
        {
            Stencil
            {
                Ref 1
                Comp NotEqual      // disegna solo dove lo stencil != 1 (cioè fuori dalla maschera del figlio)
                Pass Keep
            }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv  = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 texCol = tex2D(_MainTex, i.uv); // se non c'è texture sarà bianco
                return texCol * _Color;                 // <- applica la tinta del material
            }
            ENDCG
        }
    }
}
