Shader "WackyTown/RearGlass"
{
    Properties
    {
        _MainTex ("Rear view", 2D) = "black" {}
        _Round ("Corner radius", Float) = .2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float _Round;
            CBUFFER_END
            struct Varyings { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float2 lookup:TEXCOORD1; };
            Varyings vert(float3 p:POSITION,float2 uv:TEXCOORD0,float2 lookup:TEXCOORD1)
            {
                Varyings o;
                o.position=TransformObjectToHClip(p);
                o.uv=uv;
                o.lookup=lookup;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float2 q=abs(i.uv-.5)*float2(2.12,1)-float2(1.06,.5)+_Round;
                float edge=length(max(q,0))+min(max(q.x,q.y),0)-_Round;
                clip(-edge);
                half3 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.lookup).rgb;
                c=c*half3(.88,.985,1.08)+half3(.009,.016,.024);
                c+=half3(.055,.075,.091)*smoothstep(.75,1,i.uv.y);
                c=lerp(c,half3(.33,.50,.57),smoothstep(-.022,-.008,edge));
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
