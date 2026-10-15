Shader "LateBloomers/Environment/SleekPanel"
{
    Properties
    {
        _Color ("Panel Color", Color) = (0.92, 0.94, 0.96, 1.0)
        _SeamColor ("Seam Color", Color) = (0.16, 0.18, 0.22, 1.0)
        _PanelSize ("Panel Size (m)", Float) = 2.0
        _SeamWidth ("Seam Width", Range(0.005, 0.08)) = 0.02
        _Glossiness ("Smoothness", Range(0, 1)) = 0.65
        _Metallic ("Metallic", Range(0, 1)) = 0.2
        _GrimeAmount ("Grime Amount", Range(0, 1)) = 0.35
        _MossAmount ("Moss Amount", Range(0, 1)) = 0.4
        _MossColor ("Moss Color", Color) = (0.28, 0.68, 0.16, 1.0)
        _MossHeight ("Moss Height", Float) = 3.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        fixed4 _Color;
        fixed4 _SeamColor;
        float _PanelSize;
        float _SeamWidth;
        half _Glossiness;
        half _Metallic;
        half _GrimeAmount;
        half _MossAmount;
        fixed4 _MossColor;
        float _MossHeight;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
        };

        float2 hash22(float2 p)
        {
            float3 p3 = frac(float3(p.xyx) * float3(443.897, 441.423, 437.195));
            p3 += dot(p3, p3.yzx + 19.19);
            return frac((p3.xx + p3.yz) * p3.zy);
        }

        float hash21(float2 p)
        {
            float3 p3 = frac(float3(p.xyx) * 0.1031);
            p3 += dot(p3, p3.yzx + 33.33);
            return frac((p3.x + p3.y) * p3.z);
        }

        float noise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float2 u = hash22(i);
            float2 v = hash22(i + float2(1.0, 0.0));
            float2 k = hash22(i + float2(0.0, 1.0));
            float2 l = hash22(i + float2(1.0, 1.0));
            return lerp(lerp(u.x, v.x, f.x), lerp(k.x, l.x, f.x), f.y);
        }

        float fbm2(float2 p)
        {
            return noise(p) * 0.65 + noise(p * 2.3 + float2(1.7, 9.2)) * 0.35;
        }

        // Computes seam mask, panel variance, and downward streaks for a 2D projection
        void evalPlane(float2 coord, bool isVertical, out float seam, out float panelId, out float streaks)
        {
            float2 p = coord / max(0.1, _PanelSize);
            float2 grid = frac(p);
            float2 distToEdge = min(grid, 1.0 - grid);
            seam = 1.0 - smoothstep(0.0, _SeamWidth, min(distToEdge.x, distToEdge.y));

            float2 cell = floor(p);
            panelId = hash21(cell);

            if (isVertical)
            {
                // Streaks running down (coord.y is vertical)
                float streakNoise = noise(float2(coord.x * 3.5, coord.y * 0.35));
                float streakNoiseFine = noise(float2(coord.x * 9.0 + 3.1, coord.y * 0.7));
                streaks = saturate(pow(streakNoise * 1.3, 2.5) + streakNoiseFine * 0.3);
            }
            else
            {
                streaks = fbm2(coord * 1.5) * 0.5;
            }
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // Triplanar blend weights from worldNormal
            half3 blend = pow(abs(IN.worldNormal), 4.0);
            blend /= max(0.0001, (blend.x + blend.y + blend.z));

            // Projections
            // X plane: wall along Z, vertical along Y
            float seamX, idX, streakX;
            evalPlane(IN.worldPos.zy, true, seamX, idX, streakX);

            // Z plane: wall along X, vertical along Y
            float seamZ, idZ, streakZ;
            evalPlane(IN.worldPos.xy, true, seamZ, idZ, streakZ);

            // Y plane: floor/ceiling along X and Z
            float seamY, idY, streakY;
            evalPlane(IN.worldPos.xz, false, seamY, idY, streakY);

            float seam = seamX * blend.x + seamY * blend.y + seamZ * blend.z;
            float panelVar = idX * blend.x + idY * blend.y + idZ * blend.z;
            float verticalStreaks = streakX * blend.x + streakY * blend.y + streakZ * blend.z;

            // Surface grime & stains
            float grimePatches = fbm2(IN.worldPos.xz * 0.8 + float2(IN.worldPos.y * 0.4, 0.0));
            float totalGrime = saturate(verticalStreaks * 0.7 + grimePatches * 0.5) * _GrimeAmount;

            // Base panel color with slight panel-to-panel tint shift
            fixed3 panelCol = _Color.rgb * (0.95 + panelVar * 0.08);

            // Weathering / grime stains
            panelCol = lerp(panelCol, panelCol * fixed3(0.55, 0.52, 0.48), totalGrime);

            // Seam grid
            panelCol = lerp(panelCol, _SeamColor.rgb, seam);

            // Moss creeping up from bottom
            float heightRange = max(0.1, _MossHeight);
            float heightRatio = saturate((_MossHeight - IN.worldPos.y) / heightRange);
            float mossNoise = fbm2(IN.worldPos.xz * 1.8 + float2(IN.worldPos.y * 0.6, 1.2));
            float mossThreshold = (1.0 - heightRatio) * 1.3 - 0.15;
            float mossMask = saturate((mossNoise - mossThreshold) * 4.0) * _MossAmount;

            // Moss also climbs along the seams near the ground
            mossMask = saturate(mossMask + seam * 0.5 * heightRatio * _MossAmount);

            fixed3 vibrantMoss = lerp(_MossColor.rgb, _MossColor.rgb * fixed3(1.15, 1.2, 0.65), mossNoise);
            fixed3 finalAlbedo = lerp(panelCol, vibrantMoss, mossMask);

            o.Albedo = finalAlbedo;
            o.Metallic = _Metallic * (1.0 - mossMask) * (1.0 - seam * 0.5);

            float sm = _Glossiness;
            sm = lerp(sm, 0.08, seam);
            sm = lerp(sm, sm * 0.35, totalGrime);
            sm = lerp(sm, 0.15, mossMask);
            o.Smoothness = sm;

            o.Occlusion = 1.0 - seam * 0.55 - mossMask * 0.25;
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
