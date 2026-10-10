Shader "LateBloomers/PS1Gouraud"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Texture", 2D) = "white" {}
        _SnapResolution ("Vertex Snap Resolution", Vector) = (320, 240, 0, 0)
        _AffineStrength ("Affine Texture Warp", Range(0, 1)) = 1
        _ColorDepth ("Color Levels Per Channel", Range(2, 256)) = 32
        _Dither ("Dither", Range(0, 1)) = 1
        [Toggle] _PointSample ("Point Sample Texture", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        float4 _MainTex_ST;
        float4 _MainTex_TexelSize;
        float4 _Color;
        float4 _SnapResolution;
        float _AffineStrength;
        float _ColorDepth;
        float _Dither;
        float _PointSample;

        float4 SnapClipPos(float4 clipPos)
        {
            float2 res = max(_SnapResolution.xy, 1) * 0.5;
            float4 snapped = clipPos;
            snapped.xy = clipPos.xy / clipPos.w;
            snapped.xy = floor(snapped.xy * res + 0.5) / res;
            snapped.xy *= clipPos.w;
            return snapped;
        }

        float2 ResolveUV(float3 uvw, float2 perspectiveUV)
        {
            float2 affineUV = uvw.xy / uvw.z;
            float2 uv = lerp(perspectiveUV, affineUV, _AffineStrength);
            float2 texels = _MainTex_TexelSize.zw;
            float2 pointUV = (floor(uv * texels) + 0.5) / texels;
            return lerp(uv, pointUV, _PointSample);
        }

        float3 Posterize(float3 col, float4 screenPos)
        {
            float2 pixel = floor(screenPos.xy / screenPos.w * _ScreenParams.xy);
            float4x4 bayer = float4x4(
                0, 8, 2, 10,
                12, 4, 14, 6,
                3, 11, 1, 9,
                15, 7, 13, 5);
            uint2 p = (uint2)fmod(pixel, 4);
            float threshold = (bayer[p.y][p.x] + 0.5) / 16 - 0.5;
            float levels = max(_ColorDepth - 1, 1);
            col += threshold * _Dither / levels;
            return floor(saturate(col) * levels + 0.5) / levels;
        }
        ENDCG

        Pass
        {
            Tags { "LightMode"="ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog

            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 uvw : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float3 diffuse : COLOR0;
                float3 ambient : COLOR1;
                float4 screenPos : TEXCOORD2;
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = SnapClipPos(UnityObjectToClipPos(v.vertex));

                float2 uv = TRANSFORM_TEX(v.texcoord.xy, _MainTex);
                o.uv = uv;
                o.uvw = float3(uv * o.pos.w, o.pos.w);

                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 worldNormal = UnityObjectToWorldNormal(v.normal);
                float nl = max(0, dot(worldNormal, _WorldSpaceLightPos0.xyz));
                o.diffuse = nl * _LightColor0.rgb;
                o.ambient = ShadeSH9(float4(worldNormal, 1));
                #ifdef VERTEXLIGHT_ON
                o.ambient += Shade4PointLights(
                    unity_4LightPosX0, unity_4LightPosY0, unity_4LightPosZ0,
                    unity_LightColor[0].rgb, unity_LightColor[1].rgb, unity_LightColor[2].rgb, unity_LightColor[3].rgb,
                    unity_4LightAtten0, worldPos, worldNormal);
                #endif

                o.screenPos = ComputeScreenPos(o.pos);
                TRANSFER_SHADOW(o)
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float4 tex = tex2D(_MainTex, ResolveUV(i.uvw, i.uv));
                float shadow = SHADOW_ATTENUATION(i);
                float3 col = tex.rgb * _Color.rgb * (i.diffuse * shadow + i.ambient);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return float4(Posterize(col, i.screenPos), 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd
            #pragma multi_compile_fog

            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 uvw : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float3 light : COLOR0;
                UNITY_FOG_COORDS(2)
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = SnapClipPos(UnityObjectToClipPos(v.vertex));

                float2 uv = TRANSFORM_TEX(v.texcoord.xy, _MainTex);
                o.uv = uv;
                o.uvw = float3(uv * o.pos.w, o.pos.w);

                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 worldNormal = UnityObjectToWorldNormal(v.normal);
                float3 lightDir = _WorldSpaceLightPos0.xyz - worldPos * _WorldSpaceLightPos0.w;
                float atten = 1;
                #if defined(POINT) || defined(POINT_COOKIE) || defined(SPOT)
                float4 lightCoord = mul(unity_WorldToLight, float4(worldPos, 1));
                float d2 = dot(lightCoord.xyz, lightCoord.xyz);
                atten = saturate(1 - d2) / (1 + 25 * d2);
                #ifdef SPOT
                float r = length(lightCoord.xy / lightCoord.w);
                atten *= saturate((0.5 - r) * 8) * (lightCoord.z > 0);
                #endif
                #endif
                float nl = max(0, dot(worldNormal, normalize(lightDir)));
                o.light = nl * atten * _LightColor0.rgb;

                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float4 tex = tex2D(_MainTex, ResolveUV(i.uvw, i.uv));
                float3 col = tex.rgb * _Color.rgb * i.light;
                UNITY_APPLY_FOG_COLOR(i.fogCoord, col, float4(0, 0, 0, 0));
                return float4(col, 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster

            struct v2f
            {
                V2F_SHADOW_CASTER;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
