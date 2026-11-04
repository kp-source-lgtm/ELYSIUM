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

        // Timed energy envelope, restarted by the existing enemy state setters.
        [HDR] _HackEnergyColor ("Hack Energy Colour", Color) = (0.04,0.72,1,1)
        _HackEnergy ("Hack Energy Strength", Range(0,3)) = 1.15
        _HackSurfaceColor ("Hacked Surface Tint", Color) = (0.62,0.13,0.15,1)
        _HackSurfaceBlend ("Hacked Texture Suppression", Range(0,1)) = 0.85
        _HackSweepRate ("Energy Sweeps Per Second", Range(0.2,3)) = 0.85
        _HackBurstRate ("Echo Bursts Per Second", Range(0.2,3)) = 1.25
        [HideInInspector] _HackStartTime ("Hack Start Time", Float) = -1
        [HideInInspector] _HackBounds ("Height Bounds Relative To Renderer", Vector) = (-1,1,0,0)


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
            #pragma target 3.0
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "HackEnergy.cginc"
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

            half4 frag(v2f i) : SV_Target
            {
                float3 normalDirection = normalize(i.worldNormal);
                UNITY_LIGHT_ATTENUATION(attenuation, i, i.worldPosition);
                float3 lighting = ShadeSH9(float4(normalDirection, 1)) + WrapDiffuse(normalDirection, i.worldPosition) * attenuation;

                half4 colour = half4(BaseColour(i) * lighting, 1);

                float height = i.worldPosition.y - unity_ObjectToWorld._m13;
                float3 viewDirection = normalize(_WorldSpaceCameraPos - i.worldPosition);
                colour.rgb = ApplyHackEnergy(colour.rgb, height, normalDirection, viewDirection,
                    _HackSurfaceColor.rgb * lighting, _HackAmount, _FlashStrength, _FlashColor.rgb);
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
                float keep = (1 - _HitFlash) * (1 - saturate(_HackAmount));
                fixed4 colour = fixed4(BaseColour(i) * WrapDiffuse(normalDirection, i.worldPosition) * attenuation * keep, 0);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, colour, fixed4(0, 0, 0, 0));
                return colour;
            }

            ENDCG
        }

        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
