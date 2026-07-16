Shader "Hidden/SlopeVisualiserTerrain"
{
    Properties { _Bands ("Bands", Float) = 8 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "TerrainCompatible"="true" }
        CGPROGRAM
        #pragma surface surf Unlit vertex:vert fullforwardshadows
        #pragma target 3.0

        float _Bands;

        struct Input { float slope : TEXCOORD5; };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 wn = normalize(mul((float3x3)unity_ObjectToWorld, v.normal));
            float slope = 1.0 - abs(wn.y);
            if (_Bands > 1)
            {
                slope = floor(slope * _Bands) / (_Bands - 1.0);
            }
            o.slope = slope;
        }

        float3 slope_to_colour(float t)
        {
            float hue = (1.0 - t) * 0.66;
            return clamp(abs(fmod(hue * 6.0 + float3(0,4,2), 6.0) - 3.0) - 1.0, 0, 1);
        }

        half4 LightingUnlit(SurfaceOutput s, half3 lightDir, half atten) { return half4(s.Albedo, 1); }

        void surf(Input IN, inout SurfaceOutput o)
        {
            o.Albedo = slope_to_colour(IN.slope);
        }
        ENDCG
    }
}