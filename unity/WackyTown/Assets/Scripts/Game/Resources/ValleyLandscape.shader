Shader "WackyTown/Valley Landscape"
{
    Properties
    {
        [HideInInspector] _SceneryShade("Contact",2D)="white"{}
        [HideInInspector] _ShadeFrame("Bounds",Vector)=(0,0,0,0)
        [HideInInspector] _Alpine("Alpine",Float)=0
        [HideInInspector] _Control("Control", 2D) = "red" {}
        [HideInInspector] _Splat0("Layer", 2D) = "white" {}
        [HideInInspector] _TerrainHolesTexture("Holes", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-100" "RenderPipeline"="UniversalPipeline" "TerrainCompatible"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_SceneryShade);
            SAMPLER(sampler_SceneryShade);
            float _Alpine;
            float4 _TownWeather;
            float4 _ShadeFrame;
            float4 _WackySkyLight, _WackyGroundLight, _WackyHeadlight;
            float3 _WackyHeadForward, _WackyHeadUp;
            struct V { float4 p:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float fog:TEXCOORD2; };
            V Vert(float3 p:POSITION, float3 n:NORMAL)
            {
                V o;
                o.world=TransformObjectToWorld(p);
                o.p=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(n);
                o.fog=ComputeFogFactor(o.p.z);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float3 n=normalize(i.n);
                float2 p=i.world.xz;
                float2 q=p+float2(3.5*sin(.055*p.y+.03*p.x),4*sin(.046*p.x+.013*p.y));
                float2 grid=float2(.96*q.x+.28*q.y,.96*q.y-.28*q.x)/float2(38,27);
                float2 cell=floor(grid);
                float r=frac(sin(dot(cell,float2(45.12,75.64)))*147.3);
                float3 field=lerp(float3(.09,.35,.11),float3(.47,.66,.13),r);
                if(r>.81) field=float3(.94,.55,.105);
                if(r<.14) field=float3(.17,.53,.27);
                float2 f=abs(frac(grid)-.5);
                float2 d=(.5-f)*float2(38,27);
                float edge=min(d.x,d.y);
                float aa=max(.02,.95*length(fwidth(q)));
                float stitch=1-smoothstep(.025,.055+aa,abs(edge-.23));
                float dash=step(.3,frac((d.x<d.y?q.y:q.x)*1.42));
                field*=.86+.14*smoothstep(.05,.95,edge);
                field+=.23*stitch*dash*saturate(1-aa);
                field*=1+.055*sin(q.x*4+q.y)*saturate(1-aa);
                float yarn=sin(p.x*66)*sin(p.y*65);
                field*=1+.13*yarn*saturate(1-aa*9);
                field=lerp(float3(.55,.42,.16),field,smoothstep(-1.4,.15,i.world.y));
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                float3 fill=lerp(_WackyGroundLight.rgb,_WackySkyLight.rgb,saturate(n.y*.5+.5));
                float3 light=fill+sun.color*saturate(.22+.78*dot(n,sun.direction))*sun.shadowAttenuation*sun.distanceAttenuation;
                float2 uv=(float2(p.x,-p.y)-_ShadeFrame.xy)*_ShadeFrame.z;
                float ao=SAMPLE_TEXTURE2D(_SceneryShade,sampler_SceneryShade,uv).r;
                float mottling=sin(q.x*.74+cos(q.y*.82))*sin(q.y*1.17+sin(q.x*1.31));
                field*=1+.052*mottling;
                field=lerp(field,float3(.22,.38,.09),saturate((1-n.y)*1.25));
                light*=lerp(float3(.13,.25,.40),float3(1,1,1),ao*ao);
                if(_Alpine>.5)
                {
                    float height=i.world.y*(_Alpine>1.5?.224:1.0);
                    float3 fir=lerp(float3(.035,.18,.095),float3(.28,.50,.115),r);
                    float3 granite=lerp(float3(.12,.134,.19),float3(.36,.36,.42),r);
                    float cliff=max(1-smoothstep(.62,.91,n.y),smoothstep(61,101,height));
                    float frost=smoothstep(98,110,height+7*sin(p.x*.075)+9*n.y);
                    field=lerp(lerp(fir,granite,cliff),float3(.86,.92,.94),frost);
                    field*=.83+.17*smoothstep(.09,.67,edge)+.044*mottling;
                    field+=.15*stitch*dash*saturate(1-aa);
                    field=lerp(float3(.21,.19,.13),field,smoothstep(-1.6,1,height));
                }
                // A woven sandstone gradient. Follow world elevation across both tiles.
                if(p.x>610)
                {
                    float strata=i.world.y+1.7*sin(.043*p.x)+2.4*sin(.033*p.y+.015*p.x);
                    float band=frac(strata/11);
                    float3 rock=lerp(float3(.35,.072,.058),float3(.84,.26,.108),smoothstep(.1,.88,band));
                    rock=lerp(rock,float3(.95,.54,.21),1-smoothstep(.035,.11,abs(band-.81)));
                    float3 sand=lerp(float3(.62,.32,.125),float3(.99,.68,.34),smoothstep(1420,1584,p.x));
                    float3 coast=lerp(rock,sand,smoothstep(.58,.96,n.y));
                    coast*=.98+.06*mottling+.11*yarn*saturate(1-aa*9);
                    field=lerp(field,coast,smoothstep(610,751,p.x));
                }
                float cover=smoothstep(198,290,i.world.y)*_TownWeather.x*smoothstep(.34,.92,n.y);
                field=lerp(field*(1-.15*_TownWeather.x),float3(.79,.87,.95),cover*.83);
                float3 v=i.world-_WackyHeadlight.xyz;
                float z=dot(v,_WackyHeadForward);
                float beam=_WackyHeadlight.w>1.5 ? 1.22 : _WackyHeadlight.w*smoothstep(.18,.94,_WackyGroundLight.w);
                if(z>0 && z<70 && beam>0)
                {
                    float x=dot(v,cross(_WackyHeadUp,_WackyHeadForward));
                    float y=dot(v,_WackyHeadUp)+.078*z;
                    float2 a=float2(x/(1+.43*z),y/(.48+.28*z));
                    light+=float3(1,.86,.62)*beam*exp2(-2.35*dot(a,a))*(1-smoothstep(34,70,z))/(1+.0019*z*z);
                }
                return half4(MixFog(field*light,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    Fallback "Universal Render Pipeline/Terrain/Lit"
}
