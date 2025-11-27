Shader "Custom/InvertedWorld/Crack"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _TopEmissionFactor ("Top Color", float) = 10.0 // coefficient for pixels above a certain vertical threshold
        [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,1)
        _YThreshold ("Y Threshold", float) = 0.0 // world Y position threshold for top color
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha One // Additive
        Cull Off
        LOD 200

        CGPROGRAM
        // Physically based Standard lighting model, and enable shadows on all light types
        #pragma surface surf Standard fullforwardshadows

        // Use shader model 3.0 target, to get nicer looking lighting
        #pragma target 3.0

        struct Input
        {
            float3 worldPos;
        };

        half _Glossiness;
        half _Metallic;
        fixed4 _Color;
        float _TopEmissionFactor;
        float _YThreshold;
        fixed4 _EmissionColor;

        // Add instancing support for this shader. You need to check 'Enable Instancing' on materials that use the shader.
        // See https://docs.unity3d.com/Manual/GPUInstancing.html for more information about instancing.
        // #pragma instancing_options assumeuniformscaling
        UNITY_INSTANCING_BUFFER_START(Props)
            // put more per-instance properties here
        UNITY_INSTANCING_BUFFER_END(Props)

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = _Color;

            o.Albedo = c.rgb;
            // Metallic and smoothness come from slider variables
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Emission = _EmissionColor.rgb * (IN.worldPos.y > _YThreshold ? _TopEmissionFactor : 1.0);
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
