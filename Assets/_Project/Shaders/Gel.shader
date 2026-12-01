// Original soft "gel" look for the bricks and the core. Cheap enough for mobile: wrapped main-light lighting,
// a light-through glow, a fresnel rim, a faint inner cloudiness and fog. Depth is added gently so the clean,
// dreamy look survives: shadows are soft, partial and tinted (never black), ambient occlusion is a light touch
// (screen-space where the renderer has it, plus a cheap contact shade at the base of each brick), and the
// rock texture adds only a whisper of surface relief.
Shader "SoothingStack/Gel"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _BaseMap ("Inner cloudiness (greyscale)", 2D) = "white" {}
        _Cloud ("Cloudiness", Range(0, 1)) = 0.22
        [Normal] _BumpMap ("Surface relief", 2D) = "bump" {}
        _BumpScale ("Relief strength", Range(0, 1)) = 0
        _Opacity ("Opacity at the centre", Range(0, 1)) = 0.55
        _EdgeOpacity ("Opacity at the edges", Range(0, 1)) = 0.92
        _RimPower ("Rim tightness", Range(0.5, 8)) = 2.2
        _RimStrength ("Rim brightness", Range(0, 3)) = 0.7
        _Glow ("Inner glow", Range(0, 4)) = 0.25
        _Transmission ("Light through", Range(0, 2)) = 0.45
        _ShadowStrength ("Shadow strength", Range(0, 1)) = 0.45
        _ShadowTint ("Shadow tint", Color) = (0.72, 0.68, 0.9, 1)
        _AOStrength ("Ambient occlusion strength", Range(0, 1)) = 0.6
        _ContactAO ("Contact shade at the base of a brick", Range(0, 0.5)) = 0
        // Set by GelMaterial: translucent (SrcAlpha / OneMinusSrcAlpha) or opaque (One / Zero).
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst blend", Float) = 10
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        float4 _BaseMap_ST;
        float4 _BumpMap_ST;
        half _Cloud, _BumpScale, _Opacity, _EdgeOpacity, _RimPower, _RimStrength, _Glow, _Transmission;
        half _ShadowStrength, _AOStrength, _ContactAO;
        half4 _ShadowTint;
    CBUFFER_END
    ENDHLSL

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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
                float4 tangentWS : TEXCOORD4;
                half contact : TEXCOORD5;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                VertexNormalInputs nrm = GetVertexNormalInputs(i.normalOS, i.tangentOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = nrm.normalWS;
                o.tangentWS = float4(nrm.tangentWS, i.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fog = ComputeFogFactor(p.positionCS.z);
                // Bricks are unit cubes scaled to size, laid along local Y: the bottom of each brick, where it sits on
                // the one below, gets a soft contact shade. Cheap ambient occlusion that also works on phones.
                o.contact = smoothstep(-0.5h, -0.15h, (half)i.positionOS.y);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                if (_BumpScale > 0.001h)
                {
                    half3 t = normalize(i.tangentWS.xyz);
                    half3 b = cross(n, t) * i.tangentWS.w;
                    half3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                    n = normalize(nt.x * t + nt.y * b + nt.z * n);
                }
                half3 v = normalize(GetWorldSpaceViewDir(i.positionWS));

                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 l = light.direction;

                // Soft, partial, tinted shadow: a lavender hush rather than a black cut.
                half shadow = lerp(1.0h, light.shadowAttenuation, _ShadowStrength);
                half3 shade = lerp(_ShadowTint.rgb, 1.0h, shadow);

                // Ambient occlusion: screen-space where the renderer has it, plus the contact shade.
                half ao = lerp(1.0h - _ContactAO, 1.0h, i.contact);
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS));
                    ao *= lerp(1.0h, aoFactor.indirectAmbientOcclusion, _AOStrength);
                #endif
                half3 aoTint = lerp(_ShadowTint.rgb, 1.0h, ao);

                // Soft, wrapped light: no hard dark side.
                half wrap = saturate(dot(n, l) * 0.5h + 0.5h);
                half3 direct = light.color * (0.35h + 0.65h * wrap) * shade;
                half3 ambient = SampleSH(n) * 0.6h * aoTint;
                half3 lit = _BaseColor.rgb * (direct + ambient);

                // Light passing through the gel toward the viewer.
                half through = pow(saturate(dot(v, -l)), 3.0h) * _Transmission;
                lit += _BaseColor.rgb * light.color * through * shadow;

                // Faint inner cloudiness / rock texture.
                half cloud = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).r;
                lit *= lerp(1.0h, 0.75h + 0.5h * cloud, _Cloud);
                lit *= lerp(aoTint, 1.0h, 0.5h);

                // Fresnel: edges glow and thicken, like light caught in jelly. Glow is unshadowed: it is the brick's own light.
                half fres = pow(1.0h - saturate(dot(n, v)), _RimPower);
                lit += lerp(_BaseColor.rgb, 1.0h, 0.5h) * fres * _RimStrength;
                lit += _BaseColor.rgb * _Glow;

                half alpha = lerp(_Opacity, _EdgeOpacity, fres) * _BaseColor.a;
                lit = MixFog(lit, i.fog);
                return half4(lit, alpha);
            }
            ENDHLSL
        }

        // Soft shadows from the solid bricks (the clear core turns its shadow casting off).
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            float4 vert(Attributes i) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(i.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(i.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDir = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }

            half4 frag() : SV_Target { return 0; }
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

            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }

        // Normals for screen-space ambient occlusion.
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 octNormalWS = PackNormalOctQuadEncode(n);
                    float2 remapped = saturate(octNormalWS * 0.5 + 0.5);
                    return half4(PackFloat2To888(remapped), 0.0);
                #else
                    return half4(n, 0.0);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack Off
}
