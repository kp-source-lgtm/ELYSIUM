Shader "Custom/PS1Water"
{
    Properties
    {
        _DeepColor ("Deep Color", Color) = (0.06, 0.16, 0.28, 1)
        _LightColor ("Light Color", Color) = (0.35, 0.55, 0.7, 1)
        _Tiling ("Tiling", Vector) = (1, 1, 0, 0)
        _Scroll ("Scroll Speed", Vector) = (0.05, 0.08, 0, 0)
        _Streak ("Streak", Float) = 0
        _Bands ("Color Bands", Float) = 4
        _SnapResolution ("Vertex Snap Resolution", Vector) = (320, 240, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _DeepColor;
            float4 _LightColor;
            float4 _Tiling;
            float4 _Scroll;
            float _Streak;
            float _Bands;
            float4 _SnapResolution;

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

            float4 SnapClipPos(float4 clipPos)
            {
                float2 res = max(_SnapResolution.xy, 1) * 0.5;
                float4 snapped = clipPos;
                snapped.xy = clipPos.xy / clipPos.w;
                snapped.xy = floor(snapped.xy * res + 0.5) / res;
                snapped.xy *= clipPos.w;
                return snapped;
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = SnapClipPos(UnityObjectToClipPos(v.vertex));
                o.uv = v.uv * _Tiling.xy + _Time.y * _Scroll.xy;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.uv * 6.2831853;
                float ripple = sin(p.x + sin(p.y * 0.7) * 1.6) + sin(p.y * 1.3 + sin(p.x * 0.9) * 1.2);
                float streak = sin(p.x * 3.0 + sin(p.y * 0.25) * 2.0) * 0.6 + sin(p.y * 2.0 + p.x * 1.5) * 0.4;
                float wave = lerp(ripple * 0.25 + 0.5, streak * 0.5 + 0.5, saturate(_Streak));
                float bands = max(_Bands, 1);
                wave = floor(saturate(wave) * bands + 0.5) / bands;
                return fixed4(lerp(_DeepColor.rgb, _LightColor.rgb, wave), 1);
            }
            ENDCG
        }
    }
}
