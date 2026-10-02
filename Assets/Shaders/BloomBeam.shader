Shader "LateBloomers/BloomBeam"
{
    Properties
    {
        [Header(Core Beam)]
        _CoreColor ("Core Color", Color) = (1, 1, 1, 1) // color of the center
        _BeamColor ("Beam Color", Color) = (1, 0.82, 0.2, 1) // color of the middle
        _HaloColor ("Halo Color", Color) = (1, 0.28, 0.04, 1) // color of the outside 
        _CoreWidth ("Core Width", Range(0.02, 0.45)) = 0.45 // width of the center
        _BeamSigma ("Beam Width (sigma)", Range(0.05, 1)) = 0.32 // gaussian maths
        _BeamDensity ("Optical Density (on axis)", Range(0.1, 20)) = 5 // gaussian maths 
        _Intensity ("Intensity", Range(0, 8)) = 1 // intensity of overall light effect

        [Header(Core Beam)]
        _SparkColor ("Spark Color", Color) = (1, 1, 1, 1) // color of the spark
        _SparkSize ("Spark Size", Range(0.01, 0.5)) = 0.1 // size of the spark in the x axis
        _SparkIntensity ("Spark Intensity", Range(0, 12)) = 1.2 // intensity of the spark effect
        _Charge ("Charge", Range(0, 1)) = 0 // dummy variable to know when to remove the spark
        _BeamReveal ("Beam Reveal", Range(0, 1)) = 1 // dummy variable to know when to release the beam

        [Header(Charge Swell)]
        _SwellAmount ("Swell Amount", Range(0, 3)) = 0.8 // swelling dilation of the spark in the y axis
        _SwellExtent ("Swell Extent", Range(0.02, 0.6)) = 0.14 // swelling dilation of the spark in the x axis
        _SwellFalloff ("Swell Falloff", Range(0.5, 8)) = 2 // the shape of the swell
        _SwellBackflow ("Swell Backflow", Range(0, 2)) = 0.5 // how much the spark moves backwards into the character (recoil)
        _SwellShimmer ("Swell Shimmer", Range(0, 1)) = 0.15 // how much the spark "wobbles"
        _SwellShimmerRate ("Swell Shimmer Rate", Range(0, 40)) = 18 // the rate at which the spark "wobbles"

        // written by SuperLaser so the swell knows which way the barrel points
        [HideInInspector] _BeamOrigin ("Beam Origin (Object Space)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _BeamAxis ("Beam Axis (Object Space)", Vector) = (0, 0, 1, 0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }

        Pass
        {
            // add this light on top of the scene instead of mixing like a texture
            Blend One One

            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            float4 _CoreColor;
            float4 _BeamColor;
            float4 _HaloColor;
            float _CoreWidth;
            float _BeamSigma;
            float _BeamDensity;
            float _Intensity;
            float _Charge;
            float _BeamReveal;
            float4 _SparkColor;
            float _SparkSize;
            float _SparkIntensity;
            float _SwellAmount;
            float _SwellExtent;
            float _SwellFalloff;
            float _SwellBackflow;
            float _SwellShimmer;
            float _SwellShimmerRate;
            float4 _BeamOrigin;
            float4 _BeamAxis;

            v2f vert (appdata v)
            {
                v2f o;

                float3 objectPos = v.vertex.xyz;

                // vertexes swell strongest at the muzzle (u = 0), gone by _SwellExtent along the beam
                float muzzleMask = 1.0 - saturate(v.uv.x / max(_SwellExtent, 1e-4)); // 1 at the muzzle
                muzzleMask = pow(muzzleMask, _SwellFalloff); // sharper beam, 1^n is 1 so anything else decreases by _Swellfalloff 

                float shimmer = 1.0 + _SwellShimmer * sin(_Time.y * _SwellShimmerRate); // oscillates from 0 to 1
                float swell = _SwellAmount * _Charge * muzzleMask * shimmer; // total swell

                // split the vertex into "along the barrel" and "out from the barrel"
                float3 axis = _BeamAxis.xyz;
                axis = length(axis) > 1e-5 ? normalize(axis) : float3(0, 0, 1); // normalize the vector

                float3 fromMuzzle = objectPos - _BeamOrigin.xyz; // vector from muzzle to beam origin
                float3 outward = fromMuzzle - axis * dot(fromMuzzle, axis); // perpendicular component of the pixel or vector

                // zero-length outward stays zero, so centreline vertices are left alone
                objectPos += (outward / max(length(outward), 1e-5)) * swell; // multiply vector by swell factor

                // let the ball bloom back out of the barrel instead of clipping flat
                objectPos -= axis * swell * _SwellBackflow; // backflow option

                o.vertex = UnityObjectToClipPos(float4(objectPos, 1.0)); // assign to 2D space
                o.uv = v.uv; 
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // height: 0 at the centre line, 1 at either edge of the ribbon
                float across = abs(i.uv.y - 0.5) * 2.0;

                // gaussian implementation using across = 0 as the center of the distribution
                float sigma = max(_BeamSigma, 1e-4); // define sigma 
                float tau = _BeamDensity * exp(-(across * across) / (2.0 * sigma * sigma)); // Gaussian with across as x

                // beer-lambert: how much of that depth actually reaches the camera
                // wide soft orange glow, then yellow mid-band, then a hard white needle
                float halo = 1.0 - exp(-tau); // 0-1 weight, tau = 0 = edge, halo = 0 = invisible
                float core = 1.0 - smoothstep(0.0, _CoreWidth, across); // 0-1 weight, white center
                float sleeve = saturate(halo - core * 0.35); // 0-1, yellow middle

                float3 col = 0;
                // all the colors just stack
                col += _HaloColor.rgb * halo; // wide orange 
                col += _BeamColor.rgb * sleeve; // yellow band
                col += lerp(_BeamColor.rgb, _CoreColor.rgb, core) * core; // white needle
                col *= _Intensity; // global brightness multiplier

                // hide the beam body until SuperLaser sets _BeamReveal to 1
                col *= _BeamReveal;

                // circle at the muzzle that only shows while _Charge is rising
                float alongN = saturate(i.uv.x / _SparkSize); // sized to match the spark length
                float dist = sqrt(across * across + alongN * alongN); // distance of spark  
                float sparkShape = pow(saturate(1.0 - dist), 3); // edges fall off faster while middle stays hot
                float flicker = 0.85 + 0.15 * sin(_Time.y * 40.0); // flicker effect

                // applying effects
                float3 spark = _SparkColor.rgb * sparkShape * flicker; 
                spark += _CoreColor.rgb * pow(sparkShape, 4.0);
                spark *= _Charge * _SparkIntensity; 
                col += spark;

                return float4(col, saturate(halo * _BeamReveal + sparkShape * _Charge));
            }
            ENDCG
        }
    }
}
