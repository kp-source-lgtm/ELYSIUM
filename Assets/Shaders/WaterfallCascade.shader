// Original waterfall implementation; UV0 must span 0..1, V=1 at the lip.
// Built-in pipeline conventions and fog macros:
// https://docs.unity.com/en-us/engine/6000.3/manual/materials-and-shaders/shaders/writing-shaders-birp/built-in-shader-examples/fog
Shader "LateBloomers/Waterfall Cascade"
{
    Properties
    {
        _DeepColor ("Deep Water", Color) = (0.12,0.28,0.29,1)
        _ShallowColor ("Water Highlights", Color) = (0.40,0.64,0.62,1)
        _FoamColor ("Foam", Color) = (0.82,0.89,0.80,1)
        _FlowSpeed ("Downward Flow Speed", Range(0,2)) = 0.45
        _StreamCount ("Streams Across Width", Range(2,40)) = 14
        _VerticalScale ("Flow Detail Along Height", Range(1,30)) = 12
        _Warp ("Stream Meander", Range(0,1)) = 0.28
        _FoamAmount ("Suspended Foam", Range(0,1)) = 0.3
        _BaseFoam ("Impact Foam Height", Range(0.01,0.4)) = 0.12
        _LipFoam ("Lip Foam Height", Range(0.001,0.15)) = 0.025
        _EdgeFade ("Side Feather Width", Range(0.001,0.2)) = 0.045
        _Opacity ("Water Opacity", Range(0,1)) = 0.88
        _RimStrength ("Grazing Highlight", Range(0,1)) = 0.22
        _Ambient ("Minimum Illumination", Range(0,1)) = 0.55
        _FogStrength ("Scene Fog Strength", Range(0,1)) = 1
        [Toggle] _FlipV ("Reverse Mesh V", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        // Existing scene has separate front/back meshes; avoid drawing both faces twice.
        Cull Back
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            float4 _DeepColor, _ShallowColor, _FoamColor;
            float _FlowSpeed, _StreamCount, _VerticalScale, _Warp;
            float _FoamAmount, _BaseFoam, _LipFoam, _EdgeFade;
            float _Opacity, _RimStrength, _Ambient, _FlipV, _FogStrength;
            struct Attributes { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                half3 normal : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = float2(v.uv.x, lerp(v.uv.y, 1.0-v.uv.y, _FlipV));
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            // Four inexpensive arithmetic hashes per noise sample. No textures or loops.
            float Hash(float2 p)
            {
                float3 q = frac(float3(p.x,p.y,p.x) * 0.1031);
                q += dot(q,q.yzx + 33.33);
                return frac((q.x+q.y)*q.z);
            }
            float Noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                float2 w = f*f*(3.0-2.0*f);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),w.x),
                            lerp(Hash(cell+float2(0,1)),Hash(cell+1.0),w.x),w.y);
            }
            float Band(float threshold, float signal)
            {
                // Pixel-footprint smoothing keeps foam stable as the camera pulls back.
                float aa = max(fwidth(signal),0.015);
                return smoothstep(threshold-aa,threshold+aa,signal);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                // A concave travel coordinate makes features accelerate toward the base.
                // Adding time moves constant-phase contours toward decreasing V.
                float down = saturate(1.0-uv.y);
                float travel = (sqrt(1.0+3.0*down)-1.0)/1.0;
                float time = _Time.y*_FlowSpeed;
                float2 flow = float2(uv.x*_StreamCount, (1.0-travel+time)*_VerticalScale);
                float broad = Noise(float2(flow.x*0.43,flow.y*0.21));
                flow.x += (broad-0.5)*_Warp*2.0;
                float ribbons = Noise(float2(flow.x,flow.y*0.35));
                float flecks = Noise(flow*float2(1.9,1.1)+float2(17.1,time*1.7));
                float detail = ribbons*0.72+flecks*0.28;
                float waterBands = 0.45*Band(0.34,detail)+0.55*Band(0.66,detail);
                half3 water = lerp(_DeepColor.rgb,_ShallowColor.rgb,waterBands);
                float suspended = Band(lerp(0.94,0.48,_FoamAmount),detail);
                // Irregular UV masks work without requesting camera depth on WebGL.
                float baseHeight = _BaseFoam*lerp(0.55,1.5,flecks);
                float baseMask = 1.0-smoothstep(baseHeight*0.4,baseHeight,uv.y);
                float lipMask = smoothstep(1.0-_LipFoam,1.0,uv.y);
                float foam = saturate(max(suspended,max(baseMask,lipMask*0.8)));
                half3 n = normalize(i.normal);
                half3 viewDir = normalize(_WorldSpaceCameraPos-i.worldPos);
                float rim = 1.0-saturate(abs(dot(n,viewDir)));
                rim = rim*rim*rim*_RimStrength;
                half3 lightDir = normalize(UnityWorldSpaceLightDir(i.worldPos));
                half diffuse = saturate(dot(n,lightDir))*0.5+0.5;
                half3 illumination = _Ambient + (1.0-_Ambient)*_LightColor0.rgb*diffuse;
                half3 color = lerp(water,_FoamColor.rgb,foam)*illumination;
                color += _ShallowColor.rgb*rim*(1.0-foam);
                float edgeDistance = min(uv.x,1.0-uv.x);
                float edge = smoothstep(0.0,_EdgeFade,edgeDistance-(broad-0.5)*_EdgeFade*0.65);
                float bottomFade = smoothstep(0.0,0.018,uv.y);
                half alpha = edge*bottomFade*lerp(_Opacity,1.0,foam);
                half4 result = half4(color,alpha);
                // The adjacent pond is unfogged; allow the material to match it.
                half3 unfogged = result.rgb;
                UNITY_APPLY_FOG(i.fogCoord,result);
                result.rgb = lerp(unfogged, result.rgb, _FogStrength);
                return result;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
