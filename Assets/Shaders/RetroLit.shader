Shader "LateBloomers/RetroLit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        [Toggle(_VERTEXCOLOR)] _UseVertexColor ("Multiply Vertex Color", Float) = 0
        _Wrap ("Light Wrap", Range(0,1)) = 0.2

        [Header(Cutout)]
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Alpha Cutout", Float) = 0
        _Cutoff ("Cutoff", Range(0,1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2

        [Header(World Space Mapping)]
        [Toggle(_TRIPLANAR)] _Triplanar ("World Space Mapping", Float) = 0
        _TilesPerUnit ("Tiles Per Unit", Float) = 0.25
        _TextureStrength ("Texture Strength", Range(0,1)) = 1

        [Header(Height Gradient)]
        [Toggle(_GRADIENT)] _UseGradient ("Height Gradient", Float) = 0
        _GroundColor ("Ground Color", Color) = (0.6,0.5,0.4,1)
        _TopColor ("Top Color", Color) = (1,1,1,1)
        _GradientHeight ("Gradient Height", Float) = 4
        _GradientPower ("Gradient Power", Range(0.1,10)) = 1

        [Header(Wind)]
        [Toggle(_WIND)] _UseWind ("Wind Sway", Float) = 0
        _WindStrength ("Wind Strength", Range(0,1)) = 0.3
        _WindSpeed ("Wind Speed", Range(0,10)) = 1.5
        _WindDensity ("Wind Density", Range(0,5)) = 0.6

        [Header(Emission)]
        [Toggle(_EMISSION)] _UseEmission ("Emission", Float) = 0
        [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,1)
        _EmissionMap ("Emission Map", 2D) = "white" {}

        [Header(Vertex Snap)]
        [Toggle(_VERTEXSNAP)] _UseSnap ("Vertex Snap", Float) = 0
        _SnapGrid ("Snap Grid", Range(0.005,0.2)) = 0.03
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        Cull [_Cull]

        CGPROGRAM
        #pragma surface surf Retro fullforwardshadows addshadow vertex:vert alphatest:_Cutoff
        #pragma target 3.0
        #pragma shader_feature_local _VERTEXCOLOR
        #pragma shader_feature_local _ALPHATEST_ON
        #pragma shader_feature_local _TRIPLANAR
        #pragma shader_feature_local _GRADIENT
        #pragma shader_feature_local _WIND
        #pragma shader_feature_local _EMISSION
        #pragma shader_feature_local _VERTEXSNAP

        sampler2D _MainTex;
        float4 _MainTex_ST;
        sampler2D _EmissionMap;
        fixed4 _Color;
        half _Wrap;
        float _TilesPerUnit;
        half _TextureStrength;
        fixed4 _GroundColor;
        fixed4 _TopColor;
        float _GradientHeight;
        float _GradientPower;
        float _WindStrength;
        float _WindSpeed;
        float _WindDensity;
        half4 _EmissionColor;
        float _SnapGrid;

        struct Input
        {
            float2 texUV;
            float3 worldPos;
            float3 worldNormal;
            float4 vcol;
            float objY;
        };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.texUV = TRANSFORM_TEX(v.texcoord.xy, _MainTex);
            o.vcol = v.color;
            o.objY = v.vertex.y;

            #ifdef _WIND
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float t = _Time.y * _WindSpeed;
                float sway = sin(t + wp.x * _WindDensity + wp.z * _WindDensity * 0.7)
                           + 0.5 * sin(t * 1.7 + wp.z * _WindDensity * 1.3 + wp.y * _WindDensity);
                v.vertex.x += sway * _WindStrength * 0.05 * max(v.vertex.y, 0);
                v.vertex.z += sway * _WindStrength * 0.025 * max(v.vertex.y, 0);
            #endif

            #ifdef _VERTEXSNAP
                float4 vp = mul(UNITY_MATRIX_MV, v.vertex);
                vp.xyz = round(vp.xyz / _SnapGrid) * _SnapGrid;
                v.vertex = mul(unity_WorldToObject, mul(UNITY_MATRIX_I_V, vp));
            #endif
        }

        half4 LightingRetro (SurfaceOutput s, half3 lightDir, half atten)
        {
            half ndl = dot(s.Normal, lightDir);
            half diff = saturate((ndl + _Wrap) / (1 + _Wrap));
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * diff * atten;
            c.a = s.Alpha;
            return c;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            #ifdef _TRIPLANAR
                float3 n = pow(abs(IN.worldNormal), 8);
                n /= (n.x + n.y + n.z);
                float3 p = IN.worldPos * _TilesPerUnit;
                fixed4 tex = tex2D(_MainTex, p.zy) * n.x + tex2D(_MainTex, p.xz) * n.y + tex2D(_MainTex, p.xy) * n.z;
                tex.rgb = lerp(fixed3(1,1,1), tex.rgb, _TextureStrength);
            #else
                fixed4 tex = tex2D(_MainTex, IN.texUV);
            #endif

            fixed4 c = tex * _Color;

            #ifdef _VERTEXCOLOR
                c.rgb *= IN.vcol.rgb;
            #endif

            #ifdef _GRADIENT
                float g = pow(saturate(IN.objY / max(_GradientHeight, 0.001)), _GradientPower);
                c.rgb *= lerp(_GroundColor.rgb, _TopColor.rgb, g);
            #endif

            o.Albedo = c.rgb;

            #ifdef _EMISSION
                o.Emission = tex2D(_EmissionMap, IN.texUV).rgb * _EmissionColor.rgb;
            #endif

            #ifdef _ALPHATEST_ON
                o.Alpha = c.a;
            #else
                o.Alpha = 1;
            #endif
        }
        ENDCG
    }
    FallBack "Diffuse"
}
