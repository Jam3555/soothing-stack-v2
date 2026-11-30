// Original soft gradient sky for Soothing Stack: three-colour vertical gradient, a sun glow,
// slow drifting haze bands, and a little dither so the gradient never bands.
Shader "SoothingStack/GradientSky"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.6, 0.64, 0.86, 1)
        _HorizonColor ("Horizon", Color) = (0.98, 0.83, 0.76, 1)
        _BottomColor ("Bottom", Color) = (0.62, 0.5, 0.62, 1)
        _SunDirection ("Sun Direction", Vector) = (-0.45, 0.2, 0.87, 0)
        _SunColor ("Sun Color", Color) = (0.65, 0.58, 0.52, 1)
        _HazeStrength ("Haze Bands", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                float4 _SunDirection;
                half4 _SunColor;
                half _HazeStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;

                // Soft gradient: horizon to top above, horizon to bottom below.
                half3 up = lerp(_HorizonColor.rgb, _TopColor.rgb, smoothstep(0.0, 0.75, y));
                half3 down = lerp(_HorizonColor.rgb, _BottomColor.rgb, smoothstep(0.0, 0.6, -y));
                half3 col = y >= 0 ? up : down;

                // Gentle haze bands drifting slowly around the horizon.
                // atan2(0, 0) is undefined (NaN on some GPUs) straight up or down; bloom would spread a NaN pixel over the screen.
                float az = (abs(d.x) + abs(d.z)) > 1e-4 ? atan2(d.z, d.x) : 0.0;
                float band = sin(y * 22.0 + _Time.y * 0.05) * sin(az * 3.0 + _Time.y * 0.02);
                float nearHorizon = 1.0 - smoothstep(0.0, 0.45, abs(y));
                col = lerp(col, _HorizonColor.rgb * 1.06, saturate(band * 0.5 + 0.5) * nearHorizon * _HazeStrength * 0.35);

                // Sun glow: a wide soft halo and a gentle core.
                float sun = saturate(dot(d, normalize(_SunDirection.xyz)));
                col += _SunColor.rgb * (pow(sun, 8.0) * 0.35 + pow(sun, 64.0) * 0.6);

                // Dither to hide gradient banding.
                float n = frac(sin(dot(i.positionCS.xy, float2(12.9898, 78.233))) * 43758.5453);
                col += (n - 0.5) / 255.0;
                return half4(max(col, 0), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
