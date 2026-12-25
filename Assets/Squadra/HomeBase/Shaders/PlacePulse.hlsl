#ifndef SQUADRA_PLACE_PULSE_INCLUDED
#define SQUADRA_PLACE_PULSE_INCLUDED

// The light a place sends through its plan, or through the lamps of its building once it stands (PlaceSite.cs). Its front
// has got front units from the point it started at, measured with a weight for every axis: soft ahead of the front, and
// fading over trail behind it, in waves where there are any.
half Pulse(float3 fromStart, float3 axes, float front, float trail, float waves)
{
    float behind = front - length(fromStart * axes);
    half lit = smoothstep(-0.06, 0.0, behind) * exp(-max(behind, 0.0) / trail);
    return lit * (0.5 + 0.5 * cos(behind * waves * TWO_PI));
}

#endif
