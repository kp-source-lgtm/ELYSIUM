Shader "LateBloomers/BurnFlame"
{
    Properties
    {
        _MainTex ("Flame Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1.5, 1.5, 1.5, 1)
        _EmissionMap ("Emission Texture", 2D) = "black" {}
        _EmissionColor ("Emission Color", Color) = (3, 1.15, 0, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _EmissionMap;
            float4 _Color;
            float4 _EmissionColor;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float4 tex = tex2D(_MainTex, i.uv);
                float3 emission = tex2D(_EmissionMap, i.uv).rgb * _EmissionColor.rgb;
                float3 col = (tex.rgb * _Color.rgb + emission) * i.color.rgb;
                return float4(col, saturate(tex.a * _Color.a * i.color.a));
            }
            ENDCG
        }
    }
}
