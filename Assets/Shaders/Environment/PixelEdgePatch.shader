Shader "LateBloomers/Environment/PixelEdgePatch"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0
        _Metallic ("Metallic", Range(0,1)) = 0
        _PixelSize ("Pixel Size", Float) = 0.3
        _EdgeRadius ("Edge Radius", Range(0.5,1)) = 0.92
        _EdgeJitter ("Edge Jitter", Range(0,0.5)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        half _Glossiness;
        half _Metallic;
        float _PixelSize;
        float _EdgeRadius;
        float _EdgeJitter;

        struct Input
        {
            float2 uv_MainTex;
            float2 rawUV;
            float3 worldPos;
        };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.rawUV = v.texcoord.xy;
        }

        float Hash (float2 p)
        {
            return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 w = IN.worldPos.xz;
            float2 cell = floor(w / _PixelSize);
            float2 centre = (cell + 0.5) * _PixelSize;

            float2 dwx = ddx(w);
            float2 dwy = ddy(w);
            float2 dux = ddx(IN.rawUV);
            float2 duy = ddy(IN.rawUV);
            float det = dwx.x * dwy.y - dwx.y * dwy.x;
            float2 d = centre - w;
            float2 a = abs(det) > 1e-10 ? float2(dwy.y * d.x - dwy.x * d.y, -dwx.y * d.x + dwx.x * d.y) / det : float2(0, 0);
            float2 uvCentre = IN.rawUV + dux * a.x + duy * a.y;

            float r = length(uvCentre - 0.5) * 2;
            clip(_EdgeRadius - _EdgeJitter * Hash(cell) - r);

            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
