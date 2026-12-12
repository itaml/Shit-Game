Shader "Ivan/Recovery Surface"
{
    Properties
    {
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Variation("Earth variation", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Variation;
            CBUFFER_END
            struct Vertex { float4 position : POSITION; float3 normal : NORMAL; };
            struct Data { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; };
            Data Vert(Vertex v)
            {
                Data o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                return o;
            }
            half4 Frag(Data i) : SV_Target
            {
                Light sun = GetMainLight();
                half diffuse = saturate(dot(normalize(i.normal), sun.direction));
                float veins = sin(i.world.y*4 + sin(i.world.x*2.7) + cos(i.world.z*1.6));
                half3 lit = half3(.43,.45,.48) + sun.color * (.64 * diffuse);
                float grain=sin(i.world.x*13.7 + sin(i.world.z*17.1))*sin(i.world.y*11.2 + i.world.z*4);
                half3 tint=lerp(half3(.81,.69,.65),half3(1.09,1.04,.91),saturate((i.world.y+10)*.075));
                half3 color=_BaseColor.rgb * lit*tint*(1+(veins+grain*.32)*_Variation);
                float haze=saturate(distance(_WorldSpaceCameraPos,i.world)/105);
                return half4(lerp(color,half3(.62,.69,.64),haze*haze*.5),1);
            }
            ENDHLSL
        }
    }
}
