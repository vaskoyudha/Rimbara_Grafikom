Shader "Rimbara/Outer Ground Blend"
{
    Properties
    {
        [MainColor] _BaseColor ("Tint", Color) = (1, 0.96, 0.86, 1)
        [MainTexture] _Layer0 ("Village Soil", 2D) = "white" {}
        _Layer1 ("Burnt Soil", 2D) = "white" {}
        _Layer2 ("Dirt", 2D) = "white" {}
        _Layer3 ("Dry Earth", 2D) = "white" {}
        _Layer4 ("Burnt Earth", 2D) = "white" {}
        _Layer5 ("Flowers", 2D) = "white" {}
        _Layer6 ("Burnt Earth Detail", 2D) = "white" {}
        _Tile0 ("Village Soil Tile (m)", Float) = 8
        _Tile1 ("Burnt Soil Tile (m)", Float) = 6
        _Tile2 ("Dirt Tile (m)", Float) = 7
        _Tile3 ("Dry Earth Tile (m)", Float) = 5
        _Tile4 ("Burnt Earth Tile (m)", Float) = 5
        _Tile5 ("Flowers Tile (m)", Float) = 6
        _Tile6 ("Burnt Earth Detail Tile (m)", Float) = 2
        _Alpha0 ("Alphamap 0-3", 2D) = "black" {}
        _Alpha1 ("Alphamap 4-6", 2D) = "black" {}
        _Normal0 ("Burnt Soil Normal", 2D) = "bump" {}
        _Normal1 ("Dirt Normal", 2D) = "bump" {}
        _Normal2 ("Dry Earth Normal", 2D) = "bump" {}
        _Normal3 ("Burnt Earth Normal", 2D) = "bump" {}
        _NormalScale ("Normal Scale", Range(0, 3)) = 1
        _TerrainRect ("Terrain Rect (minX, minZ, sizeX, sizeZ)", Vector) = (-60, -55, 120, 120)
        _Brightness ("Brightness", Range(0.5, 2)) = 1
        _VertexColorInfluence ("Vertex Color Influence", Range(0, 1)) = 0.12
        _Smoothness ("Smoothness", Range(0, 1)) = 0.06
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
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Layer0);
            SAMPLER(sampler_Layer0);
            TEXTURE2D(_Layer1);
            SAMPLER(sampler_Layer1);
            TEXTURE2D(_Layer2);
            SAMPLER(sampler_Layer2);
            TEXTURE2D(_Layer3);
            SAMPLER(sampler_Layer3);
            TEXTURE2D(_Layer4);
            SAMPLER(sampler_Layer4);
            TEXTURE2D(_Layer5);
            SAMPLER(sampler_Layer5);
            TEXTURE2D(_Layer6);
            SAMPLER(sampler_Layer6);
            TEXTURE2D(_Alpha0);
            SAMPLER(sampler_Alpha0);
            TEXTURE2D(_Alpha1);
            SAMPLER(sampler_Alpha1);
            TEXTURE2D(_Normal0);
            SAMPLER(sampler_Normal0);
            TEXTURE2D(_Normal1);
            SAMPLER(sampler_Normal1);
            TEXTURE2D(_Normal2);
            SAMPLER(sampler_Normal2);
            TEXTURE2D(_Normal3);
            SAMPLER(sampler_Normal3);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _TerrainRect;
                float _Tile0;
                float _Tile1;
                float _Tile2;
                float _Tile3;
                float _Tile4;
                float _Tile5;
                float _Tile6;
                float _NormalScale;
                float _Brightness;
                half _VertexColorInfluence;
                half _Smoothness;
                half _Metallic;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : COLOR;
                float fogFactor : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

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
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float3 n = normalize(input.normalWS);
                float2 wp = input.positionWS.xz;

                // Real terrain alphamap (mirror-wrapped past the 120m terrain),
                // and the real high-resolution TerrainLayer textures sampled at
                // the same world/tile scale the terrain uses.
                float2 uv = (wp - _TerrainRect.xy) / max(_TerrainRect.zw, 0.01);
                half4 a0 = SAMPLE_TEXTURE2D(_Alpha0, sampler_Alpha0, uv);
                half4 a1 = SAMPLE_TEXTURE2D(_Alpha1, sampler_Alpha1, uv);
                half w0 = a0.r, w1 = a0.g, w2 = a0.b, w3 = a0.a;
                half w4 = a1.r, w5 = a1.g, w6 = a1.b;
                half wsum = max(w0 + w1 + w2 + w3 + w4 + w5 + w6, 1e-4h);

                half3 c0 = SAMPLE_TEXTURE2D(_Layer0, sampler_Layer0, wp / max(_Tile0, 0.01)).rgb;
                half3 c1 = SAMPLE_TEXTURE2D(_Layer1, sampler_Layer1, wp / max(_Tile1, 0.01)).rgb;
                half3 c2 = SAMPLE_TEXTURE2D(_Layer2, sampler_Layer2, wp / max(_Tile2, 0.01)).rgb;
                half3 c3 = SAMPLE_TEXTURE2D(_Layer3, sampler_Layer3, wp / max(_Tile3, 0.01)).rgb;
                half3 c4 = SAMPLE_TEXTURE2D(_Layer4, sampler_Layer4, wp / max(_Tile4, 0.01)).rgb;
                half3 c5 = SAMPLE_TEXTURE2D(_Layer5, sampler_Layer5, wp / max(_Tile5, 0.01)).rgb;
                half3 c6 = SAMPLE_TEXTURE2D(_Layer6, sampler_Layer6, wp / max(_Tile6, 0.01)).rgb;

                half3 albedo = (c0 * w0 + c1 * w1 + c2 * w2 + c3 * w3 + c4 * w4 + c5 * w5 + c6 * w6) / wsum;
                albedo *= _BaseColor.rgb * _Brightness;
                albedo *= lerp(1.0h, input.color.rgb, _VertexColorInfluence);

                // Blend the terrain layer normal maps, so the surface catches
                // light with the same fine grain as the playable ground. The
                // low-weight layers reuse the burnt-soil / burnt-earth normals.
                half3 nA = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal0, sampler_Normal0, wp / max(_Tile1, 0.01)), _NormalScale);
                half3 nB = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal1, sampler_Normal1, wp / max(_Tile2, 0.01)), _NormalScale);
                half3 nC = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal2, sampler_Normal2, wp / max(_Tile3, 0.01)), _NormalScale);
                half3 nD = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal3, sampler_Normal3, wp / max(_Tile4, 0.01)), _NormalScale);
                half3 nTS = normalize(nA * (w0 + w1 + w5) + nB * w2 + nC * w3 + nD * (w4 + w6));
                float3 tangentX = normalize(float3(1.0, 0.0, 0.0) - n * n.x);
                float3 bitangentZ = cross(tangentX, n);
                float3 worldNormal = normalize(tangentX * nTS.x + bitangentZ * nTS.y + n * nTS.z);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = _Metallic;
                surfaceData.specular = half3(0, 0, 0);
                surfaceData.smoothness = _Smoothness;
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.emission = half3(0, 0, 0);
                surfaceData.occlusion = 1.0h;
                surfaceData.alpha = 1.0h;
                surfaceData.clearCoatMask = 0;
                surfaceData.clearCoatSmoothness = 0;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = worldNormal;
                inputData.viewDirectionWS = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogFactor;
                inputData.vertexLighting = half3(0, 0, 0);
                inputData.bakedGI = SampleSH(n);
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
            #pragma target 4.5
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
            #pragma target 4.5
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
            #pragma target 4.5
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment

            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
