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
        _Storm ("Storm", Float) = 0
        _Night ("Night", Float) = 0
        _Clouds ("Clouds", Float) = 0
        _SimpleClouds ("Lightweight clouds", Float) = 0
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
                float _Storm;
                float _Clouds;
                float _SimpleClouds;
            CBUFFER_END
            float4 _ScenicTime;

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
                int octaves=_SimpleClouds>.5 ? 2 : 4;
                [loop] for (int k = 0; k < octaves; k++)
                {
                    v += a * ValueNoise(p);
                    p = p * 2.03 + float2(3.1, 1.7) + _ScenicTime.x*float2(.012,-.014);
                    a *= 0.5;
                }
                return v*(_SimpleClouds>.5 ? 1.25 : 1);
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
                    float2 uv=d.xz/(h+.13)*1.68;
                    float2 drift=_ScenicTime.x*float2(-.034,.021);
                    float n=CloudFbm(uv+drift);
                    float fade=smoothstep(.018,.21,h);
                    float cover=smoothstep(.44,.67,n)*fade*_Clouds;
                    float warm=saturate(1-abs(_Night-.35)*3.1);
                    float3 shade=lerp(float3(.43,.59,.76),float3(.68,.23,.23),warm);
                    float3 light=lerp(float3(1,.975,.87),float3(1,.64,.34),warm);
                    float3 cloud=lerp(shade,light,smoothstep(.41,.69,n+.035*h));
                    cloud=lerp(cloud,lerp(_Mid.rgb,_Hor.rgb,.36)*1.6,smoothstep(.43,1,_Night));
                    if(_Storm>.001)
                    {
                        float bank=CloudFbm(uv*.6+drift*1.9);
                        float density=smoothstep(.19,.63,.6*n+.4*bank);
                        float3 underside=lerp(_Mid.rgb*.92,_Top.rgb*.25,density);
                        cloud=lerp(cloud,underside,_Storm);
                        cover=lerp(cover,(.5+.5*density)*fade,_Storm);
                    }
                    c=lerp(c,cloud,saturate(cover)*.94);
                }

                float s = max(dot(d, normalize(_SunDir.xyz)), 0.0);
                c += _SunCol.rgb * (pow(s, 900.0) * 6.0 + pow(s, 40.0) * 0.35 + pow(s, 6.0) * 0.12);

                // a few twinkly felt stars at night
                float3 q = floor(d * 140.0);
                float st = frac(sin(dot(q, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                c += _Night * (1-_Storm) * step(0.9965, st) * smoothstep(0.02, 0.3, h) * float3(1.0, 0.95, 0.8) * 1.5;

                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
