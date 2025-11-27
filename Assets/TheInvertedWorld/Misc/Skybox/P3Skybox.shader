// Based on unity's panoramic skybox shader, modified to handle the rendering of the game level 'inverted world'.

Shader "Unlit/InvertedWorld/P3Skybox"
{
    Properties
    {
        _Tint ("Tint Color", Color) = (.5, .5, .5, .5)
        [Gamma] _Exposure ("Exposure", Range(0, 8)) = 1.0
        _Rotation ("Rotation", Range(0, 360)) = 0
        [NoScaleOffset] _MainTex ("Spherical  (HDR)", 2D) = "grey" {}

        _SkyBrightness ("Sky Brightness", float) = 1.0
        _FrameColor ("Frame Color", Color) = (1, 1, 1, 1)
        _FrameEmission ("Frame Emission", float) = 1.0
        _VoronoiTexZ ("VoronoiTexZ", float) = 1.0
        _GradientZ ("GradientZ", float) = 1.0

        // render stars on top of skybox, red channel is star filter, green channel is star trails
        _StarFilterTex ("Star Filter Texture", 2D) = "white" {}
        _StarColor ("Star Color", Color) = (1, 1, 1, 1)
        _StarTrailColor ("Star Trail Color", Color) = (1, 1, 1, 1)
        _StarTrailIntensity ("Star Trail Intensity", float) = 1.0
        _StarPlaneScale("Star Plane Scale", float) = 1.0 // suppose stars are rendered on a VERTICAL plane at this distance
        _StarPlaneRotationOffset("Star Plane Rotation Offset", float) = 0.0 // in degrees
        _StarRotation("Star Rotation", float) = 0.0 // in degrees
        _StarHorizonBlendFactor("Star Horizon Blend Factor", Range(0,1)) = 0.1 // how much to fade out stars near horizon
    }
    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Background" "PreviewType"="Skybox" }
        Cull Off  // Disable backface culling
        ZWrite Off  // Disable depth writing

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "P3SBUtils.cginc"
            #include "InvWorldCircleMask.cginc"

            sampler2D _MainTex;
            half4 _Tint;
            half _Exposure;
            float _Rotation;

            // More properties
            half _SkyBrightness;
            half4 _FrameColor;
            half _FrameEmission;
            float _VoronoiTexZ;
            float _GradientZ;

            // star
            sampler2D _StarFilterTex;
            half4 _StarColor;
            half4 _StarTrailColor;
            half _StarTrailIntensity;
            half _StarRotation;
            half _StarPlaneScale;
            half _StarPlaneRotationOffset;
            half _StarHorizonBlendFactor;

            inline float3 RotateAroundY(float3 dir, float degrees)
            {
                float rad = radians(degrees);
                float sinA, cosA;
                sincos(rad, sinA, cosA); // compute sine and cosine at the same time
                float2x2 mat = float2x2(cosA, -sinA, sinA, cosA); // 2D rotation matrix
                return float3(mul(mat, dir.xz), dir.y).xzy;
            }

            inline float3 RotateAroundAxis(float3 dir, float3 axis, float degrees)
            {
                float rad = radians(degrees);
                float sinA, cosA;
                sincos(rad, sinA, cosA);
                return dir * cosA + cross(axis, dir) * sinA + axis * dot(axis, dir) * (1 - cosA); // Rodrigues' rotation formula
            }

            inline float2 ToRadicalCoords(float3 dir)
            {
                float3 normalized = normalize(dir);
                float latitude = acos(normalized.y);
                float longitude = atan2(normalized.z, normalized.x);
                float2 spherical = float2(longitude, latitude) * float2(0.5 / UNITY_PI, 1.0 / UNITY_PI);
                return float2(spherical.x + 0.5, spherical.y - 1.0);
            }

            inline float2 ToStarTextureCoords(float3 dir)
            {
                // Star-plane is a vertical plane facing the camera.
                float3 normalized = normalize(dir);

                float3 rot = RotateAroundY(normalized, _StarPlaneRotationOffset);

                // Rotate around world Z (roll) to give star-field rotation in-plane.
                // `RotateAroundZ` is provided in `InvWorldCircleMask.cginc` and performs a 2D rotation on XY.
                rot = RotateAroundZ(rot, _StarRotation);

                // shift to bottom-left origin and scale, and clamp 01
                float2 uv = rot.xy * 0.5 / _StarPlaneScale + 0.5;
                // mirror the sample
                //uv.y = -uv.y + 1.0;
                return saturate(uv);
            }

            struct appdata_t
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID // Required for GPU instancing
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 texcoord : TEXCOORD0; // TEXCOORD0 is used for texture coordinates
                // maybe add side-by-side 3d layout here later
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 rotated = RotateAroundY(v.vertex, _Rotation);
                o.vertex = UnityObjectToClipPos(rotated); // Transform to clip space, which is what SV_POSITION expects
                o.texcoord = v.vertex.xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 tc = ToRadicalCoords(i.texcoord); // texture coordinates
                if (tc.x > 1.0)
                    return half4(0, 0, 0, 1); // discard pixels outside the texture range
                tc.x = fmod(tc.x, 1.0); // wrap around horizontally

                half4 texColor = tex2D(_MainTex, tc);
                texColor = texColor * _Tint * _Exposure * unity_ColorSpaceDouble;
                texColor.a = 1.0;

                float3 hsvDelta = float3(0.039, 0.54, 1.3); // hue, saturation, value adjustments
                half4 innerColor = BackgroundEmissionColor(HSVTransform(texColor, hsvDelta), 2.0); // see P3SBUtils.cginc for HSVTransform

                half4 frameColor = BackgroundEmissionColor(_FrameColor, _FrameEmission); // background emission color function simply scales by brightness, but is written for readability, LOL

                half4 outerColor = BackgroundEmissionColor(texColor, _SkyBrightness);

                float2 maskValues = GetInvWorldCircleMask(_VoronoiTexZ, _GradientZ, i.texcoord);

                half4 mix1 = lerp(innerColor, frameColor, maskValues.x);
                half4 mix2 = lerp(mix1, outerColor, maskValues.y); // mix2 is final skybox color before stars

                // mirror stars on lower hemisphere
                float2 starTC;
                if (i.texcoord.y < 0)
                {
                    float3 mirroredDir = float3(i.texcoord.x, -i.texcoord.y, i.texcoord.z);
                    starTC = ToStarTextureCoords(mirroredDir);
                }
                else starTC = ToStarTextureCoords(i.texcoord);

                half4 starSample = tex2D(_StarFilterTex, starTC);
                half4 starColor = starSample.r * _StarColor + starSample.g * _StarTrailIntensity * _StarTrailColor;

                // horizon fade
                float distanceFromHorizon = abs(i.texcoord.y);
                float horizonFade = saturate(distanceFromHorizon * distanceFromHorizon / _StarHorizonBlendFactor);
                starColor.rgb *= horizonFade;


                mix2.rgb += starColor.rgb; // add star color and clamp later
                mix2.rgb = saturate(mix2.rgb);
                
                return mix2;
            }

            ENDCG
        }
    }

    FallBack "Skybox/Panoramic"
}
