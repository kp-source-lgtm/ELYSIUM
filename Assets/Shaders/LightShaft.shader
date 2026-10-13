Shader "LateBloomers/LightShaft"
{
    Properties
    {
        _Color ("Color", Color) = (0.75, 0.85, 1, 1)
        _Intensity ("Intensity", Range(0, 2)) = 0.3
        _EdgeSoftness ("Edge Softness", Range(0.5, 8)) = 2
        _TopWidth ("Top Width", Range(0.1, 2)) = 0.55
        _BottomFade ("Bottom Fade", Range(0.001, 0.5)) = 0.06
        _TopFade ("Top Fade", Range(0.05, 1)) = 0.85
        _PulseSpeed ("Pulse Speed", Float) = 1.6
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }

        Pass
        {
            Blend One One
            ZWrite Off
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            float4 _Color;
            float _Intensity;
            float _EdgeSoftness;
            float _TopWidth;
            float _BottomFade;
            float _TopFade;
            float _PulseSpeed;
            float _PulseAmount;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float height : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                float height = saturate(v.vertex.y * 0.5 + 0.5);
                float4 vertex = v.vertex;
                vertex.xz *= lerp(1, _TopWidth, height);
                o.pos = UnityObjectToClipPos(vertex);
                o.height = height;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 normal = normalize(i.worldNormal.xz + 0.00001);
                float2 view = normalize(_WorldSpaceCameraPos.xz - i.worldPos.xz + 0.00001);
                float facing = pow(saturate(abs(dot(normal, view))), _EdgeSoftness);
                float vertical = smoothstep(0, _BottomFade, i.height) * (1 - smoothstep(1 - _TopFade, 1, i.height));
                float pulse = 1 - _PulseAmount * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed));
                float3 col = _Color.rgb * (_Intensity * facing * vertical * pulse);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, col, float4(0, 0, 0, 0));
                return float4(col, 1);
            }
            ENDCG
        }
    }
}
