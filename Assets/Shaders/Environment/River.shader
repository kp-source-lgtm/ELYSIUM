// Flowing stream surface for generated river ribbons.
// Mesh UVs: x = across the stream (-1 bank .. 1 bank), y = metres downstream. Needs mesh tangents.
Shader "LateBloomers/Environment/River"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.32, 0.6, 0.56, 1)
        _DeepColor ("Deep Color", Color) = (0.06, 0.22, 0.25, 1)
        _FoamColor ("Foam Color", Color) = (0.88, 0.96, 0.94, 1)
        _HalfWidth ("Half Width (m)", Float) = 1.2
        _FlowSpeed ("Flow Speed (m/s)", Float) = 0.7
        _RippleScale ("Ripple Scale", Float) = 1.6
        _RippleStrength ("Ripple Strength", Range(0, 1)) = 0.3
        _FoamAmount ("Foam Amount", Range(0, 1)) = 0.5
        _Glossiness ("Smoothness", Range(0, 1)) = 0.92
        _Glow ("Self Illumination", Range(0, 1)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0

        fixed4 _ShallowColor;
        fixed4 _DeepColor;
        fixed4 _FoamColor;
        float _HalfWidth;
        float _FlowSpeed;
        float _RippleScale;
        half _RippleStrength;
        half _FoamAmount;
        half _Glossiness;
        half _Glow;

        struct Input
        {
            float2 flowUV;
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.flowUV = v.texcoord.xy;
        }

        float hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        float vnoise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            float a = hash21(i);
            float b = hash21(i + float2(1, 0));
            float c = hash21(i + float2(0, 1));
            float d = hash21(i + float2(1, 1));
            float2 u = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
        }

        // Two layers of ripples drifting downstream at different speeds.
        float ripples(float2 p, float t)
        {
            float s = _RippleScale;
            float r1 = vnoise(float2(p.x * s, (p.y - t * _FlowSpeed) * s));
            float r2 = vnoise(float2(p.x * s * 2.3 + 3.1, (p.y - t * _FlowSpeed * 1.6) * s * 2.3));
            return r1 * 0.6 + r2 * 0.4;
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float t = _Time.y;
            float2 p = float2(IN.flowUV.x * _HalfWidth, IN.flowUV.y);
            const float e = 0.05;
            float h = ripples(p, t);
            float hx = ripples(p + float2(e, 0), t);
            float hy = ripples(p + float2(0, e), t);
            o.Normal = normalize(float3((h - hx) / e * _RippleStrength, (h - hy) / e * _RippleStrength, 1.0));

            float edge = saturate(abs(IN.flowUV.x));
            float3 col = lerp(_DeepColor.rgb, _ShallowColor.rgb, edge * edge);
            float streaks = smoothstep(0.62, 0.86, vnoise(float2(p.x * 2.5, (p.y - t * _FlowSpeed) * 0.6))) * _FoamAmount;
            float bankFoam = smoothstep(0.8, 1.0, edge) * (0.4 + 0.6 * h);
            float foam = saturate(max(streaks, bankFoam));

            o.Albedo = lerp(col, _FoamColor.rgb, foam);
            o.Smoothness = lerp(_Glossiness, 0.35, foam);
            o.Metallic = 0;
            o.Emission = lerp(_ShallowColor.rgb, _FoamColor.rgb, foam) * _Glow;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
