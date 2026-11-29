Shader "Rimbara/Charred Bark Triplanar"
{
    Properties
    {
        [MainTexture] _BaseMap ("Bark Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (0.95, 0.88, 0.80, 1)
        _NormalMap ("Bark Normal", 2D) = "bump" {}
        _NormalScale ("Normal Strength", Range(0, 2)) = 1
        _ArmMap ("ARM (AO/Rough/Metal)", 2D) = "white" {}
        _OcclusionStrength ("Occlusion Strength", Range(0, 1)) = 0.85
        _SmoothnessScale ("Smoothness Scale", Range(0, 2)) = 1.0
        _TriplanarScale ("Triplanar Scale", Float) = 0.30
        _BlendSharpness ("Blend Sharpness", Range(1, 8)) = 4
        _Smoothness ("Smoothness", Range(0, 1)) = 0.03
        _Metallic ("Metallic", Range(0, 1)) = 0
        _VertexColorInfluence ("Vertex Color Influence", Range(0, 1)) = 0.45
        _Desaturation ("Desaturation", Range(0, 1)) = 0.0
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
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            TEXTURE2D(_ArmMap);
            SAMPLER(sampler_ArmMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _NormalScale;
                float _TriplanarScale;
                float _BlendSharpness;
                half _Smoothness;
                half _Metallic;
                half _VertexColorInfluence;
                half _Desaturation;
                half _OcclusionStrength;
                half _SmoothnessScale;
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

            half4 Frag(Varyings input, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float3 n = normalize(input.normalWS);
                float3 blend = pow(abs(n), _BlendSharpness);
                blend /= max(blend.x + blend.y + blend.z, 1e-4);

                float3 p = input.positionWS * _TriplanarScale;
                float2 uvX = p.zy;
                float2 uvY = p.xz;
                float2 uvZ = p.xy;

                half3 albedoX = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvX).rgb;
                half3 albedoY = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvY).rgb;
                half3 albedoZ = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvZ).rgb;
                half3 albedo = albedoX * blend.x + albedoY * blend.y + albedoZ * blend.z;

                half albedoLum = dot(albedo, half3(0.299, 0.587, 0.114));
                albedo = lerp(albedo, albedoLum.xxx, _Desaturation);

                half3 nX = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvX), _NormalScale);
                half3 nY = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvY), _NormalScale);
                half3 nZ = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvZ), _NormalScale);
                nX = half3(nX.xy + n.zy, abs(nX.z) * n.x);
                nY = half3(nY.xy + n.xz, abs(nY.z) * n.y);
                nZ = half3(nZ.xy + n.xy, abs(nZ.z) * n.z);
                half3 worldNormal = normalize(nX.zyx * blend.x + nY.xzy * blend.y + nZ.xyz * blend.z);
                if (!IS_FRONT_VFACE(facing, true, false)) worldNormal = -worldNormal;

                half3 armX = SAMPLE_TEXTURE2D(_ArmMap, sampler_ArmMap, uvX).rgb;
                half3 armY = SAMPLE_TEXTURE2D(_ArmMap, sampler_ArmMap, uvY).rgb;
                half3 armZ = SAMPLE_TEXTURE2D(_ArmMap, sampler_ArmMap, uvZ).rgb;
                half3 arm = armX * blend.x + armY * blend.y + armZ * blend.z;
                half ao = lerp(1.0h, arm.r, _OcclusionStrength);
                half roughness = arm.g;

                half vertexLum = dot(input.color.rgb, half3(0.299, 0.587, 0.114));
                half shade = lerp(1.0h, lerp(0.55h, 1.35h, saturate(vertexLum)), _VertexColorInfluence);
                half3 finalAlbedo = albedo * _BaseColor.rgb * shade;
                finalAlbedo *= lerp(1.0h, ao, _OcclusionStrength * 0.7h);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = finalAlbedo;
                surfaceData.metallic = _Metallic * arm.b;
                surfaceData.specular = half3(0, 0, 0);
                surfaceData.smoothness = saturate(1.0h - roughness) * _SmoothnessScale;
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.emission = half3(0, 0, 0);
                surfaceData.occlusion = ao;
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
            #pragma target 3.0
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
            #pragma target 3.0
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
            #pragma target 3.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment

            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
