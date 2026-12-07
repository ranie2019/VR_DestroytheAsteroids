Shader "Destroy the Asteroids/Lente Buraco Negro"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Lente gravitacional"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float4 centerCS : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.centerCS = ComputeScreenPos(TransformObjectToHClip(float3(0.0, 0.0, 0.0)));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half facing = saturate(dot(normalize(input.normalWS), GetWorldSpaceNormalizeViewDir(input.positionWS)));
                if (facing >= 0.77h) return half4(0, 0, 0, 1);

                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float2 center = input.centerCS.xy / max(input.centerCS.w, 0.0001);
                half bend = smoothstep(0.0h, 0.48h, facing);
                float2 warpedUv = saturate(uv + (uv - center) * (0.52h * bend));
                half3 scene = SampleSceneColor(warpedUv);
                half core = smoothstep(0.71h, 0.77h, facing);
                half ring = max(0.0h, 1.0h - abs(facing - 0.70h) * 24.0h);
                half light = 0.62h + 0.38h * normalize(input.normalWS).y;
                return half4(scene * (1.0h - core) + half3(0.78h, 0.38h, 0.12h) * (ring * ring * light), 1.0h);
            }
            ENDHLSL
        }
    }
}
