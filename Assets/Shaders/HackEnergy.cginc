// Shared by HackedEnemy and RetroLitEnemy so both enemy material families
// use the same crisp, single-surface hacking effect. No ghost geometry.
#ifndef LATE_BLOOMERS_HACK_ENERGY_INCLUDED
#define LATE_BLOOMERS_HACK_ENERGY_INCLUDED
        half4 _HackEnergyColor, _HackSurfaceColor;
        float _HackSurfaceBlend;
        float _HackEnergy, _HackSweepRate, _HackBurstRate, _HackStartTime;
        // World-vertical height relative to the renderer origin. Imported meshes may
        // use local Z as their up axis; local Y incorrectly scans across their depth.
        // Relative height also follows renderer translation after the hack starts.
        float4 _HackBounds;

        // One explicit game-time clock shared with the CPU start timestamp.
        // Built-in _Time can restart across scenes; Time.time does not.
        float _LBHackTime, _LBHackClockReady;

        float HackAge()
        {
            float now = _LBHackClockReady > 0.5 ? _LBHackTime : _Time.y;
            return max(0.0, now - max(_HackStartTime, 0.0));
        }

        float HackBurst(float age)
        {
            float cycle = frac(age * _HackBurstRate);
            float envelope = saturate(1.0-cycle/0.42);
            return envelope*envelope;
        }


half3 ApplyHackEnergy(half3 color, float height, float3 normal, float3 view,
                     half3 quietSurface, float hack, float flashStrength, half3 flashColor)
{
                hack = saturate(hack);
                float age = HackAge();
                float h = (height - _HackBounds.x) / max(_HackBounds.y - _HackBounds.x, 0.001);
                float sweepCentre = frac(age * _HackSweepRate) * 1.4 - 0.2;
                float distanceToSweep = abs(h - sweepCentre);
                float aa = max(fwidth(h), 0.003);
                float sweepCore = 1.0-smoothstep(0.018, 0.018+aa*2.0, distanceToSweep);
                float sweepHalo = 1.0-smoothstep(0.025, 0.19, distanceToSweep);
                float rim = pow(1.0-saturate(dot(normal, view)), 2.0);

                // Object-space scan detail fades out when too small to resolve.
                float scanCoord = h*32.0-age*2.5;
                float fineScan = 0.5+0.5*cos(scanCoord*6.2831853);
                fineScan *= 1.0-smoothstep(0.3, 0.9, fwidth(scanCoord));
                float burst = HackBurst(age);
                float entrance = exp2(-age*12.0);
                float energy = 0.18 + rim*(0.75+burst*0.55)
                             + sweepHalo*0.5 + sweepCore*1.2 + fineScan*0.12;
                // The reference effect uses a restrained surface under the cyan energy.
                // Suppress busy albedo only while hacked; preserve light and form.
                color = lerp(color, quietSurface, hack * _HackSurfaceBlend);
                // Darken slightly under the electrical overlay to preserve contrast.
                color *= 1.0-hack*0.2;
                color += _HackEnergyColor.rgb * energy * _HackEnergy * hack;
                color += half3(0.45,0.8,0.85)*sweepCore*0.35*hack;
                // A short onset flash, then restrained pulses instead of continuous strobing.
                float flash = saturate(entrance + burst*0.16);
                color = lerp(color, flashColor, flash*flashStrength*hack);

    return color;
}
#endif
