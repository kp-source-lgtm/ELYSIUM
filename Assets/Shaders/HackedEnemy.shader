Shader "Custom/HackedEnemy"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1, 1, 1, 1)

        // basic lighting settings
        _AmbientStrength ("Ambient Strength", Range(0, 1)) = 0.35
        _DiffuseStrength ("Diffuse Strength", Range(0, 2)) = 1
        _SpecularStrength ("Specular Strength", Range(0, 1)) = 0.25
        _Shininess ("Shininess", Range(1, 64)) = 16

        // selection outline
        _SelectionAmount ("Selection Amount", Range(0, 1)) = 0
        _OutlineColor ("Outline Color", Color) = (0, 1, 1, 1)
        _OutlineWidth ("Outline Width", Range(0, 0.2)) = 0.06

        // hover effect
        _HoverAmount ("Hover Amount", Range(0, 1)) = 0
        _HoverColor ("Hover Color", Color) = (0, 1, 1, 1)

        // hacked state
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

        // electronic flash
        _FlashColor ("Flash Color", Color) = (0.9, 1, 1, 1)
        _FlashStrength ("Flash Strength", Range(0, 1)) = 0.85
        _FlashSpeed ("Flash Speed", Float) = 13

        _HitFlash ("Hit Flash", Range(0, 1)) = 0
        _HitFlashColor ("Hit Flash Color", Color) = (1, 0.12, 0.1, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }

        // first pass draws the selection outline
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

                // make a slightly larger version of the model
                v.vertex.xyz += v.normal * _OutlineWidth * _SelectionAmount;

                o.vertex = UnityObjectToClipPos(v.vertex);

                return o;
            }

            fixed4 outlineFrag(v2f i) : SV_Target
            {
                // hide outline when not selecting or while hacked
                float showOutline = _SelectionAmount * (1.0 - _HackAmount);

                clip(showOutline - 0.01);

                return _OutlineColor;
            }

            ENDCG
        }


        // second pass draws the actual enemy
        Pass
        {
            Tags { "LightMode"="ForwardBase" }

            Cull Back

            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "HackEnergy.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPosition : TEXCOORD2;
                float localHeight : TEXCOORD3;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;

            fixed4 _Color;

            float _AmbientStrength;
            float _DiffuseStrength;
            float _SpecularStrength;
            float _Shininess;

            float _HoverAmount;
            fixed4 _HoverColor;

            float _HackAmount;

            fixed4 _FlashColor;
            float _FlashStrength;
            float _FlashSpeed;

            float _HitFlash;
            fixed4 _HitFlashColor;

            v2f vert(appdata v)
            {
                v2f o;

                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPosition = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.localHeight = mul(unity_ObjectToWorld, v.vertex).y - unity_ObjectToWorld._m13;

                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                // get the normal enemy colour
                half4 colour = tex2D(_MainTex, i.uv);

                colour *= _Color;

                // basic lighting
                float3 normalDirection = normalize(i.worldNormal);
                float3 lightDirection = normalize(_WorldSpaceLightPos0.xyz);

                float diffuse = max(0, dot(normalDirection, lightDirection));

                float3 ambientLight = UNITY_LIGHTMODEL_AMBIENT.rgb * _AmbientStrength;
                float3 diffuseLight = _LightColor0.rgb * diffuse * _DiffuseStrength;
                float3 lighting = ambientLight + diffuseLight;

                // direction towards camera
                float3 viewDirection = normalize(_WorldSpaceCameraPos - i.worldPosition);
                float3 halfDirection = normalize(lightDirection + viewDirection);

                // shiny highlight
                float specular = pow(max(0, dot(normalDirection, halfDirection)), _Shininess);

                // normal red enemy
                float3 normalColour = colour.rgb * lighting;

                // cyan hover enemy
                float3 hoverColour = _HoverColor.rgb * lighting;

                colour.rgb = lerp(normalColour, hoverColour, _HoverAmount);

                // specular highlight
                colour.rgb += _LightColor0.rgb * specular * _SpecularStrength;

                // Layer energy over the original surface, keeping its form readable.
                colour.rgb = ApplyHackEnergy(colour.rgb, i.localHeight, normalDirection, viewDirection,
                    _HackSurfaceColor.rgb * lighting + _LightColor0.rgb * specular * _SpecularStrength,
                    _HackAmount, _FlashStrength, _FlashColor.rgb);

                colour.rgb = lerp(colour.rgb, _HitFlashColor.rgb, _HitFlash);

                return colour;
            }

            ENDCG
        }


    }
}
