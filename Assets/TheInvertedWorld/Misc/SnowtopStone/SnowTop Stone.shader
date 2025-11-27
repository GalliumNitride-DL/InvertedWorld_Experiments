// Upgrade NOTE: replaced 'UNITY_INSTANCE_ID' with 'UNITY_VERTEX_INPUT_INSTANCE_ID'

Shader "Custom/SnowCappedLitFixed"
{
    Properties
    {
        _StoneColor ("Stone Color", Color) = (0.5, 0.5, 0.5, 1)
        _SnowColor ("Snow Color", Color) = (1, 1, 1, 1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.0
        _Threshold ("Snow Line (Proportion)", Range(0, 1)) = 0.7
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        // Physically based Standard lighting model, and enable shadows on all light types
        #pragma surface surf Standard fullforwardshadows vertex:vert

        // Use shader model 3.0 target, to get nicer looking lighting
        #pragma target 3.0

        // Enable GPU instancing support
        #pragma multi_compile_instancing

        // Input struct for the surface shader, passed from vertex to fragment
        struct Input
        {
            UNITY_VERTEX_INPUT_INSTANCE_ID
            float3 localPos; // To receive the local vertex position
        };
        
        // These are set by the C# script
        float _MinZ;
        float _MaxZ;

        fixed4 _StoneColor;
        fixed4 _SnowColor;
        half _Glossiness;
        half _Metallic;
        half _Threshold;

        // This is the input to our vertex shader.
        // The 'appdata_full' struct includes vertex position, normal, tangents, and texture coordinates.
        // We use 'appdata_base' as we only need the vertex position.
        // Using a more specific appdata struct can be a micro-optimization.
        struct appdata
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // In the vertex shader, we pass the local vertex position to the Input struct
        // Instancing-supporting vertex function: forward local position to the surface shader
        UNITY_INSTANCING_BUFFER_START(Props)
            // put more per-instance properties here
        UNITY_INSTANCING_BUFFER_END(Props)

        void vert (inout appdata v, out Input o)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_OUTPUT(Input, o);
            UNITY_TRANSFER_INSTANCE_ID(v, o);
            // v.vertex is the position of the vertex in local object space
            o.localPos = v.vertex.xyz;
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // Calculate the height of the mesh from the bounds passed by the C# script
            float height = _MaxZ - _MinZ;
            
            // Avoid division by zero
            if (height < 0.0001) {
                height = 1.0;
            }

            // Normalize the local y-position to 01
            float normalizedY = (IN.localPos.z - _MinZ) / height;

            // Choose color based on the threshold
            fixed4 c = (normalizedY >= _Threshold) ? _SnowColor : _StoneColor;
            
            o.Albedo = c.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = c.a;
        }
        
        // --- FOG ---
        // Unity's surface shaders handle fog automatically if you add the fog pragma.
        #pragma multi_compile_fog
        ENDCG
    }
    FallBack "Diffuse"
}