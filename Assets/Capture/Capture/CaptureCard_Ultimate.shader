Shader "UI/CaptureCard_Ultimate"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        
        // --- Color Correction Properties ---
        _RangeMode ("Range Mode (0=None, 1=LimToFull, 2=FullToLim)", Float) = 0
        _Brightness ("Brightness", Range(-1, 1)) = 0.0
        _Contrast ("Contrast", Range(0, 2)) = 1.0
        _Saturation ("Saturation", Range(0, 2)) = 1.0

        // --- CRT Properties ---
        [Toggle(CRT_EFFECT_ON)] _CrtEnabled ("Enable CRT Effect", Float) = 0
        _CrtIntensity ("CRT Intensity", Range(0, 1)) = 1.0
        _ScanlineDensity ("Scanline Density", Float) = 800.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            // Aktiviert verschiedene Shader-Varianten, damit wir den Code bei Bedarf 
            // effizient an- und abschalten können (ausgelöst durch das C# Script).
            #pragma multi_compile _ CRT_EFFECT_ON

            struct appdata_t {
                float4 vertex   : POSITION;
                float2 texcoord : TEXCOORD0;
                float4 color    : COLOR;
            };

            struct v2f {
                float4 vertex   : SV_POSITION;
                float2 texcoord : TEXCOORD0;
                fixed4 color    : COLOR;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            
            float _RangeMode;
            float _Brightness;
            float _Contrast;
            float _Saturation;

            float _CrtIntensity;
            float _ScanlineDensity;

            v2f vert(appdata_t v) {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target {
                float2 uv = IN.texcoord;
                fixed4 col = fixed4(0,0,0,0);

                #if CRT_EFFECT_ON
                    // ----------------------------------------------------
                    // 1. MATTIAS CRT: Bilschirmkrümmung (Curvature)
                    // ----------------------------------------------------
                    float2 curvedUV = (uv - 0.5) * 2.0;
                    curvedUV *= 1.1; // Skalierung, um schwarze Ränder etwas abzumildern
                    curvedUV.x *= 1.0 + pow((abs(curvedUV.y) / 5.0), 2.0);
                    curvedUV.y *= 1.0 + pow((abs(curvedUV.x) / 4.0), 2.0);
                    curvedUV = (curvedUV / 2.0) + 0.5;
                    curvedUV = curvedUV * 0.92 + 0.04;

                    // Mischen zwischen normalen UVs und gekrümmten UVs je nach Intensität
                    uv = lerp(uv, curvedUV, _CrtIntensity);

                    // Wenn wir durch die Krümmung über den Rand hinausschauen -> Schwarz machen
                    if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) {
                        return fixed4(0, 0, 0, 1);
                    }

                    // ----------------------------------------------------
                    // 2. MATTIAS CRT: Chromatische Aberration (RGB-Split)
                    // ----------------------------------------------------
                    float offset = 0.003 * _CrtIntensity;
                    // Wir samplen die Textur 3 mal an leicht versetzten Positionen
                    col.r = tex2D(_MainTex, uv + float2(offset, 0.001 * _CrtIntensity)).r;
                    col.g = tex2D(_MainTex, uv + float2(0.000, -0.002 * _CrtIntensity)).g;
                    col.b = tex2D(_MainTex, uv + float2(-offset, 0.000)).b;
                    col.a = tex2D(_MainTex, uv).a;
                #else
                    // Wenn der CRT Effekt AUS ist, samplen wir ganz normal 1 mal
                    col = tex2D(_MainTex, uv);
                #endif

                // Vertex Colors (UI Tint) anwenden
                col *= IN.color;
                
                // ----------------------------------------------------
                // 3. BESTEHENDE FARBKORREKTUR (Color Grading)
                // ----------------------------------------------------
                // Color Range Fix (Limited <-> Full)
                if (_RangeMode > 0.5 && _RangeMode < 1.5) {
                    col.rgb = (col.rgb - (16.0/255.0)) * (255.0/(235.0-16.0));
                }
                else if (_RangeMode > 1.5) {
                    col.rgb = col.rgb * (219.0/255.0) + (16.0/255.0);
                }

                // Brightness
                col.rgb += _Brightness;

                // Contrast
                col.rgb = (col.rgb - 0.5f) * _Contrast + 0.5f;

                // Saturation
                float luminance = dot(col.rgb, float3(0.2126, 0.7152, 0.0722));
                col.rgb = lerp(float3(luminance, luminance, luminance), col.rgb, _Saturation);

                // ----------------------------------------------------
                // 4. MATTIAS CRT: Scanlines & Vignette (Overlay)
                // ----------------------------------------------------
                #if CRT_EFFECT_ON
                    // Vignette (Verdunkelung der Ecken)
                    float vignette = uv.x * uv.y * (1.0 - uv.x) * (1.0 - uv.y);
                    vignette = saturate(pow(16.0 * vignette, 0.25));
                    col.rgb *= lerp(1.0, vignette, _CrtIntensity);

                    // Scanlines (Horizontale Linien)
                    float scanlines = sin(uv.y * _ScanlineDensity * 3.14159);
                    float scanlineEffect = 0.9 + 0.1 * scanlines; 
                    col.rgb *= lerp(1.0, scanlineEffect, _CrtIntensity);
                #endif

                // Sicherheitshalber Werte begrenzen (0 bis 1)
                col.rgb = saturate(col.rgb);
                return col;
            }
            ENDCG
        }
    }
}