Shader "Hidden/PlayerFog"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D_float _CameraDepthTexture;

            float3 _CornerBottomLeft;
            float3 _CornerTopLeft;
            float3 _CornerTopRight;
            float3 _CornerBottomRight;
            float3 _CameraPosition;
            float3 _PlayerPosition;
            float4 _FogColor;
            float _ClearRadius;
            float _FogRadius;
            float _MaxDensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 ray : TEXCOORD1;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                float3 bottom = lerp(_CornerBottomLeft, _CornerBottomRight, v.uv.x);
                float3 top = lerp(_CornerTopLeft, _CornerTopRight, v.uv.x);
                o.ray = lerp(bottom, top, v.uv.y);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, i.uv);
                float depth = Linear01Depth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv));
                if (depth > 0.9999)
                    return color;
                float3 worldPosition = _CameraPosition + i.ray * depth;
                float dist = length(worldPosition.xz - _PlayerPosition.xz);
                float amount = smoothstep(_ClearRadius, _FogRadius, dist) * _MaxDensity;
                color.rgb = lerp(color.rgb, _FogColor.rgb, amount);
                return color;
            }
            ENDCG
        }
    }
}
