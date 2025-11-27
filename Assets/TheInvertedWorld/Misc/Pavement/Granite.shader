Shader "Custom/Granite"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _SegmentDashColor ("Segment Dash Color", Color) = (0.5,0.5,0.5,1)
        _SegmentLength ("Segment Length", float) = 0.1
        _SegmentDash ("Segment Dash", float) = 0.02
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.0

        _SegmentDashSmoothness ("Segment Dash Smoothness", Range(0,1)) = 0.5
        _BumpScale ("Bump Scale", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        // Physically based Standard lighting model, and enable shadows on all light types
        #pragma surface surf Standard fullforwardshadows

        // Use shader model 3.0 target, to get nicer looking lighting
        #pragma target 3.0

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal; INTERNAL_DATA
        };

        half _Glossiness;
        half _Metallic;
        fixed4 _Color;
        float _SegmentLength;
        float _SegmentDash;
        fixed4 _SegmentDashColor;
        half _SegmentDashSmoothness;
        float _BumpScale;

        // Add instancing support for this shader. You need to check 'Enable Instancing' on materials that use the shader.
        // See https://docs.unity3d.com/Manual/GPUInstancing.html for more information about instancing.
        // #pragma instancing_options assumeuniformscaling
        UNITY_INSTANCING_BUFFER_START(Props)
            // put more per-instance properties here
        UNITY_INSTANCING_BUFFER_END(Props)

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // Albedo comes from a texture tinted by color
            fixed4 c = _Color;
            // Create segment breaks along worldpos x + y
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = c.a;
            if (frac((IN.worldPos.x + IN.worldPos.z) / _SegmentLength) < (_SegmentDash / _SegmentLength))
            {
                c = _SegmentDashColor;
                o.Smoothness = _SegmentDashSmoothness;
                // create a sunken effect along the segment edges, based on distance to edge, along the perpendicular direction to the segment

                float segmentPos = frac((IN.worldPos.x + IN.worldPos.z) / _SegmentLength);
                // signed distance, positive if near left edge, negative if near right edge
                float signedDistanceToEdge = segmentPos - (_SegmentDash / _SegmentLength) * 0.5;
                float3 fwdVec = float3(1,0,1); // forward direction along segment, the direction of normal shift
                
                float3 offsetNormal = IN.worldNormal + fwdVec * signedDistanceToEdge * _BumpScale;
                o.Normal = normalize(offsetNormal);
            }

            o.Albedo = c.rgb;
            // Metallic and smoothness come from slider variables
        }
        ENDCG
    }
    FallBack "Diffuse"
}
