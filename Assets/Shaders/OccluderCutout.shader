Shader "LateBloomers/OccluderCutout"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0
        [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,1)
        _EmissionMap ("Emission", 2D) = "white" {}
        [HideInInspector] _OcclusionFade ("Occlusion Fade", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _EmissionMap;
        fixed4 _Color;
        half _Glossiness;
        half _Metallic;
        half4 _EmissionColor;

        float _OcclusionFade;

        struct Input
        {
            float2 uv_MainTex;
            float4 screenPos;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            if (_OcclusionFade > 0.001)
            {
                float2 pixel = floor((IN.screenPos.xy / max(IN.screenPos.w, 0.0001)) * _ScreenParams.xy);
                float2 halfPixel = floor(pixel * 0.5);
                float fine = frac(pixel.x * 0.5 + pixel.y * pixel.y * 0.75);
                float coarse = frac(halfPixel.x * 0.5 + halfPixel.y * halfPixel.y * 0.75);
                clip(coarse * 0.25 + fine + 0.03 - _OcclusionFade);
            }

            fixed4 albedo = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = albedo.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Emission = tex2D(_EmissionMap, IN.uv_MainTex).rgb * _EmissionColor.rgb;
            o.Alpha = albedo.a;
        }
        ENDCG
    }
    FallBack "Standard"
}
