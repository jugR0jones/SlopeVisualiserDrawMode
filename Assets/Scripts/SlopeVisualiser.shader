Shader "Hidden/SlopeVisualiser"
{
    Properties
    {
        _Bands ("Quantise Bands", Float) = 8
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Bands;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos    : SV_POSITION;
                float  slope  : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);

                // World-space normal
                float3 worldNormal = normalize(mul((float3x3)unity_ObjectToWorld, v.normal));

                // Slope: 0 = flat, 1 = vertical
                float slope = 1.0 - abs(worldNormal.y);

                // Quantise into bands
                if (_Bands > 1)
                    slope = floor(slope * _Bands) / (_Bands - 1.0);

                o.slope = slope;
                return o;
            }

            // Hue-based colour ramp: blue(flat) -> green -> yellow -> red(steep)
            float3 SlopeToColour(float t)
            {
                // Map t [0,1] to hue [0.66, 0.0] (blue -> red)
                float hue = (1.0 - t) * 0.66;
                // HSV to RGB (S=1, V=1)
                float3 rgb = clamp(abs(fmod(hue * 6.0 + float3(0,4,2), 6.0) - 3.0) - 1.0, 0, 1);
                return rgb;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return fixed4(SlopeToColour(i.slope), 1);
            }
            ENDCG
        }
    }

    // Terrain subshader — always invisible (keyword not needed here,
    // toggling is done by switching the replacement tag in C#)
//    SubShader { Tags { "RenderType"="Terrain" }        Pass {  ZWrite Off
//        Blend SrcAlpha OneMinusSrcAlpha
//        CGPROGRAM
//        #pragma vertex vert
//        #pragma fragment frag
//        #include "UnityCG.cginc"
//        float _Bands;
//        struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
//        struct v2f     { float4 pos : SV_POSITION; float slope : TEXCOORD0; };
//        v2f vert(appdata v)
//        {
//            v2f o;
//            o.pos = UnityObjectToClipPos(v.vertex);
//            float3 wn = normalize(mul((float3x3)unity_ObjectToWorld, v.normal));
//            float slope = 1.0 - abs(wn.y);
//            if (_Bands > 1) slope = floor(slope * _Bands) / (_Bands - 1.0);
//            o.slope = slope;
//            return o;
//        }
//        float3 SlopeToColour(float t)
//        {
//            float hue = (1.0 - t) * 0.66;
//            return clamp(abs(fmod(hue * 6.0 + float3(0,4,2), 6.0) - 3.0) - 1.0, 0, 1);
//        }
//        fixed4 frag(v2f i) : SV_Target { return fixed4(SlopeToColour(i.slope), 1); }
//        ENDCG } }

    SubShader { Tags { "RenderType"="Grass" }          Pass {  ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        float _Bands;
        struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
        struct v2f     { float4 pos : SV_POSITION; float slope : TEXCOORD0; };
        v2f vert(appdata v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            float3 wn = normalize(mul((float3x3)unity_ObjectToWorld, v.normal));
            float slope = 1.0 - abs(wn.y);
            if (_Bands > 1) slope = floor(slope * _Bands) / (_Bands - 1.0);
            o.slope = slope;
            return o;
        }
        float3 SlopeToColour(float t)
        {
            float hue = (1.0 - t) * 0.66;
            return clamp(abs(fmod(hue * 6.0 + float3(0,4,2), 6.0) - 3.0) - 1.0, 0, 1);
        }
        fixed4 frag(v2f i) : SV_Target { return fixed4(SlopeToColour(i.slope), 1); }
        ENDCG } }

    SubShader { Tags { "RenderType"="GrassBillboard" } Pass { ZWrite Off ColorMask 0 } }

    SubShader { Tags { "RenderType"="Transparent" } Pass { ZWrite Off ColorMask 0 } }
    SubShader { Tags { "RenderType"="CTI-TreeLeafLOD" } Pass { ZWrite Off ColorMask 0 } }
    SubShader { Tags { "RenderType"="CTI-Billboard" } Pass { ZWrite Off ColorMask 0 } }
    SubShader { Tags { "RenderType"="CTI-TreeBarkLOD" } Pass { ZWrite Off ColorMask 0 } }
    
    // Fallback ensures terrain and other RenderType=Opaque objects all render
    Fallback "Diffuse"
}