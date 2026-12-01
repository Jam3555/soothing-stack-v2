// Original additive glow for the sacred geometry VFX. HDR colour in, bloom does the rest.
Shader "SoothingStack/GlowAdditive"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Pattern (R = line coverage)", 2D) = "white" {}
        _HaloTex ("Soft halo (R = blurred lines)", 2D) = "black" {}
        _Halo ("Halo strength", Range(0, 3)) = 0.9
        _WhiteHot ("White-hot centre of the lines", Range(0, 1)) = 0.55
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_HaloTex);
            SAMPLER(sampler_HaloTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _MainTex_ST;
                half _Halo, _WhiteHot;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.color = i.color;
                o.uv = i.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 c = i.color * _Color;
                // The whole pattern is one texture on one quad, so crossing lines never double up into seams.
                half core = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r;
                half halo = SAMPLE_TEXTURE2D(_HaloTex, sampler_HaloTex, i.uv).r;
                // Soft light spilling round the lines (a pre-blurred copy), so the edges melt instead of cutting.
                half3 rgb = c.rgb * (core + halo * _Halo);
                // The middle of each line burns toward white, like light rather than ink.
                half peak = max(c.r, max(c.g, c.b));
                rgb = lerp(rgb, peak.xxx * core, core * core * _WhiteHot);
                // Additive and premultiplied: alpha fades the light out.
                return half4(rgb * c.a, 0);
            }
            ENDHLSL
        }
    }
}
