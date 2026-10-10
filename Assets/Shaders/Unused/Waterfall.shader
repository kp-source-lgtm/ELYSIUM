Shader "Custom/Waterfall"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.2, 0.36, 0.48, 1)
        _StreakColor ("Streak Color", Color) = (0.78, 0.88, 0.96, 1)
        _FoamColor ("Foam Color", Color) = (0.95, 0.98, 1, 1)
        _Speed ("Fall Speed", Float) = 1.8
        _StreakScale ("Streak Scale", Vector) = (1.2, 0.12, 0, 0)
        _FoamHeight ("Foam Height", Float) = 1.5
        _EdgeRoughness ("Edge Roughness", Float) = 0.12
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

            float4 _BaseColor;
            float4 _StreakColor;
            float4 _FoamColor;
            float _Speed;
            float4 _StreakScale;
            float _FoamHeight;
            float _EdgeRoughness;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
            };

            float hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash(i);
                float b = hash(i + float2(1, 0));
                float c = hash(i + float2(0, 1));
                float d = hash(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm(float2 p)
            {
                float value = 0;
                float amplitude = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    value += amplitude * noise(p);
                    p = p * 2.03 + 17.1;
                    amplitude *= 0.5;
                }
                return value;
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float across = i.worldPos.x + i.worldPos.z;
                float2 p = float2(across, i.worldPos.y) * _StreakScale.xy;
                float flowA = fbm(float2(p.x, p.y + _Time.y * _Speed * _StreakScale.y * 4));
                float flowB = fbm(float2(p.x * 2.1 + 3.7, p.y * 2 + _Time.y * _Speed * _StreakScale.y * 7));
                float streak = smoothstep(0.35, 0.85, flowA * 0.6 + flowB * 0.6);

                float edge = min(i.uv.x, 1 - i.uv.x);
                float rag = fbm(float2(i.worldPos.y * 0.8 + _Time.y * _Speed, across * 2));
                clip(edge - _EdgeRoughness * rag);

                float3 color = lerp(_BaseColor.rgb, _StreakColor.rgb, streak);
                color += pow(streak, 6) * 0.35;

                float foam = 1 - smoothstep(0, _FoamHeight, i.worldPos.y);
                foam *= 0.6 + 0.4 * noise(float2(across * 3, i.worldPos.y * 3 + _Time.y * 4));
                color = lerp(color, _FoamColor.rgb, saturate(foam));

                return fixed4(color, 1);
            }
            ENDCG
        }
    }

    Fallback "Legacy Shaders/VertexLit"
}
