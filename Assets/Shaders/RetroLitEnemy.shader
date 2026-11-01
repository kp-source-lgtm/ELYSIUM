Shader "LateBloomers/RetroLitEnemy"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1, 1, 1, 1)

        _AmbientStrength ("Ambient Strength", Range(0, 1)) = 0.35
        _DiffuseStrength ("Diffuse Strength", Range(0, 2)) = 1
        _SpecularStrength ("Specular Strength", Range(0, 1)) = 0.25
        _Shininess ("Shininess", Range(1, 64)) = 16
        _Wrap ("Light Wrap", Range(0, 1)) = 0.2

        _SelectionAmount ("Selection Amount", Range(0, 1)) = 0
        _OutlineColor ("Outline Color", Color) = (0, 1, 1, 1)
        _OutlineWidth ("Outline Width", Range(0, 0.2)) = 0.06

        _HoverAmount ("Hover Amount", Range(0, 1)) = 0
        _HoverColor ("Hover Color", Color) = (0, 1, 1, 1)

        _HackAmount ("Hack Amount", Range(0, 1)) = 0

        _GhostColor ("Ghost Color", Color) = (0, 1, 1, 0.4)
        _GhostOffset ("Ghost Offset", Range(0, 0.2)) = 0.04
        _GhostSpeed ("Ghost Speed", Float) = 12

        _FlashColor ("Flash Color", Color) = (0.9, 1, 1, 1)
        _FlashStrength ("Flash Strength", Range(0, 1)) = 0.85
        _FlashSpeed ("Flash Speed", Float) = 13

        _HitFlash ("Hit Flash", Range(0, 1)) = 0
        _HitFlashColor ("Hit Flash Color", Color) = (1, 0.12, 0.1, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }

        Pass
        {
            Cull Front
            ZWrite Off

            CGPROGRAM

            #pragma vertex outlineVert
            #pragma fragment outlineFrag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
            };

            float _SelectionAmount;
            float _HackAmount;
            float _OutlineWidth;
            fixed4 _OutlineColor;

            v2f outlineVert(appdata v)
            {
                v2f o;

                v.vertex.xyz += v.normal * _OutlineWidth * _SelectionAmount;

                o.vertex = UnityObjectToClipPos(v.vertex);

                return o;
            }

            fixed4 outlineFrag(v2f i) : SV_Target
            {
                float showOutline = _SelectionAmount * (1.0 - _HackAmount);

                clip(showOutline - 0.01);

                return _OutlineColor;
            }

            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="ForwardBase" }

            Cull Back

            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _AmbientStrength;
            float _DiffuseStrength;
            float _Wrap;
            float _HoverAmount;
            fixed4 _HoverColor;
            float _HackAmount;
            fixed4 _FlashColor;
            float _FlashStrength;
            float _FlashSpeed;
            float _HitFlash;
            fixed4 _HitFlashColor;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPosition : TEXCOORD2;
                UNITY_LIGHTING_COORDS(3, 4)
                UNITY_FOG_COORDS(5)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPosition = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_LIGHTING(o, v.uv);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float3 WrapDiffuse(float3 normalDirection, float3 worldPosition)
            {
                float3 lightDirection = normalize(UnityWorldSpaceLightDir(worldPosition));
                float ndl = dot(normalDirection, lightDirection);
                return _LightColor0.rgb * saturate((ndl + _Wrap) / (1 + _Wrap)) * _DiffuseStrength;
            }

            fixed3 BaseColour(v2f i)
            {
                fixed4 colour = tex2D(_MainTex, i.uv) * _Color;
                return lerp(colour.rgb, _HoverColor.rgb, _HoverAmount);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 normalDirection = normalize(i.worldNormal);
                UNITY_LIGHT_ATTENUATION(attenuation, i, i.worldPosition);
                float3 lighting = ShadeSH9(float4(normalDirection, 1)) + WrapDiffuse(normalDirection, i.worldPosition) * attenuation;

                fixed4 colour = fixed4(BaseColour(i) * lighting, 1);

                float flashPattern = sin(_Time.y * _FlashSpeed) * sin(_Time.y * _FlashSpeed * 2.7);
                float flash = step(0.45, flashPattern);
                colour.rgb = lerp(colour.rgb, _FlashColor.rgb, flash * _FlashStrength * _HackAmount);
                colour.rgb = lerp(colour.rgb, _HitFlashColor.rgb, _HitFlash);

                UNITY_APPLY_FOG(i.fogCoord, colour);
                return colour;
            }

            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="ForwardAdd" }

            Cull Back
            Blend One One
            ZWrite Off

            CGPROGRAM

            #pragma vertex vert
            #pragma fragment fragAdd
            #pragma multi_compile_fwdadd_fullshadows
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _AmbientStrength;
            float _DiffuseStrength;
            float _Wrap;
            float _HoverAmount;
            fixed4 _HoverColor;
            float _HackAmount;
            fixed4 _FlashColor;
            float _FlashStrength;
            float _FlashSpeed;
            float _HitFlash;
            fixed4 _HitFlashColor;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPosition : TEXCOORD2;
                UNITY_LIGHTING_COORDS(3, 4)
                UNITY_FOG_COORDS(5)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPosition = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_LIGHTING(o, v.uv);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float3 WrapDiffuse(float3 normalDirection, float3 worldPosition)
            {
                float3 lightDirection = normalize(UnityWorldSpaceLightDir(worldPosition));
                float ndl = dot(normalDirection, lightDirection);
                return _LightColor0.rgb * saturate((ndl + _Wrap) / (1 + _Wrap)) * _DiffuseStrength;
            }

            fixed3 BaseColour(v2f i)
            {
                fixed4 colour = tex2D(_MainTex, i.uv) * _Color;
                return lerp(colour.rgb, _HoverColor.rgb, _HoverAmount);
            }

            fixed4 fragAdd(v2f i) : SV_Target
            {
                float3 normalDirection = normalize(i.worldNormal);
                UNITY_LIGHT_ATTENUATION(attenuation, i, i.worldPosition);
                float keep = (1 - _HitFlash) * (1 - _HackAmount * _FlashStrength * 0.5);
                fixed4 colour = fixed4(BaseColour(i) * WrapDiffuse(normalDirection, i.worldPosition) * attenuation * keep, 0);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, colour, fixed4(0, 0, 0, 0));
                return colour;
            }

            ENDCG
        }

        Pass
        {
            Cull Back
            ZWrite Off

            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM

            #pragma vertex ghostVert
            #pragma fragment ghostFrag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
            };

            float _HackAmount;

            fixed4 _GhostColor;
            float _GhostOffset;
            float _GhostSpeed;

            v2f ghostVert(appdata v)
            {
                v2f o;

                o.vertex = UnityObjectToClipPos(v.vertex);

                float ghostStep = floor(_Time.y * _GhostSpeed);

                float ghostX = sin(ghostStep * 2.3) * sin(ghostStep * 5.1);
                float ghostY = sin(ghostStep * 1.7) * sin(ghostStep * 4.3);

                o.vertex.x += ghostX * _GhostOffset * _HackAmount * o.vertex.w;
                o.vertex.y += ghostY * _GhostOffset * 0.25 * _HackAmount * o.vertex.w;

                return o;
            }

            fixed4 ghostFrag(v2f i) : SV_Target
            {
                clip(_HackAmount - 0.01);

                return _GhostColor;
            }

            ENDCG
        }

        Pass
        {
            Cull Back
            ZWrite Off

            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM

            #pragma vertex ghostTwoVert
            #pragma fragment ghostTwoFrag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
            };

            float _HackAmount;

            fixed4 _GhostColor;
            float _GhostOffset;
            float _GhostSpeed;

            v2f ghostTwoVert(appdata v)
            {
                v2f o;

                o.vertex = UnityObjectToClipPos(v.vertex);

                float ghostStep = floor(_Time.y * (_GhostSpeed * 1.3));

                float ghostX = sin(ghostStep * 3.7) * sin(ghostStep * 1.9);
                float ghostY = sin(ghostStep * 2.9) * sin(ghostStep * 4.7);

                o.vertex.x += ghostX * _GhostOffset * 1.25 * _HackAmount * o.vertex.w;
                o.vertex.y += ghostY * _GhostOffset * 0.2 * _HackAmount * o.vertex.w;

                return o;
            }

            fixed4 ghostTwoFrag(v2f i) : SV_Target
            {
                clip(_HackAmount - 0.01);

                return fixed4(_GhostColor.rgb, _GhostColor.a * 0.5);
            }

            ENDCG
        }

        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
