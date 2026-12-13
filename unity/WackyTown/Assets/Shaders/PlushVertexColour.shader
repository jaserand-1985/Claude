Shader "WackyTown/Plush Vertex Colour"
{
    // Lit by the main light with a soft wrap, and tinted by the mesh's vertex colours. The road used this before it had panel
    // data. It is now drawn with WackyTown/Plush Fabric (PlushFabric.shader), as the cars, pillars and cushion are. This shader
    // stays for a road material set in a scene that has no panel data.
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 colorOS : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 colour : COLOR0;
                float fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs positions = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normals = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = positions.positionCS;
                OUT.fogFactor = ComputeFogFactor(positions.positionCS.z);
                OUT.positionWS = positions.positionWS;
                OUT.normalWS = normals.normalWS;
                OUT.colour = IN.colorOS;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 n = normalize(IN.normalWS);
                Light mainLight = GetMainLight();
                float wrap = saturate((dot(n, mainLight.direction) + 0.3) / 1.3);
                float3 light = mainLight.color * (wrap * mainLight.distanceAttenuation) + float3(0.28, 0.28, 0.31);
                // URP's MixFog takes and returns the three colour channels, so the fog goes on the colour and the alpha is added after
                half3 litRgb = half3(IN.colour.rgb * light);
                return half4(MixFog(litRgb, half(IN.fogFactor)), half(1));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
