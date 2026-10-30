Shader "UI/CRTOverlay"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Tint ("Phosphor Tint", Color) = (0.45, 1, 0.55, 1)
        _ScanlineDensity ("Scanline Density", Float) = 0.33
        _ScanlineStrength ("Scanline Strength", Range(0, 1)) = 0.35
        _MaskStrength ("Mask Strength", Range(0, 1)) = 0.12
        _VignetteStrength ("Vignette Strength", Range(0, 2)) = 0.7
        _Curvature ("Curvature", Range(0, 0.5)) = 0.045
        _BezelSoftness ("Bezel Softness", Range(0.001, 0.2)) = 0.025
        _NoiseStrength ("Noise Strength", Range(0, 0.5)) = 0.07
        _RollSpeed ("Roll Speed", Float) = 0.12
        _RollStrength ("Roll Strength", Range(0, 1)) = 0.06
        _Flicker ("Flicker", Range(0, 1)) = 0.04
        _UnscaledTime ("Unscaled Time", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha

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
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            sampler2D _MainTex;
            fixed4 _Tint;
            float _ScanlineDensity;
            float _ScanlineStrength;
            float _MaskStrength;
            float _VignetteStrength;
            float _Curvature;
            float _BezelSoftness;
            float _NoiseStrength;
            float _RollSpeed;
            float _RollStrength;
            float _Flicker;
            float _UnscaledTime;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float hash (float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 centered = i.uv * 2.0 - 1.0;
                float2 bent = centered * (1.0 + _Curvature * dot(centered.yx, centered.yx));
                float2 uv = bent * 0.5 + 0.5;

                float2 edge = abs(bent);
                float rounded = pow(pow(edge.x, 10.0) + pow(edge.y, 10.0), 0.1);
                float bezel = smoothstep(1.0 - _BezelSoftness, 1.0, rounded);

                float rows = _ScreenParams.y * _ScanlineDensity;
                float scan = 0.5 + 0.5 * sin(uv.y * rows * 6.2831853);
                float darkness = scan * _ScanlineStrength;

                float column = frac(i.uv.x * _ScreenParams.x / 3.0);
                darkness += step(0.66, column) * _MaskStrength;

                float vignette = smoothstep(0.45, 1.45, length(centered * float2(0.9, 1.05))) * _VignetteStrength;

                float t = _UnscaledTime;
                float roll = frac(uv.y * 0.5 - t * _RollSpeed);
                float band = exp(-pow((roll - 0.5) * 14.0, 2.0)) * _RollStrength;

                float grain = (hash(floor(i.uv * _ScreenParams.xy * 0.5) + floor(t * 30.0)) - 0.5) * _NoiseStrength;
                float flicker = (hash(float2(floor(t * 24.0), 3.7)) - 0.5) * _Flicker;

                float alpha = saturate(darkness + vignette + bezel + max(flicker, 0.0));
                float3 glow = _Tint.rgb * saturate(band + max(grain, 0.0)) * (1.0 - bezel);

                return fixed4(glow, alpha) * i.color.a;
            }
            ENDCG
        }
    }
}
