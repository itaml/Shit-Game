Shader "Sunpress/Bottle glass"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct App { float4 position : POSITION; float3 normal : NORMAL; };
            struct Data { float4 position : SV_POSITION; float3 normal : TEXCOORD0; float3 world : TEXCOORD1; };
            Data Vert(App v)
            {
                Data o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                return o;
            }
            half4 Frag(Data i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 view = normalize(GetCameraPositionWS() - i.world);
                float edge = pow(1 - saturate(dot(n,view)), 1.65);
                float glint = pow(saturate(dot(reflect(-view,n),normalize(float3(-.6,.6,.5)))), 22);
                return half4(lerp(half3(.21,.56,.45),half3(.84,.98,.85),edge + glint * .35),
                    saturate(.13 + edge * .69 + glint * .57));
            }
            ENDHLSL
        }
    }
}
