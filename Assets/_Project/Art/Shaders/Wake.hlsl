// Son Kandil — where the land lives. A map painted by the lamp (LivingLand) and the wave of the morning,
// shared by the ground and by everything that grows on it.
#ifndef SONKANDIL_WAKE_INCLUDED
#define SONKANDIL_WAKE_INCLUDED

TEXTURE2D(_WakeMap); SAMPLER(sampler_WakeMap);
TEXTURE2D(_WakeMeadow); SAMPLER(sampler_WakeMeadow);
float4 _WakeRect;          // x, z of the corner, 1 / size
float4 _WakeWave;          // x, z, reach, 1 / width of its edge
float4 _WakeLamp;          // where the watchman stands, 1 = he carries the sun
float _WakeMeadowScale;

float WakeAt(float3 p)
{
    float painted = SAMPLE_TEXTURE2D_LOD(_WakeMap, sampler_WakeMap, (p.xz - _WakeRect.xy) * _WakeRect.zw, 0).r;
    return max(painted, saturate((_WakeWave.z - distance(p.xz, _WakeWave.xy)) * _WakeWave.w));
}
// The edge that is waking right now: beside the lamp, or under the wave.
float WakeFresh(float3 p)
{
    float lamp = _WakeLamp.w * smoothstep(17.0, 9.0, distance(p.xz, _WakeLamp.xz));
    float d = _WakeWave.z - distance(p.xz, _WakeWave.xy);
    return max(lamp, step(0.5, _WakeWave.z) * smoothstep(-2.0, 2.0, d) * smoothstep(26.0, 4.0, d));
}
#endif
