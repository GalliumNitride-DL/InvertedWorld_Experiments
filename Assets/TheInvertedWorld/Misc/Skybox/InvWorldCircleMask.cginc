// Determines the region (inner, outer, frame) of the skybox

#ifndef INV_WORLD_CIRCLE_MASK_CGINC
#define INV_WORLD_CIRCLE_MASK_CGINC

#include "ChebyshevVoronoi.cginc"
#include "FBMNoise.cginc"
#include "UnityCG.cginc"

inline float MapRangeClamped(float value, float inMin, float inMax, float outMin, float outMax)
{
    float t = saturate((value - inMin) / (inMax - inMin));
    return lerp(outMin, outMax, t);
}

// Rotates a point-vector along the Z axis by degrees
inline float3 RotateAroundZ(float3 dir, float degrees)
{
    float rad = radians(degrees);
    float cosRad = cos(rad);
    float sinRad = sin(rad);
    float3 rotatedDir;
    rotatedDir.x = dir.x * cosRad - dir.y * sinRad;
    rotatedDir.y = dir.x * sinRad + dir.y * cosRad;
    rotatedDir.z = dir.z;
    return rotatedDir;
}

// Sample a predefined float curve
float SampleFloatCurve(float value)
{
    // keyframes:
    // 0.0, 0.0
    // 0.0136, 0.4625
    // 0.1045, 0.15
    // 0.2227, 0.1187
    // 0.2272, 0.5937
    // 0.4159, 0.2062
    // 0.6045, 0.1937
    // 0.6363, 0.7375
    // 0.8000, 0.4312
    // 0.9310, 0.5250
    // 1.0, 1.0
    // lerp between keyframes
    if (value < 0.0136) return lerp(0.0, 0.4625, value / 0.0136);
    else if (value < 0.1045) return lerp(0.4625, 0.15, (value - 0.0136) / (0.1045 - 0.0136));
    else if (value < 0.2227) return lerp(0.15, 0.1187, (value - 0.1045) / (0.2227 - 0.1045));
    else if (value < 0.2272) return lerp(0.1187, 0.5937, (value - 0.2227) / (0.2272 - 0.2227));
    else if (value < 0.4159) return lerp(0.5937, 0.2062, (value - 0.2272) / (0.4159 - 0.2272));
    else if (value < 0.6045) return lerp(0.2062, 0.1937, (value - 0.4159) / (0.6045 - 0.4159));
    else if (value < 0.6363) return lerp(0.1937, 0.7375, (value - 0.6045) / (0.6363 - 0.6045));
    else if (value < 0.8000) return lerp(0.7375, 0.4312, (value - 0.6363) / (0.8000 - 0.6363));
    else if (value < 0.9310) return lerp(0.4312, 0.5250, (value - 0.8000) / (0.9310 - 0.8000));
    else return lerp(0.5250, 1.0, (value - 0.9310) / (1.0 - 0.9310));

}

// texVector: coordinates in i.texcoord space
// gradientZ: radius of inner gradient circle
// Returns: (x, y), x : 0 = frame, 1 = no frame; y : 0 - 1, blend factor between (inner and frame) and outer
fixed2 GetInvWorldCircleMask(float voronoiTexZ, float gradientZ, float3 texVector)
{
    const float halfsqrt2 = 0.70710678118;

    float r = texVector.x + halfsqrt2 * gradientZ;
    r *= 20.0;

    //float3 vec = texVector + float3(voronoiTexZ * halfsqrt2, 0.0, voronoiTexZ * halfsqrt2);
    // Reduce the Voronoi/fBM detail for cheaper evaluation on mobile devices.
    float3 vec = texVector + float3(voronoiTexZ, 0.0, 0.0);
    // Lower the detail octaves from 4 -> 1 (big perf win, modest visual change)
    float dist = VoronoiF1Chebyshev(vec, 30.0, 1, 0.317, 1.0, 1.0);
    // Lower fBM detail and scale to reduce sample cost and higher-frequency noise.
    float noise = fBMNoise(texVector + vec * 3.0, 2.0, 1.0, 0.5, 2.0, 0.0);
    noise = (noise - 0.5) * 0.25;

    float val = dist - r - noise; // GaN's note: noise is almost useless, can be removed for performance
    float fac = MapRangeClamped(val, 0.6, 1.0, 0.0, 1.0);
    float x = step(0.9, fac);
    float y = SampleFloatCurve(fac);

    return float2(x, y);
}
#endif // INV_WORLD_CIRCLE_MASK_CGINC