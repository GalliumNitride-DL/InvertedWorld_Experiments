Shader "Custom/InvertedWorld/SimpleDeformTwist" {
    Properties {
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,0)
        _Angle ("Angle (deg)", Float) = 45
        _WorldAxis ("World Axis", Vector) = (0,0,1,0)
        _WorldOrigin ("World Origin", Vector) = (0,0,0,0)
        _MinCoord ("Min Coord", Float) = -0.5
        _MaxCoord ("Max Coord", Float) = 0.5
        _MaxAbs ("Max Abs", Float) = 0.5
        _LowerLimit ("Lower Limit", Range(0,1)) = 0
        _UpperLimit ("Upper Limit", Range(0,1)) = 1
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        fixed4 _EmissionColor;

        float _Angle;
        float4 _WorldAxis; // xyz = axis (should be normalized)
        float4 _WorldOrigin;
        float _MinCoord;
        float _MaxCoord;
        float _MaxAbs;
        float _LowerLimit;
        float _UpperLimit;

        struct Input {
            float2 uv_MainTex;
        };

        // Rodrigues' rotation: rotate vector v around unit axis k by angle a (radians)
        float3 RotateAroundAxis(in float3 v, in float3 k, in float a)
        {
            float ca = cos(a);
            float sa = sin(a);
            return ca * v + sa * cross(k, v) + (1 - ca) * k * dot(k, v);
        }

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);

            float3 axis = normalize(_WorldAxis.xyz);
            float3 worldOrigin = _WorldOrigin.xyz;

            // world pos
            float4 worldPos4 = mul(unity_ObjectToWorld, v.vertex);
            float3 worldPos = worldPos4.xyz;
            float3 rel = worldPos - worldOrigin;

            float coord = dot(rel, axis);

            // handle span
            float span = _MaxCoord - _MinCoord;
            if (abs(_MaxAbs) < 1e-6 || span < 1e-6)
            {
                // no deformation
                return;
            }

            float s = saturate((coord - _MinCoord) / span);
            float limitDen = max(_UpperLimit - _LowerLimit, 1e-6);
            float limitFactor = saturate((s - _LowerLimit) / limitDen);

            float tSigned = coord / _MaxAbs; // -1..1
            float baseAngleDeg = _Angle * tSigned;
            float vertexAngleDeg = baseAngleDeg * limitFactor;
            float vertexAngle = radians(vertexAngleDeg);

            float3 axial = axis * coord;
            float3 radial = rel - axial;

            float3 resultRel;
            if (dot(radial, radial) > 0.0 && abs(vertexAngle) > 1e-6)
            {
                float3 rotatedRadial = RotateAroundAxis(radial, axis, vertexAngle);
                resultRel = axial + rotatedRadial;
            }
            else
            {
                resultRel = rel;
            }

            float3 newWorld = worldOrigin + resultRel;
            float4 newLocal4 = mul(unity_WorldToObject, float4(newWorld, 1.0));
            v.vertex = newLocal4;

            // rotate normal in world space by the same local rotation amount
            float3 worldNormal = normalize(mul((float3x3)unity_ObjectToWorld, v.normal));
            float3 rotatedNormal = RotateAroundAxis(worldNormal, axis, vertexAngle);
            v.normal = normalize(mul((float3x3)unity_WorldToObject, rotatedNormal));
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Alpha = c.a;
            o.Emission = _EmissionColor.rgb;
            o.Smoothness = 0.5;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
