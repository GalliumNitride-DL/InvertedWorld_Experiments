Shader "Hidden/InvWorldGlitch"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _GlitchTexA ("Glitch Texture A", 2D) = "white" {}
        _GlitchTexB ("Glitch Texture B", 2D) = "white" {}
    }
    SubShader
    {
        // No culling or depth
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            sampler2D _MainTex;
            float _propertyX; // property named 'x' set from script
            float _propertyY; // property named 'y' set from script
            //float propertyZ; // property named 'z' set from script

            sampler2D _GlitchTexA;
            sampler2D _GlitchTexB;

            inline float MapRangeUnclamped(float value, float inMin, float inMax, float outMin, float outMax)
            {
                return outMin + (value - inMin) * (outMax - outMin) / (inMax - inMin);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 distortUV = i.uv; // placeholder, to be distorted later
                half glitchA = tex2D(_GlitchTexA, i.uv).r;
                float2 glitchOffset = float2(5.2, _propertyY);
                float2 offsetGlitchUV = frac(i.uv + glitchOffset);

                half offsetGlitchA = tex2D(_GlitchTexA, float2(0.0, offsetGlitchUV.y)).r;
                offsetGlitchA = _propertyX * MapRangeUnclamped(offsetGlitchA, 0.0, 1.0, -0.1, 0.1);
                distortUV.x = saturate(distortUV.x + offsetGlitchA);

                fixed exclFactor = saturate(MapRangeUnclamped(glitchA, _propertyX + 0.01, 0.0, 0.0, 1.0));
                //exclFactor = step(exclFactor, 0.5); // threshold to binary 0 or 1

                fixed4 glitchB = tex2D(_GlitchTexB, offsetGlitchUV);
                fixed4 col = tex2D(_MainTex, distortUV);

                // exclusion effect between col and glitchB based on exclFactor
                 col = col + glitchB * exclFactor - 2.0 * col * glitchB * exclFactor;
                //col = lerp(col, glitchB, exclFactor);

                return fixed4(col.rgb, 1.0);
            }
            ENDCG
        }
    }
}
