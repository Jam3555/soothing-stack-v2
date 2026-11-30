// Original soft, translucent "gel" look for the bricks and the core. Cheap enough for mobile:
// one pass, wrapped main-light lighting, a light-through glow from behind, a fresnel rim that
// thickens toward the edges like jelly, a faint inner cloudiness, and scene fog.
Shader "SoothingStack/Gel"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _BaseMap ("Inner cloudiness (greyscale)", 2D) = "white" {}
        _Cloud ("Cloudiness", Range(0, 1)) = 0.22
        _Opacity ("Opacity at the centre", Range(0, 1)) = 0.55
        _EdgeOpacity ("Opacity at the edges", Range(0, 1)) = 0.92
        _RimPower ("Rim tightness", Range(0.5, 8)) = 2.2
        _RimStrength ("Rim brightness", Range(0, 3)) = 0.7
        _Glow ("Inner glow", Range(0, 4)) = 0.25
        _Transmission ("Light through", Range(0, 2)) = 0.45
        // Set by GelMaterial: translucent (SrcAlpha / OneMinusSrcAlpha) or opaque (One / Zero).
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst blend", Float) = 10
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Gel"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            // Depth on, so each brick shows only its near faces (no muddle of its own back faces).
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                half _Cloud, _Opacity, _EdgeOpacity, _RimPower, _RimStrength, _Glow, _Transmission;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light light = GetMainLight();
                half3 l = light.direction;

                // Soft, wrapped light: no hard dark side.
                half wrap = saturate(dot(n, l) * 0.5h + 0.5h);
                half3 lit = _BaseColor.rgb * (light.color * (0.35h + 0.65h * wrap) + SampleSH(n) * 0.6h);

                // Light passing through the gel toward the viewer.
                half through = pow(saturate(dot(v, -l)), 3.0h) * _Transmission;
                lit += _BaseColor.rgb * light.color * through;

                // Faint inner cloudiness, so it reads as a substance rather than flat plastic.
                half cloud = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).r;
                lit *= lerp(1.0h, 0.75h + 0.5h * cloud, _Cloud);

                // Fresnel: edges glow and thicken, like light caught in jelly.
                half fres = pow(1.0h - saturate(dot(n, v)), _RimPower);
                lit += lerp(_BaseColor.rgb, 1.0h, 0.5h) * fres * _RimStrength;
                lit += _BaseColor.rgb * _Glow;

                half alpha = lerp(_Opacity, _EdgeOpacity, fres) * _BaseColor.a;
                lit = MixFog(lit, i.fog);
                return half4(lit, alpha);
            }
            ENDHLSL
        }

        // Depth for the opaque bricks (used by URP's depth prepass when it runs).
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                half _Cloud, _Opacity, _EdgeOpacity, _RimPower, _RimStrength, _Glow, _Transmission;
            CBUFFER_END

            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
