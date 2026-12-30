Shader "NOOKO/Comic Shield"
{
    Properties
    {
        _Color("Shield green", Color) = (0.46,0.78,0.34,1)
        _Ink("Outline ink", Color) = (0.14,0.17,0.15,1)
        _Opacity("Opacity", Range(0,1)) = 0.75
        _Hit("Deflect contact, decay to zero", Range(0,1)) = 0
        _HitDirection("Contact direction in object space", Vector) = (0,0,1,0)
        _Age("Seconds since shield opened", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color, _Ink, _HitDirection;
            float _Opacity, _Hit, _Age;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 local : TEXCOORD2; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float opening = smoothstep(0, .35, _Age);
                output.local = input.positionOS.xyz;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz * max(.001, opening));
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                float facing = abs(dot(n, normalize(GetWorldSpaceViewDir(input.positionWS))));
                float rim = 1 - facing;
                float edge = smoothstep(.70, .76, rim);
                float ink = smoothstep(.91, .94, rim);
                float bands = sin(input.local.y * 48 + _Age * 1.6);
                float stripes = smoothstep(.82, .93, bands) * .10;
                float3 direction = normalize(_HitDirection.xyz + float3(0,0,.0001));
                float contact = pow(saturate(dot(normalize(input.local), direction)), 24) * _Hit;
                float3 color = lerp(_Color.rgb, _Ink.rgb, ink);
                color = lerp(color, float3(1,.96,.78), contact);
                float opacity = saturate(.035 + .55 * edge + stripes + contact * .7) * _Opacity;
                return half4(color, opacity);
            }
            ENDHLSL
        }
    }
}
