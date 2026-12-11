Shader "SOTR/WebGLPanoramicSkybox"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("360 Panorama", 2D) = "grey" {}
        _Tint ("Tint Color", Color) = (0.5, 0.5, 0.5, 0.5)
        [Gamma] _Exposure ("Exposure", Range(0, 8)) = 1
        _Rotation ("Rotation", Range(0, 360)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        ZTest LEqual

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Exposure;
                float _Rotation;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                float s, c;
                sincos(radians(_Rotation), s, c);
                float3 rotated = positionOS;
                rotated.xz = float2(c * positionOS.x - s * positionOS.z,
                                    s * positionOS.x + c * positionOS.z);
                output.positionCS = TransformObjectToHClip(rotated);
                output.positionCS.z = UNITY_RAW_FAR_CLIP_VALUE * output.positionCS.w;
                output.direction = positionOS;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.direction);
                // Longitude is undefined at the poles. Keep atan2 away from (0, 0).
                float x = dot(d.xz, d.xz) < 1e-12 ? 1.0 : d.x;
                float2 uv = float2(0.5 - atan2(d.z, x) * (0.5 / PI),
                                   1.0 - acos(clamp(d.y, -1.0, 1.0)) / PI);
                float3 sky = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
                // Match Skybox/Panoramic's neutral 0.5 tint in both project color spaces.
                #if defined(UNITY_COLORSPACE_GAMMA)
                    const float tintScale = 2.0;
                #else
                    const float tintScale = 4.5947938;
                #endif
                return float4(sky * _Tint.rgb * tintScale * _Exposure, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
