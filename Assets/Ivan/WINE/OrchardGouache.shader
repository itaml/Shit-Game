Shader "Sunpress/Orchard gouache"
{
    Properties
    {
        [MainColor] _BaseColor("Pigment",Color)=(1,1,1,1)
        _Brush("Brush strength",Range(0,1.5))=0.92
        _Scale("Brush size",Range(0.25,3))=1
        _Smoothness("Glaze",Range(0,1))=0.16
        [HideInInspector] _Dabs("Dry brush",2D)="gray"{}
        [HideInInspector] _Kind("Surface",Float)=0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _Brush, _Scale, _Smoothness, _Kind;
        CBUFFER_END
        struct Vertex
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex PaintVertex
            #pragma fragment PaintFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            TEXTURE2D(_Dabs);
            SAMPLER(sampler_Dabs);
            struct Fragment
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 canvas : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half3 weights : TEXCOORD3;
            };
            Fragment PaintVertex(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Fragment o;
                o.world=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normalOS);
                // Object axes keep paint on the barrow and the held basket when turning.
                float3x3 model=(float3x3)GetObjectToWorldMatrix();
                float3 size=float3(length(model._m00_m10_m20),length(model._m01_m11_m21),length(model._m02_m12_m22));
                o.canvas=v.positionOS.xyz*size/max(_Scale,0.01);
                half3 w=v.normalOS*v.normalOS;
                o.weights=w*w;
                return o;
            }
            half3 marks(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_Dabs,sampler_Dabs,uv).rgb-0.5;
            }
            half3 wash(float3 p,half3 weights)
            {
                return marks(p.zy)*weights.x+marks(p.xz)*weights.y+marks(p.xy)*weights.z;
            }
            half4 PaintFragment(Fragment i):SV_Target
            {
                float3 ray=i.world-_WorldSpaceCameraPos;
                half3 view=-normalize(ray);
                half3 n=normalize(i.normal);
                half3 base=_BaseColor.rgb;
                if(_Kind==4)
                {
                    float3 dir=-view;
                    half up=saturate(dir.y);
                    half3 sky=lerp(half3(.94,.88,.67),half3(.29,.72,.90),smoothstep(-.075,.26,up));
                    sky=lerp(sky,half3(.065,.35,.72),smoothstep(.16,.88,up));
                    half light=saturate(dot(dir,normalize(float3(.65,.48,-.6))));
                    sky+=half3(.34,.21,.08)*pow(light,14);
                    sky+=marks(i.world.xz*.018+i.world.y*.027).r*.035;
                    return half4(sky,1);
                }
                half3 w=i.weights/max(.001,dot(i.weights,half3(1,1,1)));
                bool leaves=_Kind==1;
                bool cloud=_Kind==3;
                float3 p=i.canvas*(cloud?.065:leaves?.55:_Kind==2?1.8:.37);
                half3 broad=wash(p*.373+float3(.37,.17,.73),w);
                half3 dab=wash(p+broad.gbr*.04,w);
                half fine=wash(p.zxy*3.27,w.zxy).r;
                half stroke=(broad.r*.41+dab.r*.68+fine*.22+dab.b*.10)*_Brush;
                half tint=(dab.g+.62*broad.g)*_Brush;
                if(cloud)
                {
                    half glow=smoothstep(-.8,.65,n.y+stroke*.8);
                    return half4(lerp(half3(.68,.77,.91),half3(1,.975,.86),glow)+stroke*.14,1);
                }
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord=ComputeScreenPos(TransformWorldToHClip(i.world));
                #else
                    float4 shadowCoord=TransformWorldToShadowCoord(i.world);
                #endif
                Light sun=GetMainLight(shadowCoord);
                half facing=dot(n,sun.direction);
                half direct=saturate(facing+.14+stroke*.56);
                half light=(.22+.42*smoothstep(.03,.34,direct)+.36*direct)*sun.shadowAttenuation;
                // Light plaster and ochre paths get a thinner, less contrasty wash.
                half dilution=1-.40*smoothstep(.35,.91,base.r);
                stroke*=dilution;
                tint*=dilution;
                half3 shade=half3(.40,.50,.70)+.077*n.y;
                half3 warm=half3(1.22,1.12,.96);
                if(leaves)
                {
                    base*=half3(.82,1.08,1.08);
                    shade*=half3(.72,.93,1.19);
                    warm*=half3(1.18,1.12,.87);
                    stroke*=1.27;
                    // Broken yellow-green touches on the canopy's sunny edge.
                    base+=half3(.14,.125,.02)*smoothstep(.15,.36,dab.r+.6*broad.r)*light;
                }
                half3 pigment=base*lerp(shade,warm,light);
                pigment*=1+stroke*.68+tint*half3(.32,.08,-.24);
                pigment+=half3(.024,.018,.042)*(1-light);
                half rim=pow(saturate(1-dot(n,view)),3);
                pigment+=half3(1,.79,.42)*rim*light*(leaves?.17:.036);
                if(_Smoothness>.3)
                {
                    half sheen=saturate(dot(n,normalize(sun.direction+view)));
                    pigment+=half3(1,.82,.8)*smoothstep(.925,.992,sheen+stroke*.12)*_Smoothness*.56;
                    pigment+=half3(.11,.055,.16)*rim;
                }
                // Blue-green aerial perspective on increasingly distant terraces.
                half mist=smoothstep(8,83,length(ray));
                pigment=lerp(pigment,half3(.59,.80,.85),mist*.84);
                return half4(pigment,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Cast
            #pragma fragment Depth
            #pragma multi_compile_instancing
            float3 _LightDirection;
            float4 Cast(Vertex v):SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p=TransformObjectToWorld(v.positionOS.xyz);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p,TransformObjectToWorldNormal(v.normalOS),_LightDirection)));
            }
            half4 Depth():SV_Target{return 0;}
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
