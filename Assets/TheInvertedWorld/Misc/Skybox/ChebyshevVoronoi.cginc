// VoronoiF1Chebyshev.cginc
//
// Implements a 3D Voronoi texture similar to Blender's "F1 Chebyshev" Voronoi node.
// This function calculates the Chebyshev distance to the nearest feature point in a 3D grid.
// It supports fractal detailing for added complexity.
//
// Parameters:
// - p: float3 - The input position in 3D space (e.g., object space coordinates).
// - scale: float - The overall scale of the Voronoi cells.
// - detail: int - The number of fractal octaves to add. 0 means no detail.
// - roughness: float - Controls the influence of higher-detail octaves.
// - lacunarity: float - The frequency multiplier for each successive octave.
// - randomness: float - Controls the jittering of the Voronoi grid points. 0.0 is a perfect grid.
//
// Author: GitHub Copilot
// Date: 2025-11-03
//

#ifndef VORONOI_CHEBYSHEV_CGINC
#define VORONOI_CHEBYSHEV_CGINC

// Hash function to generate pseudo-random values from a 3D integer coordinate.
// This is used to create a random offset for each Voronoi cell's feature point.
float3 hash3(float3 p) {
    // Simple and effective hash function for procedural generation.
    p = float3(dot(p, float3(127.1, 311.7, 74.7)),
               dot(p, float3(269.5, 183.3, 246.1)),
               dot(p, float3(113.5, 271.9, 124.6)));
    return -1.0 + 2.0 * frac(sin(p) * 43758.5453123);
}

// Calculates the Chebyshev distance for a single octave of the Voronoi pattern.
float voronoi_f1_chebyshev_single(float3 p, float randomness) {
    float3 id = floor(p);      // Integer part of the position (cell ID)
    float3 local_p = frac(p);  // Fractional part of the position (position within the cell)

    float min_dist = 1.0; // Initialize with a large value

    // Check the 27 neighboring cells (3x3x3 cube) to find the closest feature point.
    for (int k = -1; k <= 1; k++) {
        for (int j = -1; j <= 1; j++) {
            for (int i = -1; i <= 1; i++) {
                // Get the neighbor cell's ID
                float3 neighbor_id = float3(i, j, k);
                
                // Calculate the position of the feature point in the neighbor cell.
                // It starts at the center (0.5) and is offset by a random amount.
                float3 point_pos = neighbor_id + 0.5 + randomness * hash3(id + neighbor_id);

                // Calculate Chebyshev distance (max of absolute differences on each axis).
                float3 diff = abs(local_p - point_pos);
                float dist = max(diff.x, max(diff.y, diff.z));
                
                // Keep the minimum distance found so far.
                min_dist = min(min_dist, dist);
            }
        }
    }
    return min_dist;
}

// Main function to generate fractal 3D F1 Chebyshev Voronoi noise.
float VoronoiF1Chebyshev(float3 p, float scale, int detail, float roughness, float lacunarity, float randomness) {
    float total_distance = 0.0;
    float frequency = scale;
    float amplitude = 1.0;
    float weight = 1.0;

    // Calculate the base Voronoi pattern (first octave).
    total_distance = voronoi_f1_chebyshev_single(p * frequency, randomness);

    // Fractal loop for detail octaves
    for (int i = 0; i < detail; i++) {
        frequency *= lacunarity;
        amplitude *= roughness;

        // The weight ensures that the base layer has full influence, and subsequent
        // layers are controlled by the roughness parameter.
        if (i == 0) {
            weight = roughness;
        } else {
            weight = weight * roughness;
        }

        // Calculate the Voronoi for the current octave and add it to the total.
        // We use a different random seed for each octave by offsetting the position.
        float dist = voronoi_f1_chebyshev_single(p * frequency + float3(i * 12.34, 0, 0), randomness);
        total_distance += weight * (dist - total_distance);
    }

    return total_distance;
}

#endif // VORONOI_CHEBYSHEV_CGINC