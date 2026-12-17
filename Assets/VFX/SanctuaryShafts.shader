Shader "Echo/Soft Light Shafts"
{
    Properties { _Tint("Light tint",Color)=(1,.84,.63,.1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float eyeDepth:TEXCOORD1; };
            Varyings Vert(Attributes a){Varyings o;float3 w=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(w);o.eyeDepth=-TransformWorldToView(w).z;o.uv=a.uv;return o;}
            half4 Frag(Varyings i):SV_Target
            {
                float scene=LinearEyeDepth(SampleSceneDepth(i.positionCS.xy/_ScaledScreenParams.xy),_ZBufferParams);
                float soft=saturate((scene-i.eyeDepth)*1.5);
                float edge=pow(saturate(1-abs(i.uv.x*2-1)),2);
                float ends=smoothstep(0,.12,i.uv.y)*(1-smoothstep(.72,1,i.uv.y));
                return half4(_Tint.rgb,_Tint.a*edge*ends*soft);
            }
            ENDHLSL
        }
    }
}
