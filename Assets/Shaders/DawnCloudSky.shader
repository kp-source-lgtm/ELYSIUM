Shader "LateBloomers/Skybox/DawnCloudSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.62, 0.6, 0.82, 1)
        _SkyColor ("Sky Color", Color) = (0.86, 0.7, 0.78, 1)
        _HorizonColor ("Horizon Color", Color) = (1, 0.84, 0.5, 1)
        _GroundColor ("Ground Color", Color) = (0.76, 0.71, 0.69, 1)
        _FogBlend ("Horizon Fog Blend", Range(0, 1)) = 0.6
        _SunColor ("Sun Color", Color) = (1, 0.86, 0.62, 1)
        _SunSize ("Sun Size", Range(0.001, 0.2)) = 0.035
        _SunGlow ("Sun Glow", Range(0, 2)) = 0.7
        _CloudLitColor ("Cloud Lit Color", Color) = (1, 0.93, 0.84, 1)
        _CloudShadeColor ("Cloud Shade Color", Color) = (0.72, 0.62, 0.74, 1)
        _CloudScale ("Cloud Scale", Float) = 1.6
        _CloudCoverage ("Cloud Coverage", Range(0, 1)) = 0.5
        _CloudSoftness ("Cloud Softness", Range(0.01, 0.5)) = 0.14
        _CloudOpacity ("Cloud Opacity", Range(0, 1)) = 0.9
        _CloudSpeed ("Cloud Speed", Vector) = (0.012, 0.005, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _ZenithColor;
            float4 _SkyColor;
            float4 _HorizonColor;
            float4 _GroundColor;
            float _FogBlend;
            float4 _SunColor;
            float _SunSize;
            float _SunGlow;
            float4 _CloudLitColor;
            float4 _CloudShadeColor;
            float _CloudScale;
            float _CloudCoverage;
            float _CloudSoftness;
            float _CloudOpacity;
            float4 _CloudSpeed;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 direction : TEXCOORD0;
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
                float sum = 0.0;
                float amplitude = 0.5;
                for (int o = 0; o < 5; o++)
                {
                    sum += noise(p) * amplitude;
                    p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p);
                    amplitude *= 0.5;
                }
                return sum;
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.direction = v.vertex.xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.direction);
                float h = d.y;
                float3 sunDirection = normalize(_WorldSpaceLightPos0.xyz);
                float sunDot = saturate(dot(d, sunDirection));

                float3 sky = lerp(_HorizonColor.rgb, _SkyColor.rgb, smoothstep(0.0, 0.35, h));
                sky = lerp(sky, _ZenithColor.rgb, smoothstep(0.35, 1.0, h));
                sky = lerp(_GroundColor.rgb, sky, smoothstep(-0.08, 0.02, h));
                sky += _SunColor.rgb * pow(sunDot, 8.0) * _SunGlow * 0.5;

                float3 color = sky;
                if (h > 0.0)
                {
                    float2 uv = d.xz / (h + 0.12) * _CloudScale + _Time.y * _CloudSpeed.xy;
                    float2 warp = float2(fbm(uv + float2(3.1, 7.7)), fbm(uv + float2(8.3, 1.9)));
                    float n = fbm(uv + warp);
                    float cloud = smoothstep(_CloudCoverage - _CloudSoftness, _CloudCoverage + _CloudSoftness, n);
                    float density = saturate((n - _CloudCoverage) * 3.0);
                    float3 cloudColor = lerp(_CloudLitColor.rgb, _CloudShadeColor.rgb, density);
                    cloudColor += _SunColor.rgb * pow(sunDot, 6.0) * (1.0 - density) * 0.6;
                    float fade = smoothstep(0.0, 0.18, h);
                    color = lerp(sky, cloudColor, cloud * _CloudOpacity * fade);
                }

                float sunDisk = smoothstep(1.0 - _SunSize, 1.0 - _SunSize * 0.6, sunDot);
                color = lerp(color, _SunColor.rgb * 1.4, sunDisk * saturate(h * 8.0 + 0.5));

                float horizonFog = (1.0 - smoothstep(0.0, 0.2, abs(h))) * _FogBlend;
                color = lerp(color, unity_FogColor.rgb, horizonFog);
                return fixed4(color, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
