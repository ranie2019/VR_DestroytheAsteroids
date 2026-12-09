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
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float facing = saturate(dot(normalWS, viewDirWS));
                float radius = sqrt(saturate(1.0 - facing * facing));

                const float shadowRadius = 0.52;
                const float einsteinRadius = 0.64;
                float edgeWidth = clamp(fwidth(radius), 0.002, 0.035);
                if (radius <= shadowRadius - edgeWidth)
                    return half4(0, 0, 0, 1);

                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float2 center = input.centerCS.xy / max(input.centerCS.w, 0.0001);
                // Inside the Einstein ring, sample across the center for the secondary image.
                float outerFade = 1.0 - smoothstep(0.70, 1.0, radius);
                float deflection = (einsteinRadius * einsteinRadius) * outerFade
                    / max(radius * radius, 0.20);
                float2 warpedUv = saturate(uv - (uv - center) * deflection);
                half3 scene = SampleSceneColor(warpedUv);

                half visibility = smoothstep(shadowRadius - edgeWidth, shadowRadius + edgeWidth, radius);
                const float rimRadius = 0.565;
                float rimWidth = 0.010 + edgeWidth;
                half rim = 1.0 - smoothstep(0.0, rimWidth, abs(radius - rimRadius));
                half brightness = lerp(0.22h, 0.85h, smoothstep(-0.55, 0.65, normalWS.y));
                return half4((scene + half3(0.85h, 0.58h, 0.32h) * (rim * rim * brightness)) * visibility, 1.0h);
            }
            ENDHLSL
        }
    }
}
