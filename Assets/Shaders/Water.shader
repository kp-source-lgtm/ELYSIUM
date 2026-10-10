Shader "Custom/Water"
{
    Properties
    {
        _MainTex ("Water Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (0.5, 0.66, 0.78, 1)
        _ScrollA ("Scroll Speed A", Vector) = (0.02, 0.015, 0, 0)
        _ScrollB ("Scroll Speed B", Vector) = (-0.015, 0.02, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float4 _ScrollA;
            float4 _ScrollB;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed3 a = tex2D(_MainTex, i.uv + _Time.y * _ScrollA.xy).rgb;
                fixed3 b = tex2D(_MainTex, i.uv * 1.37 + float2(0.31, 0.17) + _Time.y * _ScrollB.xy).rgb;
                return fixed4((a + b) * 0.5 * _Color.rgb, 1);
            }
            ENDCG
        }
    }

    Fallback "Legacy Shaders/VertexLit"
}
