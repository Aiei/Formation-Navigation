Shader "VAT/VAT_WithTexture"
{
    Properties
    {
        [Header(Base Texture)]
        _BaseMap ("Albedo Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)

        [Header(VAT Properties)]
        _PositionTex ("Position Texture", 2D) = "white" {}
        _NormalTex ("Normal Texture", 2D) = "white" {}

        [Header(Animation Settings)]
        _VertexCount ("Vertex Count", Float) = 0
        _TextureWidth ("Texture Width", Float) = 1024
        _TextureHeight ("Texture Height", Float) = 64
        _TotalFrames ("Total Frames", Float) = 15
        _FrameRate ("Frame Rate", Float) = 6
        _RowsPerFrame ("Rows Per Frame", Float) = 3
        _UseBlend ("Use Frame Blend", Float) = 1

        [Header(Rendering)]
        _Smoothness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Opaque"
            "RenderPipeline"="UniversalPipeline"
            "Queue"="Geometry"
        }
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            TEXTURE2D(_PositionTex);
            SAMPLER(sampler_PositionTex);

            TEXTURE2D(_NormalTex);
            SAMPLER(sampler_NormalTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _VertexCount;
                float _TextureWidth;
                float _TextureHeight;
                float _TotalFrames;
                float _FrameRate;
                float _RowsPerFrame;
                float _UseBlend;
                float _Smoothness;
                float _Metallic;
            CBUFFER_END

            // Calculate UV coordinates for VAT lookup
            float2 GetVATUV(uint vertexID, float frame)
            {
                float row = floor(vertexID / _TextureWidth);
                float col = vertexID - row * _TextureWidth;

                float frameOffset = frame * _RowsPerFrame;
                float y = (row + frameOffset) / _TextureHeight;
                float x = col / _TextureWidth;

                return float2(x, y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;

                // Calculate current animation frame
                float time = _Time.y * _FrameRate;
                float frame = fmod(time, _TotalFrames);
                float frame1 = floor(frame);
                float frame2 = fmod(frame1 + 1.0, _TotalFrames);
                float blend = frac(frame);

                // Get VAT UVs
                float2 uv1 = GetVATUV(input.vertexID, frame1);
                float2 uv2 = GetVATUV(input.vertexID, frame2);

                // Sample position textures
                float3 pos1 = SAMPLE_TEXTURE2D_LOD(_PositionTex, sampler_PositionTex, uv1, 0).rgb;
                float3 pos2 = SAMPLE_TEXTURE2D_LOD(_PositionTex, sampler_PositionTex, uv2, 0).rgb;

                // Sample normal textures
                float3 normal1 = SAMPLE_TEXTURE2D_LOD(_NormalTex, sampler_NormalTex, uv1, 0).rgb * 2.0 - 1.0;
                float3 normal2 = SAMPLE_TEXTURE2D_LOD(_NormalTex, sampler_NormalTex, uv2, 0).rgb * 2.0 - 1.0;

                // Blend between frames
                float3 finalPos = lerp(pos1, pos2, blend * _UseBlend);
                float3 finalNormal = normalize(lerp(normal1, normal2, blend * _UseBlend));

                // Transform to world space
                float3 positionWS = TransformObjectToWorld(finalPos);
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);

                // Transform normal to world space
                output.normalWS = TransformObjectToWorldNormal(finalNormal);

                // Pass through UVs for base texture
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);

                // Calculate fog
                output.fogFactor = ComputeFogFactor(output.positionCS.z);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Sample base albedo texture
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;

                // Normalize the normal
                float3 normalWS = normalize(input.normalWS);

                // Get main light
                Light mainLight = GetMainLight();

                // Calculate lighting
                half3 lighting = mainLight.color * mainLight.distanceAttenuation;
                half NdotL = saturate(dot(normalWS, mainLight.direction));

                // Simple diffuse lighting
                half3 diffuse = albedo.rgb * lighting * NdotL;

                // Add ambient
                half3 ambient = albedo.rgb * half3(0.2, 0.2, 0.2);

                half3 finalColor = diffuse + ambient;

                // Apply fog
                finalColor = MixFog(finalColor, input.fogFactor);

                return half4(finalColor, albedo.a);
            }
            ENDHLSL
        }

        // Shadow caster pass
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            TEXTURE2D(_PositionTex);
            SAMPLER(sampler_PositionTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _VertexCount;
                float _TextureWidth;
                float _TextureHeight;
                float _TotalFrames;
                float _FrameRate;
                float _RowsPerFrame;
                float _UseBlend;
                float _Smoothness;
                float _Metallic;
            CBUFFER_END

            float2 GetVATUV(uint vertexID, float frame)
            {
                float row = floor(vertexID / _TextureWidth);
                float col = vertexID - row * _TextureWidth;

                float frameOffset = frame * _RowsPerFrame;
                float y = (row + frameOffset) / _TextureHeight;
                float x = col / _TextureWidth;

                return float2(x, y);
            }

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;

                // Calculate current animation frame
                float time = _Time.y * _FrameRate;
                float frame = fmod(time, _TotalFrames);
                float frame1 = floor(frame);
                float frame2 = fmod(frame1 + 1.0, _TotalFrames);
                float blend = frac(frame);

                // Get VAT UVs
                float2 uv1 = GetVATUV(input.vertexID, frame1);
                float2 uv2 = GetVATUV(input.vertexID, frame2);

                // Sample position textures
                float3 pos1 = SAMPLE_TEXTURE2D_LOD(_PositionTex, sampler_PositionTex, uv1, 0).rgb;
                float3 pos2 = SAMPLE_TEXTURE2D_LOD(_PositionTex, sampler_PositionTex, uv2, 0).rgb;

                // Blend between frames
                float3 finalPos = lerp(pos1, pos2, blend * _UseBlend);

                // Transform to clip space
                float3 positionWS = TransformObjectToWorld(finalPos);
                output.positionCS = TransformWorldToHClip(positionWS);

                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
