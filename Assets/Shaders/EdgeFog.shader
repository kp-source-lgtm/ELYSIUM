Shader "LateBloomers/EdgeFog"
{
    Properties
    {
        _Color ("Color", Color) = (0.12, 0.17, 0.18, 1)
        _Density ("Layer Density", Range(0, 1)) = 0.3
        _Ramp ("Ramp", Range(0.001, 1)) = 0.08
        _SideFade ("Side Fade", Range(0.001, 0.5)) = 0.08
        _NoiseScale ("Noise Scale", Float) = 0.14
        _Drift ("Drift", Vector) = (0.06, 0.035, 0, 0)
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
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
            };

            float4 _Color;
            float _Density;
            float _Ramp;
            float _SideFade;
            float _NoiseScale;
            float4 _Drift;

            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash(i);
                float b = hash(i + float2(1, 0));
                float c = hash(i + float2(0, 1));
                float d = hash(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float outward = 1.0 - i.uv.y;
                float edge = smoothstep(0.0, _Ramp, outward);
                float sides = smoothstep(0.0, _SideFade, i.uv.x) * smoothstep(0.0, _SideFade, 1.0 - i.uv.x);
                float2 p = i.world.xz * _NoiseScale + _Time.y * _Drift.xy + i.world.y * 0.37;
                float n = noise(p) * 0.6 + noise(p * 2.3 - _Time.y * _Drift.yx) * 0.4;
                float alpha = saturate(_Density * edge * sides * lerp(0.75, 1.2, n));
                float3 col = _Color.rgb * lerp(0.9, 1.12, n);
                return float4(col, alpha);
            }
            ENDCG
        }
    }
}
