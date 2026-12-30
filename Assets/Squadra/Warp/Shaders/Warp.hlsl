#ifndef SQUADRA_WARP_INCLUDED
#define SQUADRA_WARP_INCLUDED

// What every part of a warp shares (WarpEffects.cs draws them, each for all Darts at once): the warps themselves, the
// space each is told in, how a Dart is drawn out into a line, and the colors.
//
// Each warp has a space of its own, in Dart lengths round the middle of the Dart as it jumps: x ahead, y to its right and
// z toward its top. Everything is worked out from the seconds since the jump alone, so a warp can be held, slowed and
// played from any moment.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "../../Visuals/Shaders/SquadraNoise.hlsl"

// As WarpEffects.Record lays it out.
struct WarpRecord
{
    float4 place;   // the Dart's middle, and its length
    float4 ahead;   // the way it flies, and the seconds since its jump, negative before it
    float4 top;     // toward its top, and a number of its own
    float4 owner;   // its owner's color (linear), and 1 when it arrives, 0 when it leaves
    float4 state;   // how far space is gathered, how hushed it is, how far the hull is light, and how strong it shows
    float4 shares;  // what it has of its own: of the bow wave, the threads, what a Dart's passage leaves, the flash and ripple
    float4 scale;   // a Dart's length, in lengths of this warp: less than 1 where a squadron shares one
};

StructuredBuffer<WarpRecord> _Warps;
int _First; // where in there the ones drawn now begin

WarpRecord WarpOf(uint instance) { return _Warps[instance + (uint)_First]; }

// As in WarpTiming.cs: how long before the jump the nose starts to be drawn out, and how long all of it takes.
static const float DrawsAhead = 0.06;
static const float DrawSeconds = 0.38;

// How far away a Dart is as a line of light, as good as at the vanishing point.
static const float Beyond = 120.0;

static const float Tau = 6.2831853;

float Since(WarpRecord warp) { return warp.ahead.w; }
float Seed(WarpRecord warp) { return warp.top.w; }
bool Arrives(WarpRecord warp) { return warp.owner.w > 0.5; }
// Ahead for a Dart that leaves, behind for one that arrives: the side the rest of its way lies on.
float Outward(WarpRecord warp) { return Arrives(warp) ? -1.0 : 1.0; }
// Where space is pierced: ahead of the nose, or behind the tail of a Dart that arrives.
float Focus(WarpRecord warp) { return Arrives(warp) ? -0.95 : 1.05; }

float3 WarpDirection(WarpRecord warp, float3 local)
{
    float3 right = cross(warp.top.xyz, warp.ahead.xyz);
    return warp.ahead.xyz * local.x + right * local.y + warp.top.xyz * local.z;
}

float3 WarpToWorld(WarpRecord warp, float3 local)
{
    return warp.place.xyz + warp.place.w * WarpDirection(warp, local);
}

// How far from the camera all of what warps ends, the point it goes through and every Dart with it: only what is farther
// away is behind the warp.
float WarpDepth(WarpRecord warp)
{
    float middle = -TransformWorldToView(warp.place.xyz).z;
    float point_ = -TransformWorldToView(WarpToWorld(warp, float3(Focus(warp), 0.0, 0.0))).z;
    return max(point_, middle + 0.62 * warp.place.w);
}

// A bump of light: 1 where x is 0, next to nothing past 2.
float Bell(float x)
{
    return exp(-x * x);
}

// A vertex of something that is not there now: all of its triangle's corners end up in one point.
float4 Nowhere()
{
    return float4(2.0, 2.0, 2.0, 1.0);
}

// On the screen, however far away: the light runs off to the vanishing point past any camera's far plane, which would cut
// it off.
float4 WarpToScreen(float3 position)
{
    float4 screen = TransformWorldToHClip(position);
    #if UNITY_REVERSED_Z
    screen.z = max(screen.z, 0.0);
    #else
    screen.z = min(screen.z, screen.w);
    #endif
    return screen;
}

// Where on the screen that is, from 0 to 1 each way.
float2 ScreenOf(float4 positionCS)
{
    float2 at = positionCS.xy / positionCS.w * 0.5;
    #if UNITY_UV_STARTS_AT_TOP
    at.y = -at.y;
    #endif
    return at + 0.5;
}

float3 ToEye(float3 position)
{
    return unity_OrthoParams.w > 0.5 ? UNITY_MATRIX_V[2].xyz : normalize(GetCameraPositionWS() - position);
}

// The world's length of a pixel of a picture 1080 pixels high, at a place on the screen.
float PixelAt(float4 positionCS)
{
    return 2.0 * abs(positionCS.w) / (1080.0 * abs(UNITY_MATRIX_P._m11));
}

// ------------------------------------------------------------------ the Dart drawn out into a line

// How far the drawing out has come, from 0, whole, to 1, gone; the other way round for a Dart that arrives.
float DrawnShare(WarpRecord warp)
{
    float since = Arrives(warp) ? -Since(warp) : Since(warp);
    return saturate((since + DrawsAhead) / DrawSeconds);
}

float DrawnReach(float share)
{
    return Beyond * pow(share, 4.2);
}

// How far along its way a point of the hull is carried: first, at the end that goes ahead, only the very tip, as glass is
// drawn from a melt, and then all of it. lead is 1 at that end and 0 at the other.
float DrawnOut(float share, float lead)
{
    float hold = lerp(7.0, 0.12, pow(share, 0.8));
    return DrawnReach(share) * pow(saturate(lead), hold);
}

// How much thinner it gets there.
float DrawnThin(float share, float lead)
{
    float hold = lerp(7.0, 0.12, pow(share, 0.8));
    float slope = DrawnReach(share) * hold * pow(max(lead, 0.02), hold - 1.0);
    return pow(1.0 + 1.1 * slope, -0.62) * (1.0 - 0.97 * smoothstep(0.45, 0.95, share));
}

// ------------------------------------------------------------------ the hole it goes through

// Its radius wide open, in Dart lengths, and the seconds until it starts to close and until it has closed.
static const float RiftRadius = 0.32;
static const float RiftHolds = 0.26;
static const float RiftCloses = 0.80;

// The seconds since it opened, on the clock of a hole of full size. One that a Dart arrives through opens before the Dart is
// there. In a squadron, where there are many, each but the first is smaller and sooner gone.
float RiftAge(WarpRecord warp) { return (Since(warp) + (Arrives(warp) ? 0.20 : 0.0)) / lerp(0.10, 1.0, warp.shares.z); }
float RiftSize(WarpRecord warp) { return lerp(0.25, 1.0, warp.shares.z); }

// How far open it is, across the Dart and toward its top: it springs open and shuts to a slit.
float2 RiftOpen(float age)
{
    float open = 1.0 - exp(-max(age, 0.0) / 0.05);
    float spring = 1.0 + 0.14 * exp(-age * 11.0) * sin(age * 46.0);
    float shut = smoothstep(RiftHolds, RiftCloses, age);
    return open * spring * float2(1.0 - pow(shut, 0.8), 1.0 - 0.55 * shut * shut);
}

// ------------------------------------------------------------------ color

// The owner's color at its full brightness.
float3 Hue(WarpRecord warp)
{
    return warp.owner.rgb / max(max(warp.owner.r, warp.owner.g), max(warp.owner.b, 1e-3));
}

// The owner's color as something that glows from within shows it, deeper than its paint: bright, the paint's own would pale.
float3 Ember(WarpRecord warp)
{
    return pow(max(Hue(warp), 1e-3), 1.8);
}

// Light split as by a soap film: ice blue, violet, pale gold and round again.
float3 Fringe(float turn)
{
    float3 ice = float3(0.30, 0.78, 1.00);
    float3 violet = float3(0.62, 0.36, 1.00);
    float3 gold = float3(1.00, 0.72, 0.38);
    float at = frac(turn) * 3.0;
    float3 color = lerp(ice, violet, smoothstep(0.0, 1.0, at));
    color = lerp(color, gold, smoothstep(1.0, 2.0, at));
    return lerp(color, ice, smoothstep(2.0, 3.0, at));
}

// Cold light is the owner's color, hot light is white with a breath of blue.
float3 Glow(WarpRecord warp, float heat)
{
    return lerp(Hue(warp), float3(0.86, 0.94, 1.0), saturate(heat));
}

#endif
