Shader "TezosArena/RiftGatePortal"
{
    Properties
    {
        _CoreColor ("Core Color", Color) = (0.03, 0.30, 0.44, 1)
        _MidColor ("Mid Color", Color) = (0.06, 0.78, 0.88, 1)
        _EdgeColor ("Edge Color", Color) = (0.20, 0.96, 1.00, 1)
        _SparkColor ("Spark Color", Color) = (1.00, 0.80, 0.24, 1)

        _PatternStyle ("Pattern Style (0=Ocean, 1=Infernal, 2=Frozen, 3=Alien)", Float) = 0
        _SwirlSpeed ("Swirl Speed", Float) = 1.4
        _Turbulence ("Turbulence", Float) = 1.2
        _WaveScale ("Wave Scale", Float) = 4.2
        _DistortionStrength ("Distortion Strength", Float) = 0.28

        _ProximityIntensity ("Proximity Intensity", Range(0, 1)) = 0
        _TransitionFlash ("Transition Flash", Range(0, 1)) = 0
        _EnterCharge ("Enter Charge", Range(0, 1)) = 0

        _PreviewTex ("Optional Live Preview Texture", 2D) = "black" {}
        _PreviewBlend ("Live Preview Blend", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "RiftGatePortalPass"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_PreviewTex);
            SAMPLER(sampler_PreviewTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _MidColor;
                half4 _EdgeColor;
                half4 _SparkColor;
                float _PatternStyle;
                float _SwirlSpeed;
                float _Turbulence;
                float _WaveScale;
                float _DistortionStrength;
                float _ProximityIntensity;
                float _TransitionFlash;
                float _EnterCharge;
                float _PreviewBlend;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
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
                float amp = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += amp * valueNoise(p);
                    p = p * 2.03 + float2(13.7, 7.3);
                    amp *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centered = IN.uv * 2.0 - 1.0;
                // Slightly taller elliptical mask fitting cleanly inside the rectangular archway
                float2 ellip = float2(centered.x * 1.04, centered.y * 1.02);
                float r = length(ellip);
                float angle = atan2(ellip.y, ellip.x);

                float speedBoost = 1.0 + _ProximityIntensity * 0.65 + _EnterCharge * 2.0;
                float t = _Time.y * _SwirlSpeed * speedBoost;

                // Polar vortex coordinates
                float twist = angle + (1.65 - r) * (2.6 + _Turbulence * 0.85) - t;
                float2 swirlUV = float2(cos(twist), sin(twist)) * r * _WaveScale;

                // Blend distinct procedural silhouettes per world biome
                float nBase = fbm(swirlUV + float2(t * 0.45, -t * 0.35));
                float nDetail = fbm(swirlUV * 1.85 - float2(t * 0.85, t * 0.55));

                float energy = 0.0;
                float sparkMask = 0.0;

                if (_PatternStyle < 0.5)
                {
                    // 0: Pirate's Cove — swirling ocean currents, foam caustics & golden glints
                    float wave = sin(r * 13.0 - t * 3.4 + nBase * 5.0) * 0.5 + 0.5;
                    float caustic = smoothstep(0.45, 0.85, nDetail * 0.7 + wave * 0.5);
                    energy = saturate(nBase * 0.55 + caustic * 0.65);
                    sparkMask = pow(max(saturate(nDetail * wave), 0.0001), 5.0) * 1.6;
                }
                else if (_PatternStyle < 1.5)
                {
                    // 1: Infernal Realm — churning hellfire, rising magma veins & heat shimmer
                    float2 fireUV = float2(centered.x * _WaveScale, centered.y * _WaveScale - t * 1.9);
                    float magma = fbm(fireUV + float2(sin(centered.y * 8.0 + t * 4.0) * _DistortionStrength, 0.0));
                    float flames = fbm(fireUV * 2.1 - float2(0.0, t * 1.4));
                    float cracks = smoothstep(0.35, 0.78, magma * 0.6 + flames * 0.75);
                    energy = saturate(cracks * 0.95 + (1.0 - r) * 0.25);
                    sparkMask = pow(max(saturate(flames * (1.1 - r * 0.4)), 0.0001), 4.0) * 2.1;
                }
                else if (_PatternStyle < 2.5)
                {
                    // 2: Frozen Wastes — crisp hexagonal/crystalline ice shards & aurora spiral
                    float facets = abs(sin(angle * 6.0 + t * 0.6)) * 0.35 + abs(cos(r * 11.0 - t * 2.0 + nBase * 3.0)) * 0.65;
                    float crystal = smoothstep(0.32, 0.88, facets * 0.65 + nDetail * 0.55);
                    energy = saturate(crystal * 0.85 + nBase * 0.3);
                    sparkMask = pow(max(saturate(facets * nDetail), 0.0001), 4.2) * 2.0;
                }
                else if (_PatternStyle < 3.5)
                {
                    // 3: Alien Dimension — reality-warping concentric astral rings & plasma distortion
                    float warp = sin(r * 18.0 - t * 4.2 + sin(angle * 4.0 + t * 1.7) * 2.2) * 0.5 + 0.5;
                    float nebula = fbm(swirlUV * 1.3 + float2(warp * _DistortionStrength * 3.0, -t * 0.6));
                    energy = saturate(nebula * 0.65 + warp * 0.55);
                    sparkMask = pow(max(saturate(warp * nDetail), 0.0001), 3.8) * 1.9;
                }
                else
                {
                    // 4: Chaos Rift (Randomized Mode) — blends all 4 realms in a prismatic swirling anomaly
                    float wave = sin(r * 15.0 - t * 4.0 + nBase * 4.5) * 0.5 + 0.5;
                    float shards = abs(sin(angle * 5.0 - t * 1.4));
                    energy = saturate(nBase * 0.45 + wave * 0.45 + shards * 0.30);
                    sparkMask = pow(max(saturate(nDetail * wave * shards), 0.0001), 3.2) * 2.4;
                }

                // Combine core -> mid -> edge rim glow -> world spark glints
                half3 activeMid = _MidColor.rgb;
                half3 activeEdge = _EdgeColor.rgb;
                if (_PatternStyle >= 3.5)
                {
                    // Prismatic cycling across Turquoise -> Infernal -> Frost -> Alien purple/green
                    float cyc = _Time.y * 0.9 + angle * 0.45 + r * 1.4;
                    half3 prism = half3(
                        0.55 + 0.45 * sin(cyc),
                        0.55 + 0.45 * sin(cyc + 2.094),
                        0.55 + 0.45 * sin(cyc + 4.188));
                    activeMid = lerp(activeMid, prism, 0.72);
                    activeEdge = lerp(activeEdge, prism * 1.25, 0.65);
                }

                half3 col = lerp(_CoreColor.rgb, activeMid, smoothstep(0.15, 0.72, energy));
                float rim = smoothstep(0.55, 0.98, r);
                col = lerp(col, activeEdge * 1.35, saturate(rim * 0.82 + pow(max(energy, 0.0001), 3.0) * 0.35));
                col += _SparkColor.rgb * sparkMask;

                // Optional future live RenderTexture preview blended inside the dimensional window
                if (_PreviewBlend > 0.001)
                {
                    float2 previewUV = IN.uv + (float2(nBase, nDetail) - 0.5) * (_DistortionStrength * 0.14);
                    half3 previewCol = SAMPLE_TEXTURE2D(_PreviewTex, sampler_PreviewTex, previewUV).rgb;
                    float innerMask = smoothstep(0.92, 0.55, r);
                    col = lerp(col, previewCol, innerMask * _PreviewBlend);
                }

                // Presence ripple pulse + world switch wave + enter-rift surge
                float presenceWave = sin(r * 20.0 - _Time.y * 6.5) * 0.5 + 0.5;
                col += _EdgeColor.rgb * (presenceWave * 0.16 * _ProximityIntensity);
                col += (_EdgeColor.rgb + _SparkColor.rgb) * (_TransitionFlash * 0.85);
                col += half3(1.0, 1.0, 1.0) * (_EnterCharge * 0.75) + _EdgeColor.rgb * (_EnterCharge * 0.65);

                // Soft feathered edge blending cleanly into the physical portal frame
                float edgeRectX = smoothstep(1.0, 0.86, abs(centered.x));
                float edgeRectY = smoothstep(1.0, 0.88, abs(centered.y));
                float frameMask = edgeRectX * edgeRectY;
                float alpha = saturate(frameMask * (0.86 + rim * 0.14 + _EnterCharge * 0.14));

                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
