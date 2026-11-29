Shader "Rimbara/Village Surface"
{
    // Realistic village surfaces. The Slavic kit paints plaster / timber / stone
    // regions into a single colour atlas and its meshes have no tangents, so:
    //  1. read the atlas colour to classify each pixel (wood / plaster / stone),
    //  2. sample real CC0 PBR sets (ambientCG) triplanar in world space (no UVs/tangents needed),
    //  3. blend them by the classified weights and tint gently by the atlas colour.
    Properties
    {
        [MainTexture] _BaseMap ("Colorsheet", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)

        _WoodAlbedo ("Wood Albedo", 2D) = "gray" {}
        _WoodNormal ("Wood Normal", 2D) = "bump" {}
        _WoodRough ("Wood Roughness", 2D) = "gray" {}

        _PlasterAlbedo ("Plaster Albedo", 2D) = "gray" {}
        _PlasterNormal ("Plaster Normal", 2D) = "bump" {}
        _PlasterRough ("Plaster Roughness", 2D) = "gray" {}

        _StoneAlbedo ("Stone Albedo", 2D) = "gray" {}
        _StoneNormal ("Stone Normal", 2D) = "bump" {}
        _StoneRough ("Stone Roughness", 2D) = "gray" {}

        _TextureTiling ("Texture Tiling (per m)", Float) = 0.6
        _AtlasTint ("Atlas Tint", Range(0, 1)) = 0.35
        _NormalStrength ("Normal Strength", Range(0, 2)) = 1
        _SmoothnessBias ("Smoothness Bias", Range(-0.5, 0.5)) = 0
        _Metallic ("Metallic", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);        SAMPLER(sampler_BaseMap);
            TEXTURE2D(_WoodAlbedo);     SAMPLER(sampler_WoodAlbedo);
            TEXTURE2D(_WoodNormal);     SAMPLER(sampler_WoodNormal);
            TEXTURE2D(_WoodRough);      SAMPLER(sampler_WoodRough);
            TEXTURE2D(_PlasterAlbedo);  SAMPLER(sampler_PlasterAlbedo);
            TEXTURE2D(_PlasterNormal);  SAMPLER(sampler_PlasterNormal);
            TEXTURE2D(_PlasterRough);   SAMPLER(sampler_PlasterRough);
            TEXTURE2D(_StoneAlbedo);    SAMPLER(sampler_StoneAlbedo);
            TEXTURE2D(_StoneNormal);    SAMPLER(sampler_StoneNormal);
            TEXTURE2D(_StoneRough);     SAMPLER(sampler_StoneRough);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _TextureTiling;
                half _AtlasTint;
                half _NormalStrength;
                half _SmoothnessBias;
                half _Metallic;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            half3 TriAlbedo(TEXTURE2D_PARAM(tex, samp), float3 wp, float s, float3 b)
            {
                half3 x = SAMPLE_TEXTURE2D(tex, samp, wp.zy * s).rgb;
                half3 y = SAMPLE_TEXTURE2D(tex, samp, wp.xz * s).rgb;
                half3 z = SAMPLE_TEXTURE2D(tex, samp, wp.xy * s).rgb;
                return x * b.x + y * b.y + z * b.z;
            }

            half TriRough(TEXTURE2D_PARAM(tex, samp), float3 wp, float s, float3 b)
            {
                half x = SAMPLE_TEXTURE2D(tex, samp, wp.zy * s).r;
                half y = SAMPLE_TEXTURE2D(tex, samp, wp.xz * s).r;
                half z = SAMPLE_TEXTURE2D(tex, samp, wp.xy * s).r;
                return x * b.x + y * b.y + z * b.z;
            }

            float3 TriNormal(TEXTURE2D_PARAM(tex, samp), float3 wp, float s, float3 b, float3 n, half strength)
            {
                half3 nx = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, wp.zy * s), strength);
                half3 ny = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, wp.xz * s), strength);
                half3 nz = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, wp.xy * s), strength);
                nx = half3(nx.xy + n.zy, abs(nx.z) * n.x);
                ny = half3(ny.xy + n.xz, abs(ny.z) * n.y);
                nz = half3(nz.xy + n.xy, abs(nz.z) * n.z);
                return nx.zyx * b.x + ny.xzy * b.y + nz.xyz * b.z;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = normalInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float3 n = normalize(input.normalWS);
                float3 wp = input.positionWS;

                // Atlas colour (linear) and an sRGB approximation for classification.
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half3 cs = pow(max(c, 0.0h), 1.0h / 2.2h);

                half lum = dot(cs, half3(0.299, 0.587, 0.114));
                half mx = max(cs.r, max(cs.g, cs.b));
                half mn = min(cs.r, min(cs.g, cs.b));
                half sat = mx - mn;
                half warm = cs.r - cs.b;

                half woodW = saturate((warm - 0.03h) * 5.0h) * saturate((sat - 0.05h) * 5.0h);
                half neutral = saturate(1.0h - sat * 8.0h);
                half plasterW = neutral * saturate((lum - 0.48h) * 5.0h);
                half stoneW = neutral * saturate((0.48h - lum) * 5.0h);
                half wsum = woodW + plasterW + stoneW;
                if (wsum < 0.05h)
                {
                    plasterW = 1.0h;
                    wsum = 1.0h;
                }
                woodW /= wsum;
                plasterW /= wsum;
                stoneW /= wsum;

                float s = _TextureTiling;
                float3 blend = pow(abs(n), 4.0);
                blend /= max(blend.x + blend.y + blend.z, 1e-4);

                half3 aW = TriAlbedo(TEXTURE2D_ARGS(_WoodAlbedo, sampler_WoodAlbedo), wp, s, blend);
                half3 aP = TriAlbedo(TEXTURE2D_ARGS(_PlasterAlbedo, sampler_PlasterAlbedo), wp, s, blend);
                half3 aS = TriAlbedo(TEXTURE2D_ARGS(_StoneAlbedo, sampler_StoneAlbedo), wp, s, blend);
                half3 albedo = aW * woodW + aP * plasterW + aS * stoneW;

                // Keep the painted variation (different houses, soot) as a gentle tint.
                albedo *= lerp(half3(1, 1, 1), cs * 1.6h, _AtlasTint);

                float3 nW = TriNormal(TEXTURE2D_ARGS(_WoodNormal, sampler_WoodNormal), wp, s, blend, n, _NormalStrength);
                float3 nP = TriNormal(TEXTURE2D_ARGS(_PlasterNormal, sampler_PlasterNormal), wp, s, blend, n, _NormalStrength);
                float3 nS = TriNormal(TEXTURE2D_ARGS(_StoneNormal, sampler_StoneNormal), wp, s, blend, n, _NormalStrength);
                float3 worldNormal = normalize(nW * woodW + nP * plasterW + nS * stoneW);

                half rW = TriRough(TEXTURE2D_ARGS(_WoodRough, sampler_WoodRough), wp, s, blend);
                half rP = TriRough(TEXTURE2D_ARGS(_PlasterRough, sampler_PlasterRough), wp, s, blend);
                half rS = TriRough(TEXTURE2D_ARGS(_StoneRough, sampler_StoneRough), wp, s, blend);
                half rough = rW * woodW + rP * plasterW + rS * stoneW;
                half smoothness = saturate(1.0h - rough + _SmoothnessBias);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = _Metallic;
                surfaceData.specular = half3(0, 0, 0);
                surfaceData.smoothness = smoothness;
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.emission = half3(0, 0, 0);
                surfaceData.occlusion = 1.0h;
                surfaceData.alpha = 1.0h;
                surfaceData.clearCoatMask = 0;
                surfaceData.clearCoatSmoothness = 0;

                InputData inputData = (InputData)0;
                inputData.positionWS = wp;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = worldNormal;
                inputData.viewDirectionWS = SafeNormalize(GetWorldSpaceViewDir(wp));
                inputData.shadowCoord = TransformWorldToShadowCoord(wp);
                inputData.fogCoord = input.fogFactor;
                inputData.vertexLighting = half3(0, 0, 0);
                inputData.bakedGI = SampleSH(worldNormal);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);
                inputData.tangentToWorld = half3x3(1, 0, 0, 0, 1, 0, 0, 0, 1);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment

            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
