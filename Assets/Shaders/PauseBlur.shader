Shader "Hidden/PauseBlur"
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
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float2 _BlurDirection;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 step = _BlurDirection * _MainTex_TexelSize.xy;
                float2 near = step * 1.3846153846;
                float2 far = step * 3.2307692308;

                fixed4 color = tex2D(_MainTex, i.uv) * 0.2270270270;
                color += tex2D(_MainTex, i.uv + near) * 0.3162162162;
                color += tex2D(_MainTex, i.uv - near) * 0.3162162162;
                color += tex2D(_MainTex, i.uv + far) * 0.0702702703;
                color += tex2D(_MainTex, i.uv - far) * 0.0702702703;
                return color;
            }
            ENDCG
        }
    }
}
