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

        // hacked digital ghosts
        _GhostColor ("Ghost Color", Color) = (0, 1, 1, 0.4)
        _GhostOffset ("Ghost Offset", Range(0, 0.2)) = 0.04
        _GhostSpeed ("Ghost Speed", Float) = 12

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

            #include "UnityCG.cginc"
            #include "Lighting.cginc"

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

                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // get the normal enemy colour
                fixed4 colour = tex2D(_MainTex, i.uv);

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

                // electronic flash while hacked
                float flashPattern = sin(_Time.y * _FlashSpeed) * sin(_Time.y * _FlashSpeed * 2.7);

                float flash = step(0.45, flashPattern);

                colour.rgb = lerp(colour.rgb, _FlashColor.rgb, flash * _FlashStrength * _HackAmount);

                colour.rgb = lerp(colour.rgb, _HitFlashColor.rgb, _HitFlash);

                return colour;
            }

            ENDCG
        }


        // third pass draws the first digital ghost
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

                // divide time into quick steps
                float ghostStep = floor(_Time.y * _GhostSpeed);

                // different position every step
                float ghostX = sin(ghostStep * 2.3) * sin(ghostStep * 5.1);
                float ghostY = sin(ghostStep * 1.7) * sin(ghostStep * 4.3);

                // move ghost close to the real body
                o.vertex.x += ghostX * _GhostOffset * _HackAmount * o.vertex.w;
                o.vertex.y += ghostY * _GhostOffset * 0.25 * _HackAmount * o.vertex.w;

                return o;
            }

            fixed4 ghostFrag(v2f i) : SV_Target
            {
                // ghost only exists while hacked
                clip(_HackAmount - 0.01);

                return _GhostColor;
            }

            ENDCG
        }


        // fourth pass draws the second digital ghost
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

                // slightly faster timing than the first ghost
                float ghostStep = floor(_Time.y * (_GhostSpeed * 1.3));

                // use different patterns so the ghosts do not move together
                float ghostX = sin(ghostStep * 3.7) * sin(ghostStep * 1.9);
                float ghostY = sin(ghostStep * 2.9) * sin(ghostStep * 4.7);

                // second ghost moves slightly differently
                o.vertex.x += ghostX * _GhostOffset * 1.25 * _HackAmount * o.vertex.w;
                o.vertex.y += ghostY * _GhostOffset * 0.2 * _HackAmount * o.vertex.w;

                return o;
            }

            fixed4 ghostTwoFrag(v2f i) : SV_Target
            {
                // ghost only exists while hacked
                clip(_HackAmount - 0.01);

                // second ghost is more transparent
                return fixed4(_GhostColor.rgb, _GhostColor.a * 0.5);
            }

            ENDCG
        }
    }
}