Shader "TezosArena/StylizedOcean"
{
    Properties
    {
        _DeepColor ("Deep Color", Color) = (0.02, 0.14, 0.26, 1)
        _ShallowColor ("Shallow / Caustic Color", Color) = (0.06, 0.56, 0.72, 1)
        _CrestColor ("Crest / Foam Glow", Color) = (0.36, 0.94, 1.0, 1)
        _WaveScale ("Wave Scale", Float) = 0.085
        _WaveSpeed ("Wave Speed", Float) = 0.42
        _EmissiveBoost ("Crest Emission", Range(0, 3)) = 0.85
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Cull Back

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posWS      : TEXCOORD0;
                float3 viewDirWS  : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _CrestColor;
                float _WaveScale;
                float _WaveSpeed;
                half _EmissiveBoost;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                // Gentle stylized vertex swell
                float t = _Time.y * _WaveSpeed * 2.0;
                posWS.y += sin(posWS.x * 0.06 + t) * 0.35 + cos(posWS.z * 0.055 - t * 0.8) * 0.35;
                OUT.posWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.viewDirWS = GetWorldSpaceViewDir(posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.posWS.xz * _WaveScale;
                float t = _Time.y * _WaveSpeed;

                // Dual scrolling stylized wave caustic pattern (WebGL 2.0 zero-texture cost!)
                float w1 = sin(uv.x * 3.1 + t * 1.4 + cos(uv.y * 2.3 - t));
                float w2 = cos(uv.y * 3.6 - t * 1.1 + sin(uv.x * 2.7 + t * 0.8));
                float w3 = sin((uv.x + uv.y) * 2.2 - t * 1.8);
                float caustic = saturate((w1 * w2 + w3 * 0.5) * 0.5 + 0.5);

                float crest = smoothstep(0.76, 0.96, caustic);
                float midWave = smoothstep(0.32, 0.78, caustic);

                float3 viewDir = normalize(IN.viewDirWS);
                float fresnel = pow(max(1.0 - saturate(viewDir.y), 0.0001), 3.0);

                // Subtle distance fade to blend into horizon fog seamlessly
                float dist = length(IN.posWS.xz);
                float distFade = saturate(dist / 260.0);

                half3 col = lerp(_DeepColor.rgb, _ShallowColor.rgb, midWave * 0.72 + fresnel * 0.45);
                col += _CrestColor.rgb * crest * (0.45 + _EmissiveBoost * 0.55);
                col = lerp(col, _DeepColor.rgb * 1.25, distFade * 0.65);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
