Shader "NOOKO/VFX3D/Toon Mesh Particle"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (1,1,1,1)
        _Opacity("Opacity", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _Opacity;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; half4 color : COLOR; };
            V Vert(A input)
            {
                V output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                // Use a material tint for mesh particles. Lifetime fading is handled
                // by their shrinking geometry, and rings use the opacity property.
                output.color = _BaseColor;
                return output;
            }
            half4 Frag(V input) : SV_Target
            {
                Light light = GetMainLight();
                float lit = saturate(dot(normalize(input.normalWS), light.direction));
                float bands = lit > .65 ? 1 : lit > .2 ? .82 : .62;
                return half4(input.color.rgb * bands, input.color.a * _Opacity);
            }
            ENDHLSL
        }
    }
}
