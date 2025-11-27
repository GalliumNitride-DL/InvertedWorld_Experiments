// CityRoad shader. Apart from a basic lit shader, it creates a band along the X axis to simulate road markings.
Shader "Custom/InvertedWorld/CityRoad"
{
    Properties
    {
        _Color ("Color", Color) = (0, 0, 0, 1) // Road base color
        _RoadMarkColor ("Road Mark Color", Color) = (1,1,0,1) // Road marking color
        _RoadWidth ("Road Width", Range(0, 1)) = 0.01 // Width of the road markings as a proportion of the texture height
        _SegmentLength ("Segment Length", Range(0.01, 1)) = 0.1 // Length of each dash + gap as a proportion of the texture width
        _DashLength ("Dash Length", Range(0.01, 1)) = 0.05 // Length of each dash as a proportion of the texture width

        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.0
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

        sampler2D _MainTex;

        struct Input
        {
            float2 uv_MainTex;
        };

        half _Glossiness;
        half _Metallic;
        fixed4 _Color;
        fixed4 _RoadMarkColor;
        half _RoadWidth;
        float _SegmentLength;
        float _DashLength;

        // Add instancing support for this shader. You need to check 'Enable Instancing' on materials that use the shader.
        // See https://docs.unity3d.com/Manual/GPUInstancing.html for more information about instancing.
        // #pragma instancing_options assumeuniformscaling
        UNITY_INSTANCING_BUFFER_START(Props)
            // put more per-instance properties here
        UNITY_INSTANCING_BUFFER_END(Props)

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // Create road markings based on uv coordinates
            float halfRoadWidth = _RoadWidth * 0.5;
            float roadMarkStartY = 0.5 - halfRoadWidth;
            float roadMarkEndY = 0.5 + halfRoadWidth;
            fixed4 finalColor = _Color;
            if (IN.uv_MainTex.y > roadMarkStartY && IN.uv_MainTex.y < roadMarkEndY) // within road marking range
            {
                // check if within the dashed line segments, which uses the function frac to create repeating pattern
                float segmentLength = _SegmentLength;
                float dashLength = _DashLength;
                if (frac(IN.uv_MainTex.x / segmentLength) < (dashLength / segmentLength))
                {
                    finalColor = _RoadMarkColor; // set to road marking color
                }
            }



            // Albedo comes from a texture tinted by color
            fixed4 c = tex2D (_MainTex, IN.uv_MainTex) * finalColor;
            o.Albedo = c.rgb;
            // Metallic and smoothness come from slider variables
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
