Shader "Custom/EnemyAttackGlare"
{
    Properties
    {
        [HDR] _GlareColor ("Glare Color", Color) = (1, 0.025, 0.01, 1)
        _Intensity ("Intensity", Range(0, 8)) = 0
        _StreakLength ("Streak Length", Range(0.05, 0.5)) = 0.32
        _StreakThickness ("Streak Thickness", Range(0.002, 0.1)) = 0.012
    }

    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}

        Pass
        {
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _GlareColor;
            float _Intensity;
            float _StreakLength;
            float _StreakThickness;

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Pipe
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Pipe vert(Attributes input)
            {
                Pipe output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                return output;
            }
            

            float Gaussian(float2 position, float2 sigma, float2 footprintVariance)
            {
                float2 originalVariance = sigma * sigma;
                float2 filteredVariance = originalVariance + footprintVariance;
                float amplitude = sqrt((originalVariance.x * originalVariance.y) / (filteredVariance.x * filteredVariance.y));

                return amplitude * exp(-0.5 * dot(position * position, 1.0 / filteredVariance));
            }


            float4 frag(Pipe input) : SV_Target
            {
                float2 position = input.uv * 2.0 - 1.0;
                float2 dx = ddx(position);
                float2 dy = ddy(position);
                float2 footprintVariance = (dx * dx + dy * dy) / 12.0;

                
                float core = Gaussian(position, float2(0.025, 0.025), footprintVariance);
                float halo = Gaussian(position, float2(0.16, 0.12), footprintVariance);
                float streak = Gaussian(position, float2(_StreakLength, _StreakThickness), footprintVariance);
                
                /*
                float core = 1.0 - smoothstep(0.0, 0.08, length(position));
                float halo = 1.0 - smoothstep(0.0, 0.35, length(position));
                float streak = (1.0 - smoothstep(0.0, _StreakThickness, abs(position.y))) * (1.0 - smoothstep(0.0, _StreakLength, abs(position.x)));
                */
                
                float edgeFade = 1.0 - smoothstep(0.8, 1.0, max(abs(position.x), abs(position.y)));

                float3 colour = _GlareColor.rgb * (streak + halo * 0.3);
                colour += float3(1.0, 0.65, 0.45) * core * 1.8;
                colour *= _Intensity * edgeFade;

                return float4(colour, 0);
            }
            ENDHLSL
        }
    }
}