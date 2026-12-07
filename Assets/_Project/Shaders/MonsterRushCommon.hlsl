#ifndef MONSTER_RUSH_COMMON_INCLUDED
#define MONSTER_RUSH_COMMON_INCLUDED

// Globals set once per frame by the world stage (hemisphere ambient works for instanced draws, which have no light probes).
float4 _MR_AmbientSky;
float4 _MR_AmbientGround;
float4 _MR_HeroScreen; // xy = hero position in pixels, z = hero view depth, w = fade radius in pixels (0 = off)

float3 MR_Ambient(float3 normal)
{
    return lerp(_MR_AmbientGround.rgb, _MR_AmbientSky.rgb, saturate(normal.y * 0.5 + 0.5));
}

float MR_Hash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float MR_Noise3(float3 x)
{
    float3 i = floor(x), f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(MR_Hash(i), MR_Hash(i + float3(1,0,0)), f.x), lerp(MR_Hash(i + float3(0,1,0)), MR_Hash(i + float3(1,1,0)), f.x), f.y),
                lerp(lerp(MR_Hash(i + float3(0,0,1)), MR_Hash(i + float3(1,0,1)), f.x), lerp(MR_Hash(i + float3(0,1,1)), MR_Hash(i + float3(1,1,1)), f.x), f.y), f.z);
}

// Screen-door fade for foliage that stands between the camera and the hero, so a tree never hides the player.
void MR_ClipOccluder(float3 positionWS, float2 pixel)
{
    if (_MR_HeroScreen.w <= 0) return;
    float depth = -TransformWorldToView(positionWS).z;
    if (depth > _MR_HeroScreen.z - 0.6) return;
    float2 p = pixel;
#if UNITY_UV_STARTS_AT_TOP
    p.y = _ScaledScreenParams.y - p.y;
#endif
    float d = distance(p / _ScaledScreenParams.xy * _ScreenParams.xy, _MR_HeroScreen.xy) / _MR_HeroScreen.w;
    if (d >= 1) return;
    float dither = frac(52.9829189 * frac(dot(floor(pixel), float2(0.06711056, 0.00583715))));
    clip(dither - (1.0 - d * d) * 0.85);
}
#endif
