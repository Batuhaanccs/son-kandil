// Son Kandil — the underworld burns away like paper. Everything beyond a ragged line in world Z is gone;
// the last metres before the line glow and turn black. Shared by the rock, the furniture and the lava.
#ifndef SONKANDIL_DEVOUR_INCLUDED
#define SONKANDIL_DEVOUR_INCLUDED

float _DevourFront;   // world Z of the line, set for the whole scene

float DevourHash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float DevourNoise(float3 p)
{
    float3 c = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(lerp(DevourHash(c), DevourHash(c + float3(1,0,0)), f.x), lerp(DevourHash(c + float3(0,1,0)), DevourHash(c + float3(1,1,0)), f.x), f.y),
                lerp(lerp(DevourHash(c + float3(0,0,1)), DevourHash(c + float3(1,0,1)), f.x), lerp(DevourHash(c + float3(0,1,1)), DevourHash(c + float3(1,1,1)), f.x), f.y), f.z);
}

// Metres left until the line. Below zero there is nothing any more. The edge breaks in small blocks, like the picture itself.
float DevourLeft(float3 p)
{
    float3 q = floor(p * 6.0) / 6.0;
    return _DevourFront - p.z + (DevourNoise(q * 0.13) - 0.5) * 11.0 + (DevourNoise(q * 0.47) - 0.5) * 4.5 + (DevourNoise(q * 1.9) - 0.5) * 1.5;
}

half3 DevourGlow(half3 color, float left, float3 p)
{
    [branch] if (left > 13.0) return color;
    half rim = smoothstep(0.9, 0.05, left), heat = smoothstep(6.5, 0.3, left);
    half flicker = 0.8h + 0.2h * sin(_Time.y * 11.0 + left * 3.0);
    // What is about to go turns to black flakes; the glow runs in the seams between them and widens.
    float3 q = floor(p * 9.0) / 9.0;
    half seam = 1.0h - abs(DevourNoise(q * 1.35 + float3(0, _Time.y * 0.25, 0)) * 2.0h - 1.0h);
    seam = smoothstep(0.93h - 0.62h * heat, 1.0h - 0.35h * heat, seam) * step(0.02h, heat);
    color *= lerp(0.05h, 1.0h, smoothstep(0.5, 12.0, left));
    return color + (half3(2.6h, 0.62h, 0.07h) * seam * (0.25h + heat) + half3(4.6h, 2.5h, 0.8h) * rim) * flicker;
}
#endif
