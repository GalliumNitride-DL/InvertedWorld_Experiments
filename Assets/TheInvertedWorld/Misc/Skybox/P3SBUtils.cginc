// Inverted World P3 Skybox Utilities CGINC

#ifndef P3SBUTILS_INCLUDED
#define P3SBUTILS_INCLUDED

#include "UnityCG.cginc"

// Convert RGB color (range [0,1]) to HSV color space (range [0,1])
fixed3 RGBToHSV(fixed3 color)
{
    float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
    float4 p = lerp(float4(color.bg, K.wz), float4(color.gb, K.xy), step(color.b, color.g));
    float4 q = lerp(float4(p.xyw, color.r), float4(color.r, p.yzx), step(p.x, color.r));

    float d = q.x - min(q.w, q.y);
    float e = 1.0e-10;
    fixed3 hsv;
    hsv.x = abs(q.z + (q.w - q.y) / (6.0 * d + e));
    hsv.y = d / (q.x + e);
    hsv.z = q.x;
    return hsv;
}

fixed3 HSVToRGB(fixed3 hsv)
{
    float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
    float3 p = abs(frac(hsv.x + K.xyz) * 6.0 - K.www);
    return hsv.z * lerp(K.xxx, saturate(p - K.xxx), hsv.y);
}

// Adjust background emission color based on brightness
inline fixed4 BackgroundEmissionColor(fixed4 color, fixed brightness)
{
    fixed3 adjustedColor = color.rgb * brightness;
    return fixed4(adjustedColor, color.a);
}

// Apply HSV transform to a color
// Input: fixed4 color (RGBA) and fixed3 (H, S, V)
// H: hue rotation offset (0 to 1)
// S: saturation multiplier (0 removes color, 1 is original color)
// V: Value shift (0 is black, 1 is original value, >1 is brighter)
fixed4 HSVTransform(fixed4 color, fixed3 hsv)
{
    // Convert RGB to HSV
    fixed3 colorHSV = RGBToHSV(color.rgb);

    // Apply transformations
    colorHSV.x = frac(colorHSV.x + hsv.x); // Wrap hue
    colorHSV.y = saturate(colorHSV.y * hsv.y); // Scale saturation
    colorHSV.z = saturate(colorHSV.z * hsv.z); // Scale value

    // Convert back to RGB
    fixed3 newRGB = HSVToRGB(colorHSV);
    return fixed4(newRGB, color.a);
}

#endif // P3SBUTILS_INCLUDED