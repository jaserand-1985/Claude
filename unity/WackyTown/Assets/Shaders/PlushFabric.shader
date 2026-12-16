Shader "WackyTown/Plush Fabric"
{
    // The plush look of fabric.js, for the cars, the reel pillars and the finish cushion. Each vertex carries its panel's
    // data, set up by PlushCar.ToMesh: UV0 is the panel coordinates (m), UV1 the panel's size (m), UV2 the fabric, the
    // pattern, the scale times 16 and the seam, and UV3 the pattern's four parameters. The ten fabric layers are one texture
    // array, which FabricTextures.cs binds as _WackyFabricArray. The sun is the only light: it lights the plush with a soft
    // wrap and casts and receives shadows. SkyView supplies the time-of-day hemisphere and night lighting.
    //
    // The town adds its contact shadows (when TownView sets _TownAoXform) and its instanced pieces and gondolas. Their material
    // has instancing on and the PLUSH_TINT keyword, and each instance's colour is _PlushInstanceColour; the per-vertex tint is
    // UV4. Not ported yet: the shop sign (pattern 10 needs the sign atlas).
    // The pointer (RaceMarks) is this shader's one see-through use: its material sets the blend, depth and opacity properties below
    // (PlushCar.CreateSeeThroughMaterial). A plain plush keeps the defaults: no blend (One Zero), depth written and tested as LEqual, opaque.
    Properties
    {
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination blend", Float) = 0
        [Enum(Off, 0, On, 1)] _ZWrite ("Depth write", Float) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
        _Opacity ("Opacity", Range(0, 1)) = 1
        [HideInInspector] _CabinFill ("Cabin", Float) = 0
        [HideInInspector] _SceneryShade ("Park contact shadows",2D) = "white" {}
        [HideInInspector] _ShadeFrame ("Park bounds",Vector) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        // One pause-aware clock drives the surface, hulls, sky and wind.
        float4 _ScenicTime;
        float4 _TownSignal;
        float4 _TownWeather;
        float4 _HarborBeam;
        float3 SceneryOffset(float3 p, float3 local, float pat, float4 data)
        {
            float t=_ScenicTime.x;
            if (pat==19)
            {
                float w=saturate((local.y-data.x)*data.y);
                float gust=sin(dot(p.xz,float2(.058,.033))-1.48*t);
                float flutter=sin(dot(p.xz,float2(.39,-.26))-2.7*t);
                float bend=data.z*w*w*(.22+.71*gust+.22*flutter);
                return float3(bend,-.11*abs(bend),bend*.47+.12*data.z*w*sin(.34*p.z-1.81*t));
            }
            if (pat==14 && data.w>0)
            {
                // Same two swells and handedness as HarborMotion.Height.
                float a=dot(p.xz,float2(.217,.117))-t*1.34;
                float b=dot(p.xz,float2(-.098,.31))-t*1.67;
                return float3(0,data.w*(.19*sin(a)+.105*sin(b)),0);
            }
            return float3(0,0,0);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ZTest [_ZTest]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_instancing
            #pragma shader_feature_local PLUSH_TINT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            // the pointer's opacity (see Properties): 1 for the plush itself
            float _Opacity;
            float _CabinFill;
            TEXTURE2D(_SceneryShade);
            SAMPLER(sampler_SceneryShade);
            float4 _ShadeFrame;

            TEXTURE2D_ARRAY(_WackyFabricArray);
            SAMPLER(sampler_WackyFabricArray);

            // The fabrics (FAB in fabric.js), in the order felt, knit, corduroy, terry, cotton weave, twill, fleece, burlap,
            // vinyl and satin. Each row is the metres per tile, the normal strength, the roughness and the sheen.
            static const float4 FabParams[10] =
            {
                float4(1.3, 0.85, 0.96, 0.55), float4(1.1, 1.25, 0.92, 0.45), float4(1.6, 1.0, 0.88, 0.42),
                float4(0.9, 1.0, 0.98, 0.75), float4(0.55, 0.8, 0.88, 0.35), float4(0.8, 0.8, 0.84, 0.35),
                float4(1.6, 0.45, 0.8, 1.0), float4(1.2, 1.2, 0.97, 0.2), float4(1.0, 0.0, 0.22, 0.0),
                float4(2.4, 0.35, 0.32, 0.35)
            };
            static const float FabSheenRough[10] = { 0.55, 0.45, 0.4, 0.6, 0.5, 0.45, 0.45, 0.7, 0.5, 0.25 };

            float4 _WackySkyLight, _WackyGroundLight;
            #define uNight (_WackyGroundLight.w)
            float4 _WackyHeadlight;
            float3 _WackyHeadForward, _WackyHeadUp;

            // Two overlapping pools from the player bumper. Compute on receiving surfaces
            // so the beam follows tilted pavement and illuminates vehicles in its path.
            float3 Headlight(float3 position, float3 normal)
            {
                float power = _WackyHeadlight.w>1.5 ? 1.22 : _WackyHeadlight.w * smoothstep(0.18, 0.94, uNight);
                if (power <= 0) return 0;
                float3 v = position - _WackyHeadlight.xyz;
                float z = dot(v, _WackyHeadForward);
                if (z <= 0 || z >= 70) return 0;
                float x = abs(dot(v, cross(_WackyHeadUp, _WackyHeadForward)));
                float y = dot(v, _WackyHeadUp);
                float width = 0.62 + 0.43 * z;
                float2 a = float2((x - 0.7) / width, (y + 0.078 * z) / (0.48 + 0.28 * z));
                float2 b = float2((x + 0.7) / width, a.y);
                float beams = exp2(-2.35 * dot(a, a)) + exp2(-2.35 * dot(b, b));
                float cutoff = 1 - smoothstep(0.025, 0.16, y / (z + 1));
                float falloff = (1 - smoothstep(34, 70, z)) / (1 + 0.0019 * z * z);
                float facing = saturate(dot(normal, -v * rsqrt(max(dot(v, v), 0.01))) * 4 + .08);
                return float3(1, .86, .62) * (1.22 * power * beams * cutoff * falloff * sqrt(facing));
            }

            // Set only on the town's road material. Centre.xyz is in Unity space, w is tyre radius.
            // Axes.xy is the horizontal right vector, zw the axle offsets. Match TownView.ContactLimit.
            float _CarContactCount;
            float _WackyPickup;
            float4 _CarContactCentre[4], _CarContactAxes[4];

            float RoadContact(float3 p)
            {
                float shade = 0.0;
                [loop] for (int i = 0; i < (int)_CarContactCount; ++i)
                {
                    float4 centre = _CarContactCentre[i];
                    float3 d = p - centre.xyz;
                    if (dot(d, d) > 25.0) continue;
                    float4 axle = _CarContactAxes[i];
                    float2 local = abs(float2(dot(d.xz, axle.xy), dot(d.xz, float2(-axle.y, axle.x))));
                    float2 under = local / (axle.zw + float2(0.68, 1.22));
                    float body = 1.0 - smoothstep(0.16, 1.18, dot(under, under));
                    float2 tyre = (local - axle.zw) / (centre.w * float2(0.96, 1.42));
                    float patch = 1.0 - smoothstep(0.0, 1.0, dot(tyre, tyre));
                    float height = 1.0 - smoothstep(0.18, 0.78, abs(d.y));
                    shade = max(shade, height * (0.44 * body + 0.49 * patch));
                }
                return 1.0 - shade;
            }

            // The town's contact shadows (fabric.js's uAOMap and uAOXform, set by TownView). The map is laid out in the game's
            // frame, where z is minus Unity's, so the texture coordinates are taken from (x, -z). A zero xform.z turns them off.
            TEXTURE2D(_TownAoMap);
            SAMPLER(sampler_TownAoMap);
            float4 _TownAoXform;

            // The instance colour of an instanced piece or gondola (fabric.js's instanceColor). Only the PLUSH_TINT material reads it.
            UNITY_INSTANCING_BUFFER_START(PlushInstance)
                UNITY_DEFINE_INSTANCED_PROP(float4, _PlushInstanceColour)
            UNITY_INSTANCING_BUFFER_END(PlushInstance)

            float PlushMod(float x, float y)
            {
                return x - y * floor(x / y);
            }

            float PlushHash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float SdRoundRect(float2 p, float2 b, float r)
            {
                float2 q = abs(p) - b + r;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            }

            // The tangent frame of plushTBN in fabric.js: built from the derivatives of the position and of the panel coordinates.
            // The columns of its rows are the tangent, the bitangent and the normal.
            float3x3 PlushTBN(float3 N, float3 p, float2 uv)
            {
                float3 dp1 = ddx(p), dp2 = ddy(p);
                float2 duv1 = ddx(uv), duv2 = ddy(uv);
                float3 dp2perp = cross(dp2, N), dp1perp = cross(N, dp1);
                float3 T = dp2perp * duv1.x + dp1perp * duv2.x;
                float3 B = dp2perp * duv1.y + dp1perp * duv2.y;
                float det = max(dot(T, T), dot(B, B));
                float sc = det == 0.0 ? 0.0 : rsqrt(det);
                return float3x3(T * sc, B * sc, N);
            }

            // A sewn crease along a line: d is the distance from the line (m), g points away from the line in panel space.
            void PlushCrease(inout float2 nT, inout float alb, inout float ao, float d, float2 g, float w, float depth, float aw)
            {
                float t = saturate(d / w);
                float fade = 1.0 - smoothstep(w * 0.6, w * 2.5, aw);
                nT -= g * 6.0 * t * (1.0 - t) * depth * fade;
                alb *= lerp(1.0, lerp(0.55, 1.0, smoothstep(0.0, w * 0.8, d)), fade);
                ao *= lerp(1.0, lerp(0.6, 1.0, smoothstep(0.0, w, d)), fade);
            }

            struct Attributes
            {
                UNITY_VERTEX_INPUT_INSTANCE_ID
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 colorOS : COLOR;
                float2 panelST : TEXCOORD0;
                float2 panelSize : TEXCOORD1;
                float4 fabric : TEXCOORD2;
                float4 pattern : TEXCOORD3;
                float4 tint : TEXCOORD4;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 colour : COLOR0;
                float2 st : TEXCOORD2;
                nointerpolation float2 pan : TEXCOORD3;
                nointerpolation float4 fab : TEXCOORD4;
                nointerpolation float4 pat : TEXCOORD5;
                float fogFactor : TEXCOORD6;     // the fog's amount at this vertex, as the scene's fog (render.js's scene.fog) gives it
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                VertexPositionInputs positions = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normals = GetVertexNormalInputs(IN.normalOS);
                positions.positionWS += SceneryOffset(positions.positionWS,IN.positionOS.xyz,IN.fabric.y,IN.pattern);
                positions.positionCS = TransformWorldToHClip(positions.positionWS);
                OUT.positionCS = positions.positionCS;
                OUT.fogFactor = ComputeFogFactor(positions.positionCS.z);
                OUT.positionWS = positions.positionWS;
                OUT.normalWS = normals.normalWS;
                OUT.colour = IN.colorOS;
                OUT.st = IN.panelST;
                OUT.pan = IN.panelSize;
                OUT.fab = IN.fabric;
                OUT.pat = IN.pattern;
                #if defined(PLUSH_TINT)
                    // The instanced pieces, as fabric.js has them. The instance colour tints the vertices whose tint is 1 or 3 (the
                    // rest have 0 or 2). A tint of 2 or 3 scales the panels with the instance's scale, and darkens the vertices near
                    // the pavement. The traffic light bulbs (pattern 15) take their phase from the instance colour's red.
                    float tint = round(IN.tint.x);
                    float4 inst = UNITY_ACCESS_INSTANCED_PROP(PlushInstance, _PlushInstanceColour);
                    float tf = tint > 1.5 ? tint - 2.0 : tint;
                    OUT.colour.rgb *= lerp(float3(1.0, 1.0, 1.0), inst.rgb, tf);
                    if (tint > 1.5)
                    {
                        float2 isc = float2(length(float3(UNITY_MATRIX_M[0][0], UNITY_MATRIX_M[1][0], UNITY_MATRIX_M[2][0])),
                                            length(float3(UNITY_MATRIX_M[0][1], UNITY_MATRIX_M[1][1], UNITY_MATRIX_M[2][1])));
                        OUT.st *= isc;
                        OUT.pan *= isc;
                        OUT.colour.rgb *= 0.62 + 0.38 * saturate((positions.positionWS.y - 0.25) / 1.4);
                    }
                    if ((int)(OUT.fab.y + 0.5) == 15) OUT.pat.z += inst.r * 18.0;
                #endif
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // The fabric under the panel: its texels give the albedo (red), the cavity (green) and the bump (blue and alpha).
                int fl = (int)(IN.fab.x + 0.5);
                float fsc = FabParams[fl].x * max(IN.fab.z / 16.0, 0.05);
                float4 fab = _WackyFabricArray.Sample(sampler_WackyFabricArray, float3(IN.st / fsc, (float)fl));
                float3 base = IN.colour.rgb;
                float alb = fab.r * 1.6;
                float2 nT = (fab.ba * 2.0 - 1.0) * FabParams[fl].y;
                float cav = fab.g;
                float rough = FabParams[fl].z * lerp(1.06, 0.94, cav);
                float sheenK = FabParams[fl].w;
                float ao = lerp(0.82, 1.0, cav);
                float3 emis = float3(0.0, 0.0, 0.0);
                int pat = (int)(IN.fab.y + 0.5);
                float2 st = IN.st;
                float2 P = IN.pan;

                if (pat == 14)
                {
                    // water: satin that ripples and drifts
                    // World-space waves cross the joins between river panels.
                    st=IN.positionWS.xz;
                    if(abs(IN.normalWS.y)<.55)
                        st=float2(IN.positionWS.x,IN.positionWS.y+_ScenicTime.x*3.4);
                    float2 w1 = st * 0.08 + float2(_ScenicTime.x * 0.05, _ScenicTime.x * 0.02);
                    float4 f2 = _WackyFabricArray.Sample(sampler_WackyFabricArray, float3(w1, 9.0));
                    float4 f3 = _WackyFabricArray.Sample(sampler_WackyFabricArray, float3(st * 0.13 - float2(_ScenicTime.x * 0.03, -_ScenicTime.x * 0.04), 9.0));
                    nT = ((f2.ba + f3.ba) - 1.0) * 0.55;
                    base *= 0.9 + (f2.g + f3.g) * 0.12;
                    alb = 1.0; rough = 0.2; sheenK = 0.25; cav = 0.5;
                }

                float aw = fwidth(st.x) + fwidth(st.y);
                float contact = 1.0;
                if (_ShadeFrame.w > .5)
                {
                    float2 parkUV=(float2(IN.positionWS.x,-IN.positionWS.z)-_ShadeFrame.xy)*_ShadeFrame.z;
                    float floorShade=SAMPLE_TEXTURE2D(_SceneryShade,sampler_SceneryShade,parkUV).r;
                    contact=lerp(floorShade,1,smoothstep(.12,4,IN.positionWS.y));
                }

                // the town's contact shadows, as fabric.js has them (before the pattern adds its own creases)
                if (_TownAoXform.z > 0.0)
                {
                    float2 aoUV = (float2(IN.positionWS.x, -IN.positionWS.z) - _TownAoXform.xy) * _TownAoXform.z;
                    float ga = SAMPLE_TEXTURE2D(_TownAoMap, sampler_TownAoMap, aoUV).r;
                    ao *= lerp(ga, 1.0, saturate((IN.positionWS.y - 0.15) / 3.0));
                }

                if (pat == 1)
                {
                    // windows: pat.xy the bay width and floor height, pat.z and pat.w the window's width and height fractions
                    float2 cell = IN.pat.xy;
                    float2 n = max(floor(P / cell), float2(1.0, 1.0));
                    float2 off = (P - n * cell) * 0.5;
                    float2 q = (st - off) / cell;
                    float2 ci = floor(q);
                    if (ci.x >= 0.0 && ci.y >= 0.0 && ci.x < n.x && ci.y < n.y)
                    {
                        float2 f = (frac(q) - float2(0.5, 0.46)) * cell;
                        float2 hs = float2(IN.pat.z * cell.x, IN.pat.w * cell.y) * 0.5;
                        float rr = min(hs.x, hs.y) * 0.35;
                        float sd = SdRoundRect(f, hs, rr);
                        float e = 0.02;
                        float2 gr = float2(SdRoundRect(f + float2(e, 0.0), hs, rr) - SdRoundRect(f - float2(e, 0.0), hs, rr),
                                           SdRoundRect(f + float2(0.0, e), hs, rr) - SdRoundRect(f - float2(0.0, e), hs, rr));
                        gr = normalize(gr + 1e-5);
                        float fw = 0.13;
                        float inWin = 1.0 - smoothstep(-aw, aw, sd);
                        float glass = 1.0 - smoothstep(-fw - aw, -fw + aw, sd);
                        float h = PlushHash(ci + float2(IN.pat.x * 3.1, P.x));
                        float3 frameCol = lerp(base, float3(1.0, 0.96, 0.88), 0.72);
                        float3 glassCol = lerp(float3(0.5, 0.7, 0.86), float3(0.62, 0.8, 0.92), h);
                        // little felt curtains in some windows
                        float cur = step(0.55, h) * (1.0 - smoothstep(hs.x * 0.42 - aw, hs.x * 0.42 + aw, hs.x - abs(f.x)));
                        float3 curCol = h > 0.8 ? float3(0.98, 0.62, 0.7) : h > 0.68 ? float3(0.99, 0.86, 0.45) : float3(0.6, 0.86, 0.72);
                        // the frame is a raised felt patch; the glass sits in it
                        float rim = 1.0 - smoothstep(0.0, 0.05, abs(sd));
                        float rimIn = 1.0 - smoothstep(0.0, 0.04, abs(sd + fw));
                        nT += gr * rim * 0.7 - gr * rimIn * 0.55;
                        base = lerp(base, frameCol, inWin);
                        base = lerp(base, lerp(glassCol, curCol, cur), glass);
                        alb = lerp(alb, lerp(1.0, alb, cur), glass);
                        nT = lerp(nT, nT * cur, glass * 0.9);
                        rough = lerp(rough, lerp(0.18, rough, cur), glass);
                        sheenK *= 1.0 - glass * (1.0 - cur);
                        float lit = step(0.42, frac(h * 7.13));
                        emis += glass * lit * uNight * lerp(float3(1.0, 0.72, 0.36), float3(1.0, 0.85, 0.6), h) * (cur > 0.5 ? 0.52 : 0.90) * lerp(0.65, 1.0, h);
                        // a stitched outline round the frame
                        float sd2 = abs(sd + fw * 0.45);
                        float sl = 0.16;
                        float along = abs(gr.x) > abs(gr.y) ? f.y : f.x;
                        float dash = step(0.35, frac(along / sl));
                        float th = (1.0 - smoothstep(0.016, 0.016 + aw, sd2)) * dash * (1.0 - smoothstep(0.03, 0.08, aw));
                        base = lerp(base, float3(1.0, 0.98, 0.92), th * 0.8 * (1.0 - glass));
                    }
                }
                else if (pat == 2)
                {
                    // stripes: pat.x the stripe width, pat.yzw the second colour
                    float sw = IN.pat.x;
                    float fx = frac(st.x / (2.0 * sw));
                    float w = fwidth(st.x) / (2.0 * sw);
                    float m = smoothstep(0.5 - w, 0.5 + w, fx) * (1.0 - smoothstep(1.0 - w, 1.0, fx));
                    base = lerp(base, IN.pat.yzw, m);
                    float dd = min(fx, abs(fx - 0.5)) * 2.0 * sw;
                    float dd2 = (1.0 - fx) * 2.0 * sw;
                    dd = min(dd, dd2);
                    float2 g = float2(frac(st.x / sw) < 0.5 ? 1.0 : -1.0, 0.0);
                    PlushCrease(nT, alb, ao, dd, g, 0.05, 0.6, aw);
                }
                else if (pat == 3 || pat == 13)
                {
                    // quilting (3) and patchwork fields (13): pat.x the diamond size
                    float q = IN.pat.x;
                    float a = (st.x + st.y) / q;
                    float b = (st.x - st.y) / q;
                    float ua = frac(a), ub = frac(b);
                    float da = min(ua, 1.0 - ua) * q * 0.7071;
                    float db = min(ub, 1.0 - ub) * q * 0.7071;
                    float2 ga = float2(0.7071, 0.7071) * (ua < 0.5 ? 1.0 : -1.0);
                    float2 gb = float2(0.7071, -0.7071) * (ub < 0.5 ? 1.0 : -1.0);
                    float d = min(da, db);
                    float2 g = da < db ? ga : gb;
                    float puff = q * 0.22;
                    float t = saturate(d / puff);
                    nT -= g * (1.0 - t) * 0.9 * (1.0 - smoothstep(q * 0.1, q * 0.4, aw));
                    ao *= lerp(0.65, 1.0, smoothstep(0.0, puff * 0.6, d));
                    alb *= lerp(0.72, 1.0, smoothstep(0.0, puff * 0.5, d));
                    if (pat == 13)
                    {
                        float h = PlushHash(floor(float2(a, b)));
                        float3 c1 = float3(0.5, 0.72, 0.36), c2 = float3(0.72, 0.8, 0.38);
                        float3 c3 = float3(0.9, 0.8, 0.45), c4 = float3(0.42, 0.62, 0.4);
                        base *= h < 0.3 ? c1 : h < 0.55 ? c2 : h < 0.75 ? c3 : c4;
                    }
                    float along = da < db ? b : a;
                    float th = (1.0 - smoothstep(0.02, 0.02 + aw, d)) * step(0.4, frac(along * q / 0.2)) * (1.0 - smoothstep(0.03, 0.1, aw));
                    base = lerp(base, float3(1.0, 0.96, 0.86), th * 0.7);
                }
                else if (pat == 4)
                {
                    // felt bricks: pat.xy the brick size, pat.z the tone variation
                    float2 bs = IN.pat.xy;
                    float row = floor(st.y / bs.y);
                    float2 q = float2(st.x / bs.x + PlushMod(row, 2.0) * 0.5, st.y / bs.y);
                    float2 ci = floor(q);
                    float2 f = frac(q);
                    float h = PlushHash(ci + 3.7);
                    base *= 1.0 + (h - 0.5) * IN.pat.z;
                    float dx = min(f.x, 1.0 - f.x) * bs.x;
                    float dy = min(f.y, 1.0 - f.y) * bs.y;
                    float2 g = dx < dy ? float2(f.x < 0.5 ? 1.0 : -1.0, 0.0) : float2(0.0, f.y < 0.5 ? 1.0 : -1.0);
                    PlushCrease(nT, alb, ao, min(dx, dy), g, 0.06, 0.8, aw);
                }
                else if (pat == 5)
                {
                    // roof shingles (felt scallops): pat.xy the scallop size, pat.z the tone variation
                    float2 ss = IN.pat.xy;
                    float row = floor(st.y / ss.y);
                    float x = st.x / ss.x + PlushMod(row, 2.0) * 0.5;
                    float2 ci = float2(floor(x), row);
                    float2 f = float2(frac(x) - 0.5, frac(st.y / ss.y));
                    float h = PlushHash(ci + 9.1);
                    base *= 1.0 + (h - 0.5) * IN.pat.z;
                    // the scallop's bottom edge is a half circle; d is the distance above it
                    float edge = 0.5 - sqrt(max(0.0, 0.25 - f.x * f.x));
                    float d = (f.y - edge) * ss.y;
                    float sh = smoothstep(0.0, ss.y * 0.45, d);
                    alb *= lerp(0.62, 1.0, sh);
                    ao *= lerp(0.55, 1.0, sh);
                    nT += float2(f.x * 0.5, -1.0) * (1.0 - smoothstep(0.0, ss.y * 0.25, d)) * 0.6;
                }
                else if (pat == 6)
                {
                    // polka dots: pat.x the spacing, pat.y the radius
                    float2 q = st / IN.pat.x;
                    float2 f = (frac(q) - 0.5) * IN.pat.x;
                    float d = length(f) - IN.pat.y;
                    float m = 1.0 - smoothstep(-aw, aw, d);
                    base = lerp(base, float3(1.0, 0.97, 0.9), m);
                    nT += normalize(f + 1e-5) * (1.0 - smoothstep(0.0, 0.03, abs(d))) * 0.5;
                }
                else if (pat == 7)
                {
                    // a car window: the inset margins pat.x (sides), pat.y (bottom), pat.z (top) and the corner radius pat.w
                    float2 lo = float2(IN.pat.x, IN.pat.y);
                    float2 hi = P - float2(IN.pat.x, IN.pat.z);
                    float2 c = (lo + hi) * 0.5;
                    float2 hs = max((hi - lo) * 0.5, float2(0.01, 0.01));
                    float sd = SdRoundRect(st - c, hs, min(IN.pat.w, min(hs.x, hs.y)));
                    float g = 1.0 - smoothstep(-aw, aw, sd);
                    float glint = smoothstep(0.08, 0.0, abs((st.x - c.x) * 0.6 + (st.y - c.y) - hs.y * 0.2)) * 0.5;
                    base = lerp(base, float3(0.6, 0.78, 0.9) + glint, g);
                    rough = lerp(rough, 0.15, g);
                    sheenK *= 1.0 - g;
                    nT *= 1.0 - g * 0.9;
                    float rim = 1.0 - smoothstep(0.0, 0.035, abs(sd));
                    float2 e = float2(0.01, 0.0);
                    float2 gr = normalize(float2(SdRoundRect(st - c + e.xy, hs, IN.pat.w) - SdRoundRect(st - c - e.xy, hs, IN.pat.w),
                                                 SdRoundRect(st - c + e.yx, hs, IN.pat.w) - SdRoundRect(st - c - e.yx, hs, IN.pat.w)) + 1e-5);
                    nT -= gr * rim * 0.6;
                }
                else if (pat == 8)
                {
                    // Keep corduroy up close. Fade the ribs with footprint before applying the painted markings.
                    float rib = lerp(0.50, 0.09, smoothstep(0.025, 0.20, aw));
                    alb = lerp(0.98, alb, rib);
                    nT *= rib;
                    ao *= rcp(lerp(0.82, 1.0, cav)) * lerp(0.94, lerp(0.82, 1.0, cav), rib);
                    sheenK *= 0.60;
                    contact = RoadContact(IN.positionWS);

                    // road markings: st is (along, across), P is (length, width); pat.x and pat.y the crosswalks at the start and
                    // the end, pat.z the centre line (0 none, 1 dashed, 2 double yellow), pat.w the stop lines
                    float L = P.x;
                    float W = P.y;
                    float a = st.x;
                    float c = st.y;
                    float mk = 0.0;
                    float3 mc = float3(0.97, 0.95, 0.9);
                    bool cwS = IN.pat.x > 0.5 && a < 3.4;
                    bool cwE = IN.pat.y > 0.5 && a > L - 3.4;
                    float edgeA = aw * 0.5;
                    if (cwS || cwE)
                    {
                        float aa = cwS ? a : L - a;
                        float inA = smoothstep(0.5 - edgeA, 0.5 + edgeA, aa) * (1.0 - smoothstep(3.0 - edgeA, 3.0 + edgeA, aa));
                        float sx = frac((c - 0.6) / 1.15);
                        float inS = smoothstep(0.0, 0.04, sx) * (1.0 - smoothstep(0.52, 0.56, sx)) * step(0.6, c) * step(c, W - 0.6);
                        mk = inA * inS;
                    }
                    else
                    {
                        if (IN.pat.z > 1.5)
                        {
                            float dd = min(abs(c - W * 0.5 - 0.17), abs(c - W * 0.5 + 0.17));
                            mk = 1.0 - smoothstep(0.08 - edgeA, 0.08 + edgeA, dd);
                            mc = float3(0.99, 0.78, 0.22);
                        }
                        else if (IN.pat.z > 0.5)
                        {
                            float dd = abs(c - W * 0.5);
                            mk = (1.0 - smoothstep(0.11 - edgeA, 0.11 + edgeA, dd)) * step(0.45, frac(a / 4.2 + 0.1));
                        }
                        if (IN.pat.w > 0.5)
                        {
                            float s1 = step(3.5, a) * step(a, 4.0) * step(c, W * 0.5 - 0.3) * step(0.5, c);
                            float s2 = step(L - 4.0, a) * step(a, L - 3.5) * step(W * 0.5 + 0.3, c) * step(c, W - 0.5);
                            mk = max(mk, max(s1, s2));
                        }
                        float edgeL = min(abs(c - 0.55), abs(c - (W - 0.55)));
                        mk = max(mk, 1.0 - smoothstep(0.07 - edgeA, 0.07 + edgeA, edgeL));
                    }
                    base = lerp(base, mc, mk);
                    alb = lerp(alb, 0.95 + cav * 0.1, mk);
                    rough = lerp(rough, 0.95, mk);
                    ao *= lerp(1.0, 1.05, mk);
                }
                else if (pat == 9)
                {
                    // plaza cobbles: felt discs, pat.x the spacing
                    float2 q = st / IN.pat.x;
                    float2 r = float2(q.x + PlushMod(floor(q.y), 2.0) * 0.5, q.y);
                    float2 ci = floor(r);
                    float2 f = (frac(r) - 0.5) * IN.pat.x;
                    float h = PlushHash(ci + 1.3);
                    float d = length(f) - IN.pat.x * 0.44;
                    base *= 0.88 + h * 0.24;
                    base = lerp(base, base * float3(1.08, 0.94, 0.9), step(0.75, h));
                    PlushCrease(nT, alb, ao, max(-d, 0.0), -normalize(f + 1e-5), 0.12, 0.9, aw);
                    alb *= lerp(0.7, 1.0, smoothstep(0.0, 0.05, -d));
                }
                else if (pat == 11)
                {
                    // checker flag cloth: pat.x the square size
                    float2 q = floor(st / IN.pat.x);
                    float m = PlushMod(q.x + q.y, 2.0);
                    base = lerp(float3(0.1, 0.1, 0.1), float3(0.97, 0.97, 0.97), m);
                }
                else if (pat == 12)
                {
                    // a clock face that tells the time from the scene's clock
                    float2 c = P * 0.5;
                    float2 f = st - c;
                    float R = min(P.x, P.y) * 0.46;
                    float r = length(f);
                    float face = 1.0 - smoothstep(R - aw, R + aw, r);
                    base = lerp(base, float3(1.0, 0.97, 0.88), face);
                    float ang = atan2(f.x, f.y);
                    float tick = step(abs(frac(ang / 6.28318 * 12.0 + 0.5) - 0.5), 0.05) * step(R * 0.78, r) * step(r, R * 0.92);
                    float tm = _Time.y / 60.0;
                    float hm = frac(tm);
                    float hh = frac(tm / 12.0);
                    float aM = hm * 6.28318;
                    float aH = hh * 6.28318;
                    float2 dM = float2(sin(aM), cos(aM));
                    float2 dH = float2(sin(aH), cos(aH));
                    float lM = dot(f, dM);
                    float lH = dot(f, dH);
                    float hand = max(step(abs(f.x * dM.y - f.y * dM.x), 0.07) * step(-0.1, lM) * step(lM, R * 0.8),
                                     step(abs(f.x * dH.y - f.y * dH.x), 0.11) * step(-0.1, lH) * step(lH, R * 0.55));
                    hand = max(hand, 1.0 - step(0.18, r));
                    base = lerp(base, float3(0.15, 0.12, 0.2), max(tick, hand) * face);
                    PlushCrease(nT, alb, ao, abs(r - R), (r > R ? 1.0 : -1.0) * normalize(f + 1e-5), 0.1, 0.8, aw);
                    emis += face * (1.0 - max(tick, hand)) * uNight * float3(1.0, 0.9, 0.6) * 0.8;
                }
                else if (pat == 15)
                {
                    // a traffic light bulb: pat.x is 0 for east-west and 1 for north-south, pat.y is 0 red, 1 amber, 2 green,
                    // and pat.z is the phase offset
                    float halfCycle=max(_TownSignal.w, 1.0);
                    float ph=PlushMod(_TownSignal.x+IN.pat.z+step(.5,IN.pat.x)*halfCycle,2.0*halfCycle);
                    float active=ph < _TownSignal.y ? 2.0 : (ph < _TownSignal.z ? 1.0 : 0.0);
                    float lit=1.0-step(.5,abs(IN.pat.y-active));
                    float3 lc = IN.pat.y < 0.5 ? float3(1.0, 0.12, 0.08) : (IN.pat.y < 1.5 ? float3(1.0, 0.65, 0.05) : float3(0.15, 1.0, 0.35));
                    base = lerp(lc * 0.045, lc, lit);
                    emis += lc * lit * 2.4;
                    rough = 0.25;
                    sheenK = 0.0;
                    nT *= 0.2;
                }
                else if (pat == 16)
                {
                    // a lamp glows always (pat.x) and more at night (pat.y)
                    emis += base * (IN.pat.x + uNight * IN.pat.y);
                    rough = 0.2;
                    sheenK = 0.0;
                    nT *= 0.3;
                }
                else if (pat == 17)
                {
                    // a sewing button: the centre is pat.z, the holes sit at +-pat.x, and the hole radius is pat.y
                    float2 f = st - float2(IN.pat.z, IN.pat.z);
                    float R = IN.pat.z;
                    float d = length(abs(f) - float2(IN.pat.x, IN.pat.x)) - IN.pat.y;
                    float hole = 1.0 - smoothstep(-aw, aw, d);
                    float rimD = abs(length(f) - R * 0.8);
                    nT += normalize(f + 1e-5) * (1.0 - smoothstep(0.0, R * 0.08, rimD)) * 0.8 * sign(length(f) - R * 0.8);
                    float l1 = abs(f.x - f.y) * 0.7071;
                    float l2 = abs(f.x + f.y) * 0.7071;
                    float thr = (1.0 - smoothstep(IN.pat.y * 0.35, IN.pat.y * 0.35 + aw, min(l1, l2))) * step(max(abs(f.x), abs(f.y)), IN.pat.x);
                    base = lerp(base, base * 0.18, hole);
                    base = lerp(base, float3(1.0, 0.96, 0.88), thr);
                    rough = lerp(0.3, 0.7, thr);
                    sheenK = 0.0;
                }
                else if (pat == 18)
                {
                    // a police lamp that flashes red and blue (pat.x is 1 for blue), pat.y its glow
                    float on = step(0.5, frac(_Time.y * 2.2 + IN.pat.x * 0.5));
                    float3 lc = IN.pat.x > 0.5 ? float3(0.15, 0.35, 1.0) : float3(1.0, 0.12, 0.1);
                    base = lerp(lc * 0.3, lc, on);
                    emis += lc * on * 3.0 * IN.pat.y;
                    rough = 0.2;
                    sheenK = 0.0;
                }
                // pattern 10 (the shop sign) needs the sign atlas, which is not ported yet, so its panels show their fabric

                // the seams: sewn panel edges, and the decorative top-stitching of some of them
                int sm = (int)(IN.fab.w + 0.5);
                if (sm > 0)
                {
                    float dS = P.x > 0.0 ? min(st.x, P.x - st.x) : 1e4;
                    float dT = P.y > 0.0 ? min(st.y, P.y - st.y) : 1e4;
                    bool useS = dS < dT;
                    float d = min(dS, dT);
                    float2 g = useS ? float2(st.x < P.x * 0.5 ? 1.0 : -1.0, 0.0) : float2(0.0, st.y < P.y * 0.5 ? 1.0 : -1.0);
                    float pmin = min(P.x > 0.0 ? P.x : 1e4, P.y > 0.0 ? P.y : 1e4);
                    float sc = clamp(pmin / 5.0, 0.35, 1.8);
                    if (sm != 3) PlushCrease(nT, alb, ao, d, g, 0.1 * sc, 0.9, aw);
                    if (sm >= 2)
                    {
                        float inset = 0.17 * sc;
                        float tw = 0.026 * sc;
                        float sl = 0.24 * sc;
                        float along = useS ? st.y : st.x;
                        float across = abs(d - inset);
                        float fa = frac(along / sl);
                        float dash = smoothstep(0.05, 0.12, fa) * (1.0 - smoothstep(0.6, 0.67, fa));
                        float th = 1.0 - smoothstep(tw * 0.7, tw * 1.3 + aw * 0.5, across);
                        float vis = 1.0 - smoothstep(sl * 0.12, sl * 0.45, aw);
                        float stitch = th * dash * vis;
                        nT += g * sign(d - inset) * stitch * 0.7 * clamp(across / tw, 0.0, 1.0);
                        float3 stitchCol = sm == 3 ? float3(0.2, 0.16, 0.14) : lerp(float3(1.0, 0.95, 0.85), base, 0.15);
                        base = lerp(base, stitchCol, stitch * 0.92);
                        alb = lerp(alb, 1.0, stitch);
                        rough = lerp(rough, 0.75, stitch);
                        ao = lerp(ao, 1.0, stitch);
                    }
                }

                // the colour: the albedo, the bumped normal, and the lighting
                float3 albedo = base * alb;
                // The same snowline as DriveWeather. Keep separate paint strips readable.
                if((pat==8 || pat==20) && _TownWeather.x>.001)
                {
                    float2 p=IN.positionWS.xz;
                    float ice=smoothstep(198,290,IN.positionWS.y);
                    float swirls=sin(p.x*.92+sin(p.y*.68))*cos(p.y*.41+p.x*.72);
                    float pooling=smoothstep(-.65,.74,swirls);
                    float wet=_TownWeather.x*(1-ice);
                    float frost=_TownWeather.x*ice;
                    albedo*=1-wet*(.19+.17*pooling);
                    albedo=lerp(albedo,float3(.66,.77,.86),frost*(.45+.25*pooling));
                    rough=lerp(rough,.20,wet*(.52+.44*pooling));
                    rough=lerp(rough,.69,frost);
                    float grazing=1-saturate(abs(normalize(GetWorldSpaceViewDir(IN.positionWS)).y));
                    emis+=float3(.053,.077,.108)*wet*pooling*grazing*grazing;
                }
                float3 plushNT = normalize(float3(nT, 1.0));
                float plushRough = clamp(rough, 0.05, 1.0);
                float sheenRough = clamp(FabSheenRough[fl], 0.07, 1.0);
                float3 sheen = sheenK * lerp(albedo, float3(1.0, 1.0, 1.0), 0.3);

                float3 N = normalize(IN.normalWS);
                float3 bumped = normalize(mul(plushNT, PlushTBN(N, IN.positionWS, IN.st)));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = mainLight.direction;
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float wrap = saturate((dot(bumped, L) + 0.3) / 1.3);
                float sun = wrap * mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                float3 sunLight = mainLight.color * sun;
                // Broad forms follow the sky and ground, while the weave only perturbs the direct light.
                // Keep the previous fill for standalone previews without a SkyView.
                float3 hemi = lerp(_WackyGroundLight.rgb, _WackySkyLight.rgb, saturate(0.5 + 0.5 * N.y));
                float3 sky = lerp(float3(0.28, 0.28, 0.31), hemi, _WackySkyLight.w);
                float3 diffuse = albedo * (sunLight * lerp(1.0, ao, 0.5) + sky * ao);

                // a soft highlight, which only the smoother fabrics (the vinyl and the satin) show
                float gloss = 1.0 - plushRough;
                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(bumped, H)), exp2(2.0 + 6.0 * gloss)) * gloss * gloss * 0.3;
                float3 specular = mainLight.color * spec * mainLight.distanceAttenuation * mainLight.shadowAttenuation;

                // the sheen: a rim of light at grazing angles, on the fabrics that have one
                float fresnel = pow(1.0 - saturate(dot(bumped, V)), lerp(2.0, 5.0, sheenRough));
                float3 sheenTerm = sheen * fresnel * (sky * ao + sunLight * 0.5);

                // the fog goes over the lit colour, as three.js's fog does over a lit material; the alpha is the opacity (1 for the plush)
                // URP's MixFog takes and returns the three colour channels, so the fog goes on the colour and the alpha is added after
                // A small lift for the collectible only. Hub buttons keep their natural shading.
                emis += albedo * _WackyPickup * (0.17 + 0.58 * uNight);
                diffuse += albedo * Headlight(IN.positionWS, N) * lerp(0.7, 1, ao);
                if (pat==14)
                {
                    float2 p=IN.positionWS.xz;
                    if(abs(N.y)<.55) p=st;
                    float t=_ScenicTime.x;
                    float a=sin(p.y*2.6+sin(p.x*.94+t)+t*1.8);
                    float b=cos(p.x*1.13-t*.9+sin(p.y*.98-t));
                    float ripple=sin(p.y*6.8+p.x*.63+t*2.7+a+b);
                    float2 slope=0;
                    if (IN.pat.w>0)
                    {
                        float2 u=float2(.217,.117),v=float2(-.098,.31);
                        slope=IN.pat.w*(u*.19*cos(dot(p,u)-t*1.34)+v*.105*cos(dot(p,v)-t*1.67));
                    }
                    float3 waveN=normalize(N+float3(.082*b-slope.x,0,.14*a+.065*ripple-slope.y));
                    float3 reflection=reflect(-V,waveN);
                    float rim=pow(1-saturate(dot(V,waveN)),3);
                    float glint=pow(saturate(dot(waveN,H)),155);
                    float foam=smoothstep(.78,.98,ripple)*smoothstep(.44,1.45,a+b);
                    float3 skyReflection=sky*lerp(float3(.45,1.19,1.66),float3(1.05,1.62,2.1),saturate(reflection.y*3));
                    diffuse=lerp(diffuse*(.93+.10*a+.06*b),skyReflection,.16+.52*rim);
                    specular+=glint*mainLight.color*mainLight.shadowAttenuation*1.85;
                    diffuse+=foam*(sky+sunLight*.62)*float3(.53,.89,.89);
                    if (IN.pat.w>0)
                    {
                        float crest=smoothstep(.08,.265,IN.positionWS.y+1.5);
                        float sparkle=smoothstep(.64,.99,ripple)*smoothstep(-.3,.8,a+b);
                        diffuse+=float3(.34,.86,.88)*(sky+sunLight*.45)*(.2*crest+sparkle*.8);
                        diffuse*=.93+.15*crest;
                        if(_HarborBeam.w>0)
                        {
                            float2 fromTower=p-float2(1800,0);
                            float range=dot(fromTower,_HarborBeam.xz);
                            float crossDist=abs(dot(fromTower,float2(-_HarborBeam.z,_HarborBeam.x)));
                            float band=(1-smoothstep(2,16+.09*max(range,0),crossDist));
                            band*=smoothstep(0,64,range)*(1-smoothstep(150,245,range));
                            emis+=float3(1,.72,.28)*band*(.13+.66*sparkle+.12*crest);
                        }
                    }
                    if(abs(N.y)<.55)
                    {
                        float fiberWave=sin(p.x*5.2+.54*sin(p.y*.83)+.3*sin(p.x*17.1+p.y*.34));
                        float surge=smoothstep(.48,.94,sin(p.y*1.1+sin(p.x*4)+t*2.7));
                        float mist=saturate(.32+.31*fiberWave+.12*sin(p.x*15+p.y*.42)+.22*surge);
                        diffuse=lerp(float3(.03,.42,.61),float3(.82,.98,1),mist)*(1-.85*uNight);
                        specular*=.22;
                    }
                }
                if(_HarborBeam.w>0)
                {
                    float3 toSurface=IN.positionWS-float3(1800,35,0);
                    float along=dot(toSurface,_HarborBeam.xyz);
                    float offAxis=length(toSurface-along*_HarborBeam.xyz);
                    float cone=1-smoothstep(.035,.115,offAxis/max(along,1));
                    float strength=smoothstep(4,10,along)*(1-smoothstep(90,226,along));
                    diffuse+=albedo*float3(2.1,1.63,.87)*cone*strength*saturate(.23-dot(N,_HarborBeam.xyz));
                }
                if(_CabinFill>.5)
                {
                    // Soft light from the windscreen and local footwell lamps.
                    float weave=clamp((fab.r-.5)*.68,-.23,.19);
                    float key=.32+.22*saturate(N.y)+.15*saturate(dot(N,V));
                    diffuse=diffuse*.52+albedo*key*lerp(1,.50,uNight)*(1+weave);
                    specular*=.53;
                }
                half3 litRgb = half3((diffuse + specular + sheenTerm) * contact + emis);
                return half4(MixFog(litRgb, half(IN.fogFactor)), half(_Opacity));
            }
            ENDHLSL
        }

        // The plush casts the sun's shadow, so its own shadow is drawn from the same geometry.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            // the sun's direction, which URP sets for the shadow pass of a directional light
            float3 _LightDirection;

            struct ShadowAttributes
            {
                UNITY_VERTEX_INPUT_INSTANCE_ID
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 fabric : TEXCOORD2;
                float4 pattern : TEXCOORD3;
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
            };

            ShadowVaryings ShadowVert(ShadowAttributes IN)
            {
                ShadowVaryings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                positionWS += SceneryOffset(positionWS,IN.positionOS.xyz,IN.fabric.y,IN.pattern);
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                OUT.positionCS = positionCS;
                return OUT;
            }

            half4 ShadowFrag(ShadowVaryings IN) : SV_TARGET
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
