#ifndef SQUADRA_BASE_WAKING_INCLUDED
#define SQUADRA_BASE_WAKING_INCLUDED

#include "Assets/Squadra/Visuals/Shaders/SquadraNoise.hlsl"

// How far the base's lights have come up as it wakes for its commander (BaseWaking.cs). x: how far out from the citadel
// they are on already, in units; y: 1 while it wakes, 0 once all are on; zw: where the citadel stands.
float4 _BaseWaking;

// Whole sections of the base come on together, like switched by breakers: each a little early or late, and with one
// stutter before it holds.
half Awake(float3 positionWS)
{
    if (_BaseWaking.y < 0.5) return 1.0;

    float2 out2 = positionWS.xz - _BaseWaking.zw;
    float distance = length(out2);
    // What stands right over the middle has no direction, and atan2 no answer.
    float turn = distance > 0.01 ? atan2(out2.y, out2.x) : 0.0;
    float2 section = floor(float2(turn * 3.8197, distance / 2.2));
    float since = _BaseWaking.x - distance - (Hash21(section + 41.0) - 0.5) * 2.4;
    half stutter = since > 0.75 && since < 1.35 ? 0.12 : 1.0;
    return saturate(since * 2.0) * stutter;
}

#endif
