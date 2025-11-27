// Unity CG Shader Include file
//
// Implements a 3D Fractional Brownian Motion (fBM) noise texture,
// similar to Blender's "Noise Texture" node. The output is normalized to [0, 1].
//
// Features:
// - Scale: Controls the overall size of the noise pattern.
// - Detail: Number of fractal octaves for added detail.
// - Roughness: Controls the influence of higher-frequency octaves (persistence).
// - Lacunarity: Controls the frequency multiplier for successive octaves.
// - Distortion: Displaces the noise input coordinates with another noise function,
//               creating a swirling effect.
//
// Author: GitHub Copilot
// Date: 2025-11-03
//

#ifndef FBM_NOISE_CGINC
#define FBM_NOISE_CGINC

// A common hashing function to generate a pseudo-random float from a 3D vector.
// This is used to create the base value noise.
float hash31(float3 p)
{
    p = frac(p * float3(443.897, 441.423, 437.195));
    p += dot(p, p.yzx + 19.19);
    return frac((p.x + p.y) * p.z);
}

// 3D Value Noise function.
// It generates a random value for each point in the grid and smoothly interpolates between them.
float valueNoise3D(float3 p)
{
    float3 pi = floor(p); // Integer part of the position (cell index)
    float3 pf = p - pi;   // Fractional part of the position

    // Smoothly interpolate the fractional part for smoother transitions
    float3 w = pf * pf * (3.0 - 2.0 * pf);

    // Get the hash value for each of the 8 corners of the cell
    float n000 = hash31(pi + float3(0.0, 0.0, 0.0));
    float n100 = hash31(pi + float3(1.0, 0.0, 0.0));
    float n010 = hash31(pi + float3(0.0, 1.0, 0.0));
    float n110 = hash31(pi + float3(1.0, 1.0, 0.0));
    float n001 = hash31(pi + float3(0.0, 0.0, 1.0));
    float n101 = hash31(pi + float3(1.0, 0.0, 1.0));
    float n011 = hash31(pi + float3(0.0, 1.0, 1.0));
    float n111 = hash31(pi + float3(1.0, 1.0, 1.0));

    // Trilinear interpolation of the 8 corner values
    float n00 = lerp(n000, n100, w.x);
    float n01 = lerp(n001, n101, w.x);
    float n10 = lerp(n010, n110, w.x);
    float n11 = lerp(n011, n111, w.x);
    
    float n0 = lerp(n00, n10, w.y);
    float n1 = lerp(n01, n11, w.y);

    return lerp(n0, n1, w.z);
}

// Main function to generate the 3D fBM noise with distortion.
// The output is normalized to the [0, 1] range.
float fBMNoise(float3 p, float scale, float detail, float roughness, float lacunarity, float distortion)
{
    // --- Distortion ---
    // A second noise function displaces the input coordinates.
    // The distortion vector is created by sampling noise at three different positions.
    if (distortion > 0.0)
    {
        float3 distortionVec = float3(
            valueNoise3D(p * scale + 0.3),
            valueNoise3D(p * scale + 1.7),
            valueNoise3D(p * scale + 2.9)
        );
        // Center the distortion vector around 0 and apply the distortion amount
        p += (distortionVec - 0.5) * distortion;
    }
    
    // --- fBM ---
    float total = 0.0;
    float frequency = scale;
    float amplitude = 1.0;
    float maxAmplitude = 0.0; // Used for normalization

    // Loop through octaves
    for (int i = 0; i < (int)detail + 1; i++)
    {
        total += valueNoise3D(p * frequency) * amplitude;
        
        maxAmplitude += amplitude;
        
        // For the next octave:
        frequency *= lacunarity;  // Increase frequency
        amplitude *= roughness;   // Decrease amplitude
    }
    
    // Normalize the result to be in the [0, 1] range
    return total / maxAmplitude;
}

#endif // FBM_NOISE_CGINC