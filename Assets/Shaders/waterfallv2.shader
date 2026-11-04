
Shader "Custom/WaterfallV2"
{
    Properties
    {
        _MainTex ("Water Texture", 2D) = "white" {}

        _Color ("Water Tint", Color) = (0.65, 0.85, 1, 1)
        _FoamColor ("Foam Color", Color) = (0.8, 0.95, 1, 1)

        _FlowSpeed ("Flow Speed", Range(0, 5)) = 1.2

        _TilingX ("Horizontal Tiling", Range(0.1, 10)) = 1
        _TilingY ("Vertical Tiling", Range(0.1, 10)) = 1.5

        _Distortion ("Distortion", Range(0, 0.2)) = 0.025

        _StreakStrength ("Streak Strength", Range(0, 1)) = 0.3
        _StreakScale ("Streak Density", Range(2, 40)) = 16

        _FoamStrength ("Bottom Foam Strength", Range(0, 1)) = 0.3
        _FoamHeight ("Bottom Foam Height", Range(0.01, 0.5)) = 0.12

        _Brightness ("Brightness", Range(0.2, 2)) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Geometry"
            "RenderType" = "Opaque"
        }

        Cull Off
        ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;

            fixed4 _Color;
            fixed4 _FoamColor;

            float _FlowSpeed;
            float _TilingX;
            float _TilingY;
            float _Distortion;
            float _StreakStrength;
            float _StreakScale;
            float _FoamStrength;
            float _FoamHeight;
            float _Brightness;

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

            // Generate repeatable pseudo random values
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            // Smooth procedural value noise
            float noise2D(float2 p)
            {
                float2 id = floor(p);
                float2 f = frac(p);

                f = f * f * (3.0 - 2.0 * f);

                float a = hash21(id);
                float b = hash21(id + float2(1, 0));
                float c = hash21(id + float2(0, 1));
                float d = hash21(id + float2(1, 1));

                return lerp(
                    lerp(a, b, f.x),
                    lerp(c, d, f.x),
                    f.y
                );
            }

            // Layer multiple noise frequencies.
            float fbm(float2 p)
            {
                float value = 0;
                float amplitude = 0.5;

                for (int j = 0; j < 4; j++)
                {
                    value += noise2D(p) * amplitude;
                    p = p * 2.03 + float2(7.1, 3.7);
                    amplitude *= 0.5;
                }

                return value;
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _Time.y * _FlowSpeed;


                float turbulence = fbm(
                    float2(uv.x * 9.0, uv.y * 3.0 + t)
                );

                float fineTurbulence = noise2D(
                    float2(uv.x * 24.0, uv.y * 7.0 + t * 1.6)
                );

                float distortion =
                    (turbulence - 0.5) * _Distortion
                    + (fineTurbulence - 0.5)
                    * _Distortion * 0.4;


                float2 waterUV = float2(
                    uv.x * _TilingX + distortion,
                    uv.y * _TilingY + t
                );

                float2 waterUV2 = float2(
                    uv.x * _TilingX * 1.27
                        - distortion * 0.5 + 0.31,
                    uv.y * _TilingY * 0.83
                        + t * 1.18 + 0.17
                );

                fixed3 waterA = tex2D(
                    _MainTex,
                    waterUV * _MainTex_ST.xy
                    + _MainTex_ST.zw
                ).rgb;

                fixed3 waterB = tex2D(
                    _MainTex,
                    waterUV2 * _MainTex_ST.xy
                    + _MainTex_ST.zw
                ).rgb;

                fixed3 water = lerp(
                    waterA, waterB, 0.3
                );

                water *= _Color.rgb;


                float2 streakUV = float2(
                    uv.x * _StreakScale
                        + distortion * 12.0,
                    uv.y * 2.5 + t * 1.3
                );

                float streakNoise = fbm(streakUV);

                float2 detailUV = float2(
                    uv.x * _StreakScale * 2.1,
                    uv.y * 5.0 + t * 1.8
                );

                float detailNoise = noise2D(detailUV);

                float streakMask = smoothstep(
                    0.48, 0.73,
                    streakNoise * 0.8
                    + detailNoise * 0.2
                );

                // Break up the streaks vertically.
                float streakVariation = lerp(
                    0.55, 1.0,
                    noise2D(float2(
                        uv.x * 8.0,
                        uv.y * 4.0 + t
                    ))
                );

                streakMask *=
                    streakVariation * _StreakStrength;

                water = lerp(
                    water,
                    _FoamColor.rgb,
                    saturate(streakMask)
                );



                float highlightNoise = fbm(
                    float2(
                        uv.x * 12.0,
                        uv.y * 8.0 + t * 1.4
                    )
                );

                float highlights = smoothstep(
                    0.57, 0.78, highlightNoise
                );

                water +=
                    highlights * 0.08 * _FoamColor.rgb;


                float foamNoise = noise2D(
                    float2(
                        uv.x * 15.0,
                        uv.y * 5.0 + t * 0.7
                    )
                );

                float unevenHeight =
                    _FoamHeight
                    * lerp(0.65, 1.35, foamNoise);

                float bottomMask = 1.0 - smoothstep(
                    0.0,
                    max(unevenHeight, 0.001),
                    uv.y
                );

                float bottomFoam =
                    bottomMask * _FoamStrength;

                water = lerp(
                    water,
                    _FoamColor.rgb,
                    saturate(bottomFoam)
                );
            

                water *= _Brightness;

                return fixed4(saturate(water), 1);
            }

            ENDCG
        }
    }

    Fallback "Unlit/Texture"
}
