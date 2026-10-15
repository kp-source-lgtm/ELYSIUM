Shader "LateBloomers/Environment/CrackedConcrete"
{
    Properties
    {
        _Color ("Concrete Color", Color) = (0.68, 0.69, 0.66, 1.0)
        _CrackColor ("Crack Color", Color) = (0.12, 0.13, 0.10, 1.0)
        _MossColor ("Moss / Grass Color", Color) = (0.32, 0.75, 0.16, 1.0)
        _MossAmount ("Moss Amount", Range(0, 1)) = 0.45
        _CrackScale ("Crack Scale", Float) = 0.35
        _Glossiness ("Smoothness", Range(0, 1)) = 0.22
        _Metallic ("Metallic", Range(0, 1)) = 0.0
        _CrackWidth ("Crack Width", Range(0.01, 0.2)) = 0.05
        _StainAmount ("Stain / Weathering", Range(0, 1)) = 0.4
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        fixed4 _Color;
        fixed4 _CrackColor;
        fixed4 _MossColor;
        half _MossAmount;
        float _CrackScale;
        half _Glossiness;
        half _Metallic;
        float _CrackWidth;
        float _StainAmount;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
        };

        float2 hash22(float2 p)
        {
            float3 p3 = frac(float3(p.xyx) * float3(443.897, 441.423, 437.195));
            p3 += dot(p3, p3.yzx + 19.19);
            return frac((p3.xx + p3.yz) * p3.zy);
        }

        float noise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float2 u = hash22(i);
            float2 v = hash22(i + float2(1.0, 0.0));
            float2 k = hash22(i + float2(0.0, 1.0));
            float2 l = hash22(i + float2(1.0, 1.0));
            return lerp(lerp(u.x, v.x, f.x), lerp(k.x, l.x, f.x), f.y);
        }

        float fbm(float2 p)
        {
            float v = 0.0;
            float a = 0.5;
            for (int i = 0; i < 3; i++)
            {
                v += a * noise(p);
                p = p * 2.07 + float2(1.3, 2.7);
                a *= 0.5;
            }
            return v;
        }

        float voronoiCracks(float2 p)
        {
            float2 n = floor(p);
            float2 f = frac(p);
            float d1 = 8.0;
            float d2 = 8.0;

            for (int j = -1; j <= 1; j++)
            {
                for (int i = -1; i <= 1; i++)
                {
                    float2 g = float2(i, j);
                    float2 o = hash22(n + g);
                    float2 r = g + o - f;
                    float d = dot(r, r);
                    if (d < d1)
                    {
                        d2 = d1;
                        d1 = d;
                    }
                    else if (d < d2)
                    {
                        d2 = d;
                    }
                }
            }
            return sqrt(d2) - sqrt(d1);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 wp = IN.worldPos.xz * _CrackScale;

            float2 warp = float2(fbm(wp * 2.5), fbm(wp * 2.5 + float2(5.2, 1.3))) * 0.15;
            float2 crackedPos = wp + warp;

            float crackDist = voronoiCracks(crackedPos);
            float crackMask = 1.0 - smoothstep(0.005, _CrackWidth, crackDist);

            float microCrackDist = voronoiCracks(crackedPos * 2.6 + float2(7.3, 3.1));
            float microCrack = (1.0 - smoothstep(0.002, _CrackWidth * 0.5, microCrackDist)) * 0.6;
            float totalCrack = saturate(crackMask + microCrack);

            float mossSpread = _CrackWidth * (1.5 + _MossAmount * 5.0);
            float mossProximity = 1.0 - smoothstep(0.0, mossSpread, crackDist);
            float mossTextureNoise = fbm(wp * 6.0);
            float mossMask = saturate(mossProximity * (mossTextureNoise * 1.4 + 0.3) * _MossAmount * 2.0);

            float stainNoise = fbm(wp * 1.2);
            float stain = stainNoise * _StainAmount;
            fixed3 baseConcrete = _Color.rgb * (1.0 - stain * 0.35);

            fixed3 mossVibrant = lerp(_MossColor.rgb, _MossColor.rgb * fixed3(1.2, 1.15, 0.6), mossTextureNoise);

            fixed3 col = lerp(baseConcrete, mossVibrant, mossMask);
            col = lerp(col, _CrackColor.rgb, totalCrack);

            o.Albedo = col;
            o.Metallic = _Metallic;

            float sm = _Glossiness;
            sm = lerp(sm, _Glossiness * 0.6, mossMask);
            sm = lerp(sm, 0.05, totalCrack);
            o.Smoothness = sm;

            o.Occlusion = 1.0 - totalCrack * 0.8;
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
