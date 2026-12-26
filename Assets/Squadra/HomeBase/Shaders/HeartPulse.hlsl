#ifndef SQUADRA_HEART_PULSE_INCLUDED
#define SQUADRA_HEART_PULSE_INCLUDED

// The base's heart and the light it sends round (BaseHeart.cs). _Heart: where it hangs (x and z), and the heights of its
// top and its foot. _HeartBeat: how far down it the light has got (0 to 1) and how strongly it glows there, then how far
// out on the roads it has got and how strong it is there.
float4 _Heart;
float4 _HeartBeat;

// How much brighter than at rest a glowing part of the heart is; 1 for everything that isn't part of it.
half HeartGlow(float3 positionWS)
{
    float2 off = positionWS.xz - _Heart.xy;
    // Without a heart both heights are 0.
    if (positionWS.y > _Heart.z || dot(off, off) > 4.0 || _Heart.w >= _Heart.z) return 1.0;

    float under = _Heart.z - positionWS.y;
    float away = (under / max(_Heart.z - _Heart.w, 0.01) - _HeartBeat.x) / 0.17;
    // It is dim before the light comes, which makes that seem brighter than it is.
    half glow = 0.42 + _HeartBeat.y * (0.3 + 3.6 * exp(-away * away));
    return lerp(1.0, glow, saturate(4.0 * under));
}

#endif
