Shader "Unlit/PathLineUnlit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Roughness ("Roughness", Range(0, 1)) = 0.5
        _Metallic ("Metallic", Range(0, 1)) = 0.0
        [HDR]_EmissionColor ("Emission Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            ZWrite On
            ZTest LEqual
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma target 4.5
            #pragma instancing_options procedural:setupInstanceData

            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            #ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
                StructuredBuffer<float4x4> instanceMatricesBuffer;
            #endif

            void setupInstanceData()
            {
                
            }

            inline float3x3 GetNormalMatrix(float4x4 m)
            {
                // should be transpose of inverse, but there is no inverse in GLSL
                // so we take first three columns and normalize them
                float3x3 normalMatrix;
                normalMatrix[0] = normalize(m[0].xyz);
                normalMatrix[1] = normalize(m[1].xyz);
                normalMatrix[2] = normalize(m[2].xyz);
                return normalMatrix;
            }

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                UNITY_FOG_COORDS(3)
                SHADOW_COORDS(4)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            fixed4 _Color;
            float _Roughness;
            float _Metallic;
            fixed4 _EmissionColor;
            float4 _MainTex_ST;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);

                #ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
                    float4x4 instanceMatrix = instanceMatricesBuffer[unity_InstanceID];
                    o.vertex = mul(UNITY_MATRIX_VP, mul(instanceMatrix, v.vertex));
                    o.worldNormal = normalize(mul(GetNormalMatrix(instanceMatrix), v.normal));
                    o.worldPos = mul(instanceMatrix, v.vertex).xyz;
                #else
                    o.vertex = UnityObjectToClipPos(v.vertex);
                    o.worldNormal = UnityObjectToWorldNormal(v.normal);
                    o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                #endif

                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                //TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                fixed4 col = _Color;

                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float3 halfDir = normalize(lightDir + viewDir);

                float NdotL = max(0, dot(i.worldNormal, lightDir));
                float NdotV = max(0, dot(i.worldNormal, viewDir));
                float NdotH = max(0, dot(i.worldNormal, halfDir));
                float LdotH = max(0, dot(lightDir, halfDir));

                // Fresnel (Schlick's approximation)
                float3 F0 = lerp(float3(0.04, 0.04, 0.04), float3(1.0, 1.0, 1.0), _Metallic);
                float3 F = F0 + (1.0 - F0) * pow(1.0 - LdotH, 5.0);

                // Geometry (Smith's method)
                float k = (_Roughness + 1) * (_Roughness + 1) / 8.0;
                float G = NdotL * NdotV / (NdotL * (1.0 - k) + k) / (NdotV * (1.0 - k) + k);

                // Distribution (GGX)
                float alpha = _Roughness * _Roughness;
                float D = alpha * alpha / (3.14159 * pow(NdotH * NdotH * (alpha * alpha - 1.0) + 1.0, 2.0));

                // Specular term
                float3 specular = F * G * D / (4.0 * NdotL * NdotV + 0.001);

                // Diffuse term (Lambertian)
                float3 diffuse = (1.0 - F) * (1.0 - _Metallic) * UNITY_LIGHTMODEL_AMBIENT.xyz;

                col.rgb *= NdotL * (_LightColor0.rgb * (diffuse + specular));
                col.rgb += _EmissionColor.rgb;

                // Apply fog
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}
