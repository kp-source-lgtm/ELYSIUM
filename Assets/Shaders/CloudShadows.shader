Shader "Hidden/CloudShadows"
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

            float4x4 _ClipToWorld;
            float3 _SunDirection;
            float4 _ShadowColor;
            float2 _CloudOffset;
            float _CloudScale;
            float _Coverage;
            float _Softness;
            float _Strength;
            float _ShadeProtection;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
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
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, i.uv);
                float rawDepth = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv);
                #if defined(UNITY_REVERSED_Z)
                if (rawDepth <= 0.00001)
                    return color;
                #else
                if (rawDepth >= 0.99999)
                    return color;
                rawDepth = rawDepth * 2.0 - 1.0;
                #endif
                float4 clip = float4(i.uv * 2.0 - 1.0, rawDepth, 1.0);
                float4 world = mul(_ClipToWorld, clip);
                float3 worldPosition = world.xyz / world.w;
                float2 ground = worldPosition.xz - _SunDirection.xz / max(_SunDirection.y, 0.2) * worldPosition.y;
                float2 p = (ground + _CloudOffset) / _CloudScale;
                float2 warp = float2(fbm(p + float2(3.1, 7.7)), fbm(p + float2(8.3, 1.9)));
                float n = fbm(p + warp);
                float cloud = smoothstep(_Coverage - _Softness, _Coverage + _Softness, n);
                float luminance = dot(color.rgb, float3(0.299, 0.587, 0.114));
                float amount = cloud * _Strength * saturate(luminance * _ShadeProtection);
                color.rgb *= lerp(float3(1, 1, 1), _ShadowColor.rgb, amount);
                return color;
            }
            ENDCG
        }
    }
}
