Shader "TezosArena/StylizedSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.04, 0.06, 0.16, 1)
        _HorizonColor ("Horizon Color", Color) = (0.12, 0.42, 0.62, 1)
        _NadirColor ("Nadir Color", Color) = (0.02, 0.04, 0.09, 1)
        _CloudColor ("Nebula / Cloud Color", Color) = (0.28, 0.78, 0.96, 1)
        _SunColor ("Sun / Rift Moon Color", Color) = (1.0, 0.80, 0.42, 1)
        _SunDir ("Sun Direction", Vector) = (-0.42, 0.36, 0.83, 0)
        _StarIntensity ("Starfield Intensity", Range(0, 2)) = 0.85
        _NebulaIntensity ("Nebula Glow Intensity", Range(0, 2)) = 0.65
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDirWS  : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _HorizonColor;
                half4 _NadirColor;
                half4 _CloudColor;
                half4 _SunColor;
                float4 _SunDir;
                half _StarIntensity;
                half _NebulaIntensity;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * vnoise(p);
                    p = p * 2.03 + float2(13.7, 7.1);
                    a *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.viewDirWS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.viewDirWS);
                float y = dir.y;

                // Rich 3-stop atmospheric gradient
                float upMask = saturate(y);
                float downMask = saturate(-y);
                half3 sky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(max(upMask, 0.0001), 0.55));
                sky = lerp(sky, _NadirColor.rgb, pow(max(downMask, 0.0001), 0.45));

                // Horizon atmospheric glow band
                float horizonGlow = exp(-abs(y) * 5.2);
                sky += _HorizonColor.rgb * horizonGlow * 0.38;

                // Drifting volumetric stylized nebula / cloud ribbons
                float2 skyUv = dir.xz / (abs(y) + 0.32);
                float t = _Time.y * 0.035;
                float neb1 = fbm(skyUv * 1.15 + float2(t, -t * 0.5));
                float neb2 = fbm(skyUv * 2.4 - float2(t * 1.4, t * 0.7));
                float cloudBand = smoothstep(0.42, 0.82, neb1 * 0.65 + neb2 * 0.35) * smoothstep(-0.02, 0.25, y);
                sky += _CloudColor.rgb * cloudBand * _NebulaIntensity * 0.75;

                // Crisp round twinkling stars above horizon (zero blocky pixels!)
                float2 starUv = dir.xz / (abs(y) + 0.52) * 145.0;
                float2 starCell = floor(starUv);
                float2 starLocal = frac(starUv) - 0.5;
                float starVal = hash21(starCell);
                float starDot = smoothstep(0.28, 0.04, length(starLocal));
                float starMask = smoothstep(0.972, 0.996, starVal) * starDot * smoothstep(0.06, 0.42, y);
                float twinkle = 0.65 + 0.35 * sin(_Time.y * 3.5 + starVal * 62.0);
                sky += half3(0.95, 0.97, 1.0) * starMask * twinkle * _StarIntensity * 1.9;

                // Radiant stylized Sun / Alien Rift Moon disc + soft corona
                float3 sunDir = normalize(_SunDir.xyz);
                float sunDot = max(dot(dir, sunDir), 0.0);
                float sunCorona = pow(max(sunDot, 0.0001), 14.0) * 0.65;
                float sunHalo   = pow(max(sunDot, 0.0001), 96.0) * 1.10;
                float sunDisc   = smoothstep(0.9965, 0.9985, sunDot) * 2.4;
                sky += _SunColor.rgb * (sunCorona + sunHalo + sunDisc);

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
