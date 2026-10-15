Shader "LateBloomers/Environment/Foliage"
{
    Properties
    {
        _Color ("Main Color", Color) = (1, 1, 1, 1)
        _WindStrength ("Wind Strength", Range(0, 1)) = 0.12
        _WindSpeed ("Wind Speed", Float) = 1.6
        _WindScale ("Wind Scale", Float) = 0.4
        _Glossiness ("Smoothness", Range(0, 1)) = 0.1
        _Translucency ("Translucency", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200
        Cull Off

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
        #pragma target 3.0

        fixed4 _Color;
        float _WindStrength;
        float _WindSpeed;
        float _WindScale;
        half _Glossiness;
        half _Translucency;

        struct Input
        {
            float4 color : COLOR;
            float3 worldPos;
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);

            float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
            float windWeight = v.color.a;

            float time = _Time.y * _WindSpeed;
            float wave1 = sin(time + (worldPos.x + worldPos.z) * _WindScale);
            float wave2 = cos(time * 0.75 + (worldPos.x * 0.85 - worldPos.z * 1.15) * _WindScale);

            float3 windWorld = float3(wave1, wave1 * 0.15, wave2) * (_WindStrength * windWeight);
            float3 localWind = mul((float3x3)unity_WorldToObject, windWorld);

            v.vertex.xyz += localWind;
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed3 albedo = IN.color.rgb * _Color.rgb;

            o.Albedo = albedo;
            o.Metallic = 0.0;
            o.Smoothness = _Glossiness;

            float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
            float3 viewDir = normalize(_WorldSpaceCameraPos - IN.worldPos);
            float backlight = saturate(dot(-lightDir, viewDir)) * _Translucency;
            o.Emission = albedo * backlight * 0.35;

            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
