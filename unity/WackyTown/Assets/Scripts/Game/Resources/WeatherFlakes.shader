Shader "WackyTown/WeatherFlakes"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float3 pos:POSITION; half4 col:COLOR; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; half4 col:COLOR; float2 uv:TEXCOORD0; };
            V Vert(A v)
            {
                V o;
                float3 world=TransformObjectToWorld(v.pos);
                o.pos=TransformWorldToHClip(world);
                o.uv=v.uv*2-1;
                o.col=v.col;
                float d=distance(world,_WorldSpaceCameraPos);
                o.col.a*=smoothstep(2.5,6,d)*(1-smoothstep(23,35,d));
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                return half4(i.col.rgb,i.col.a*(1-smoothstep(.1,1,dot(i.uv,i.uv))));
            }
            ENDHLSL
        }
    }
}
