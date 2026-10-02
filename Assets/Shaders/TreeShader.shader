Shader "Unlit/TreeShader"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Texture", 2D) = "white" {}
        _MaxWorldPosX("X-position of end of level", Float) = 80.0 // x-position for tree gradient and wavy effects to reach its maximum (should be approx. position of end of level)
        _MaxTintAmount("Minimum tree brightness (percentage)", Float) = 0.4 // minimum tree brightness, to prevent trees being too dark
    }
    SubShader
    {
        Pass
        {
            Tags {"LightMode"="ForwardBase"
                  "RenderType"="Opaque"}
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc" // shadow helper functions and macros

            // multiple variants, in case we need to debug this
            //#pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            // variables
            static const float3 baseWorldPos = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)); // get object position (by multiplying the given matrix), https://docs.unity3d.com/6000.1/Documentation/Manual/SL-UnityShaderVariables.html
            float _MaxWorldPosX;
            float _MaxTintAmount;

            // vertex to fragment struct
            struct v2f
            {
                float2 uv : TEXCOORD0;
                SHADOW_COORDS(1) // put shadows data into TEXCOORD1
                fixed3 diff : COLOR0;
                fixed3 ambient : COLOR1;
                float4 pos : SV_POSITION;
            };

            // vertex shader
            v2f vert(appdata_base v)
            {
                v2f o;

                // wavy trees based on progress through level
                float displacementDiv = clamp((baseWorldPos.x/_MaxWorldPosX) * 200, 20, 200); // value to divide by, increases as object's x-position increases
                float displacementAmount = v.vertex.x * sin(_Time).y / displacementDiv; // get displacement amount based on object's x-position
                float4 displacement = float4(displacementAmount, 0.0f, -displacementAmount, 0.0f);
				v.vertex += displacement;
                o.pos = UnityObjectToClipPos(v.vertex);

                // lighting/shadow stuff
                o.uv = v.texcoord;
                half3 worldNormal = UnityObjectToWorldNormal(v.normal);
                half nl = max(0, dot(worldNormal, _WorldSpaceLightPos0.xyz));
                o.diff = nl * _LightColor0.rgb; // add light colour
                o.ambient = ShadeSH9(half4(worldNormal,1));

                return o;
            }

            sampler2D _MainTex;

            // fragment/pixel shader
            fixed4 frag(v2f i) : SV_Target
            {
                // apply lighting/shadows
                fixed4 col = tex2D(_MainTex, i.uv);
                fixed3 lighting = i.diff + i.ambient;
                col.rgb *= lighting;

                // change colours based on progress through level
                float tintAmount = 1-baseWorldPos.x/_MaxWorldPosX; // percentage to change each colour by
                float tintAmountClamped = clamp(tintAmount, _MaxTintAmount, 1); // clamp amount to between original and percentage of original (to prevent black trees or too-bright trees)
                // darken at different rates for each colour
                col.rgb.r *= pow(sqrt(tintAmountClamped), 1.5);
                col.rgb.g *= tintAmountClamped;
                col.rgb.b *= sqrt(tintAmountClamped);

                return col;
            }
            ENDCG
        }
    }
}