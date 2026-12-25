#ifndef SQUADRA_ROOM_LIGHT_INCLUDED
#define SQUADRA_ROOM_LIGHT_INCLUDED

// The light of the small galaxy over the table on the bridge (WarRoom.cs). _RoomLight: where it hangs, and how far it has
// turned (radians); _RoomGlow: its color, and how far out its light gets.
float4 _RoomLight;
float4 _RoomGlow;

// Brighter where one of its two arms points, wound as they are, so the light goes round over the walls and the people.
half3 RoomLight(float3 positionWS, half3 normalWS)
{
    float3 to = _RoomLight.xyz - positionWS;
    float flat2 = dot(to.xz, to.xz);
    if (flat2 > _RoomGlow.a * _RoomGlow.a || abs(to.y) > 0.2) return 0.0;

    float away = sqrt(flat2 + to.y * to.y) + 1e-3;
    half arms = 0.5 + 0.5 * cos(2.0 * (atan2(to.z, to.x) - _RoomLight.w) + 3.0 * log(away + 0.05));
    half faces = saturate(dot(normalWS, to / away) * 0.7 + 0.3);
    half3 color = lerp(_RoomGlow.rgb, dot(_RoomGlow.rgb, 0.333).xxx * half3(0.9, 1.05, 1.25), arms * 0.6);
    return color * ((0.12 + 1.1 * arms * arms) * faces / (0.35 + 2.0 * away * away));
}

#endif
