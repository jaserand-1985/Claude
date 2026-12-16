Shader "WackyTown/HarborBeam"
{
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varying { float4 clip:SV_POSITION; float3 p:TEXCOORD0; float fog:TEXCOORD1; };
            Varying vert(float3 p:POSITION)
            {
                Varying o;
                o.clip=TransformObjectToHClip(p);
                o.p=p;
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 frag(Varying i):SV_Target
            {
                float3 view=normalize(TransformWorldToObject(_WorldSpaceCameraPos)-i.p);
                float limb=abs(dot(normalize(float3(normalize(i.p.xy),-.106)),view));
                float axial=saturate(i.p.z/225);
                float taper=(1-smoothstep(.42,1,axial))/(1+axial*3.4);
                float hot=1-smoothstep(3,20,i.p.z);
                float intensity=(.37+.86*hot)*taper*pow(limb,1.6);
                float3 glow=float3(1,.80,.43)*intensity;
                return half4(MixFogColor(glow,float3(0,0,0),i.fog),0);
            }
            ENDHLSL
        }
    }
}
