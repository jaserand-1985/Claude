Shader "WackyTown/Sky"
{
    // The sky dome of render.js (SKY_VERT and SKY_FRAG): a gradient from the horizon up to the top and down to the ground, a soft sun,
    // cloud banks that thin toward the horizon, and at night a few twinkling stars. SkyView.cs keeps a sphere over the camera with this
    // material and sets its colours from the time of day or from a themed stunt park. The dome is drawn first, with its depth at the far
    // plane, as render.js's gl_Position = p.xyww does, so the camera's far distance never cuts it off.
    Properties
    {
        _Top ("Top", Color) = (0.247, 0.561, 0.878, 1)
        _Mid ("Middle", Color) = (0.525, 0.741, 0.941, 1)
        _Hor ("Horizon", Color) = (0.957, 0.902, 0.816, 1)
        _Ground ("Ground", Color) = (0.725, 0.788, 0.627, 1)
        _SunCol ("Sun colour", Color) = (1, 0.945, 0.863, 1)
        _SunDir ("Sun direction", Vector) = (0.55, 0.62, 0.42, 0)
        _Night ("Night", Float) = 0
        _Clouds ("Clouds", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Skybox" }

        Pass
        {
            Name "Sky"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Top;
                half4 _Mid;
                half4 _Hor;
                half4 _Ground;
                half4 _SunCol;
                float4 _SunDir;
                float _Night;
                float _Clouds;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDir : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // The dome sits on the camera and turns with it, so its direction is taken into the world, and then into the game's
                // frame (TrackView.ToUnity mirrors z), where the sun's direction and the clouds are as render.js has them.
                float3 dirWS = TransformObjectToWorldDir(IN.positionOS.xyz);
                OUT.viewDir = float3(dirWS.x, dirWS.y, -dirWS.z);
                float4 clip = TransformObjectToHClip(IN.positionOS.xyz);
                // on the far plane: the depth is 0 when it is reversed, and 1 when it is not
                #if UNITY_REVERSED_Z
                    clip.z = 0.0;
                #else
                    clip.z = clip.w;
                #endif
                OUT.positionCS = clip;
                return OUT;
            }

            // render.js's hash2, vnoise and cloudFbm
            float Hash2(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = lerp(Hash2(i), Hash2(i + float2(1.0, 0.0)), f.x);
                float b = lerp(Hash2(i + float2(0.0, 1.0)), Hash2(i + float2(1.0, 1.0)), f.x);
                return lerp(a, b, f.y);
            }

            float CloudFbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    v += a * ValueNoise(p);
                    p = p * 2.03 + float2(3.1, 1.7);
                    a *= 0.5;
                }
                return v;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.viewDir);
                float h = d.y;
                float3 c = lerp(_Hor.rgb, _Mid.rgb, smoothstep(0.0, 0.22, h));
                c = lerp(c, _Top.rgb, smoothstep(0.22, 0.85, h));
                c = lerp(c, _Ground.rgb, smoothstep(0.0, -0.12, h));

                // soft cloud banks: a noise layer on the dome, thinning toward the horizon
                if (_Clouds > 0.0 && h > 0.0)
                {
                    float n = CloudFbm(d.xz / (h + 0.1) * 1.1);
                    float cover = smoothstep(0.46 - 0.1 * _Clouds, 0.72, n) * _Clouds * smoothstep(0.02, 0.3, h);
                    c = lerp(c, float3(1.0, 0.985, 0.96) * (0.9 + 0.1 * n), cover * 0.9);
                }

                float s = max(dot(d, normalize(_SunDir.xyz)), 0.0);
                c += _SunCol.rgb * (pow(s, 900.0) * 6.0 + pow(s, 40.0) * 0.35 + pow(s, 6.0) * 0.12);

                // a few twinkly felt stars at night
                float3 q = floor(d * 140.0);
                float st = frac(sin(dot(q, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                c += _Night * step(0.9965, st) * smoothstep(0.02, 0.3, h) * float3(1.0, 0.95, 0.8) * 1.5;

                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
