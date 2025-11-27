Shader "Unlit/InvertedWorld/SimpleReflectionAndBlur"
{
    Properties
    {
        _ReflectionTex ("Reflection Texture", 2D) = "white" {}
        _RefractionTex ("Refraction Texture", 2D) = "white" {}
        _ReflectionStrength ("Reflection Strength", Range(0,1)) = 0.5
        _BlurStrength ("Blur Strength", Range(0,1)) = 0.5
        _MaxBlur ("Max Blur", Range(0.01,0.5)) = 0.1
        _AlphaMapRange ("Alpha Map Range", Vector) = (0, 0.2, 0, 0)
        _AngleFactorMapRange ("Angle Factor Map Range", Vector) = (0, 0.2, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha // Alpha blending means the refraction can be seen through the reflection
        LOD 200

        CGPROGRAM
        #pragma surface surf Lambert alpha

        sampler2D _ReflectionTex;
        sampler2D _RefractionTex;
        half _ReflectionStrength;
        half _MaxBlur;
        half4 _AlphaMapRange;
        half4 _AngleFactorMapRange;

        struct Input
        {
            float2 uv_MainTex;
            float4 screenPos;
            float3 worldPos;
        };

        float GaussianWeight(float x, float sigma)
        {
            return exp(-0.5 * (x / sigma) * (x / sigma)) / (sigma * sqrt(6.28318530718));
        }

        float MapRangeClamped(float value, float inMin, float inMax, float outMin, float outMax)
        {
            float t = saturate((value - inMin) / (inMax - inMin));
            return lerp(outMin, outMax, t);
        }

        float MapRangeSmoothStep(float value, float inMin, float inMax, float outMin, float outMax)
        {
            float t = saturate((value - inMin) / (inMax - inMin));
            t = t * t * (3.0 - 2.0 * t); // SmoothStep
            return lerp(outMin, outMax, t);
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            // Reflection
            float2 screenUV = float2(IN.screenPos.x / IN.screenPos.w, IN.screenPos.y / IN.screenPos.w);

            //test
            // o.Albedo = float3(screenUV, 0);
            // o.Alpha = 1.0;
            // return;

            fixed4 reflection = tex2D(_ReflectionTex, screenUV);

            // Refraction with Gaussian blur
            float3 depthVec = IN.worldPos - _WorldSpaceCameraPos;
            float3 cameraDir = normalize(-depthVec);
            // float angleFactor = saturate(dot(cameraDir, float3(0, 1, 0))); // Angle with horizontal plane
            // angleFactor = MapRangeClamped(angleFactor, _AngleFactorMapRange.x, _AngleFactorMapRange.y, _AngleFactorMapRange.z, _AngleFactorMapRange.w);

            // another impl of angleFactor - take actual depth, log 10, subtract 2.5, reverse map to 0-1, clamp
            float sqrDepthMag = dot(depthVec, depthVec);
            float angleFactor = 0.5 * log10(sqrDepthMag) - 2.5;
            float alphaFactor = MapRangeSmoothStep(angleFactor, _AlphaMapRange.x, _AlphaMapRange.y, _AlphaMapRange.z, _AlphaMapRange.w);

            float blurAmount = lerp(0.001, _MaxBlur, alphaFactor); // square for stronger effect

            // if (blurAmount < 0.001) // don't do this in practice, branching is bad
            // {
            //     o.Albedo = lerp(tex2D(_RefractionTex, screenUV).rgb, reflection.rgb, _ReflectionStrength);
            //     o.Alpha = alphaFactor;
            //     return;
            // }

            fixed4 refraction = 0;
            float weightSum = 0;
            for (int x = -3; x <= 3; x++)
            {
                for (int y = -3; y <= 3; y++)
                {
                    float2 offset = float2(x, y) * blurAmount;
                    float weight = GaussianWeight(length(offset), blurAmount);
                    refraction += tex2D(_RefractionTex, screenUV + offset) * weight;
                    weightSum += weight;
                }
            }
            refraction /= weightSum;

            o.Albedo = lerp(refraction.rgb, reflection.rgb, _ReflectionStrength);
            o.Alpha = alphaFactor;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
