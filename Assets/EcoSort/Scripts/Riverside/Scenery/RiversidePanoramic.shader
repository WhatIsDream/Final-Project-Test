Shader "EcoSort/Riverside Panoramic"
{
    Properties { _MainTex ("Riverside panorama", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off ZTest LEqual
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Input { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output { float4 pos : SV_POSITION; float3 direction : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Output vert(Input input)
            {
                Output output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(Output, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.pos = UnityObjectToClipPos(input.vertex);
                // Leave foreground geometry in front of the panorama.
                #if defined(UNITY_REVERSED_Z)
                    output.pos.z = 0.0;
                #else
                    output.pos.z = output.pos.w;
                #endif
                output.direction = input.vertex.xyz;
                return output;
            }
            half4 frag(Output input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 direction = normalize(input.direction);
                float u = 0.32 + atan2(direction.x, direction.z) * 0.15915494;
                float v = 0.50 + asin(clamp(direction.y, -1.0, 1.0)) * 0.31830989;
                half4 photo = tex2D(_MainTex, float2(u, v));
                half lowerHorizon = smoothstep(-0.22, -0.025, direction.y);
                return half4(lerp(half3(0.075, 0.09, 0.085), photo.rgb, lowerHorizon), 1.0);
            }
            ENDCG
        }
    }
}
