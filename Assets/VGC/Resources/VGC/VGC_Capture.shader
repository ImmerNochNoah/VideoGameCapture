// Draws the capture feed. Opaque (no blending: the video always covers its rect), and the
// range conversion / picture adjustments are compiled as keywords so the default path is a
// plain texture fetch. Also used by Graphics.Blit for screenshots, so it ignores vertex color.
Shader "VGC/Capture"
{
    Properties
    {
        [PerRendererData] _MainTex ("Video", 2D) = "black" {}
        _Brightness ("Brightness", Range(-1, 1)) = 0
        _Contrast ("Contrast", Range(0, 2)) = 1
        _Saturation ("Saturation", Range(0, 2)) = 1
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local __ VGC_RANGE_EXPAND VGC_RANGE_COMPRESS
            #pragma multi_compile_local __ VGC_ADJUST
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            half _Brightness;
            half _Contrast;
            half _Saturation;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 c = tex2D(_MainTex, i.uv).rgb;

            #if defined(VGC_RANGE_EXPAND)
                // Limited (16-235) -> full (0-255)
                c = (c - 16.0 / 255.0) * (255.0 / 219.0);
            #elif defined(VGC_RANGE_COMPRESS)
                // Full -> limited
                c = c * (219.0 / 255.0) + 16.0 / 255.0;
            #endif

            #if defined(VGC_ADJUST)
                c += _Brightness;
                c = (c - 0.5) * _Contrast + 0.5;
                half luma = dot(c, half3(0.2126, 0.7152, 0.0722));
                c = lerp(luma.xxx, c, _Saturation);
            #endif

                return half4(saturate(c), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
