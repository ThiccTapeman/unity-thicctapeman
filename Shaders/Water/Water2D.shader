Shader "ThiccTapeman/Water/2DWater"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Sprite Tint", Color) = (1,1,1,1)

        _BaseColor ("Base Color", Color) = (0.2, 0.5, 0.8, 1)
        _DepthColor ("Depth Color", Color) = (0.05, 0.2, 0.4, 1)
        _DepthGradient ("Depth Gradient", Range(0.1, 4.0)) = 1.2
        _BeneathColor ("Beneath Surface Color", Color) = (0.02, 0.12, 0.22, 1)
        _BeneathStrength ("Beneath Strength", Range(0, 1)) = 0.35

        _SurfaceHeight ("Surface Height (UV)", Range(0, 1)) = 0.85
        _SurfaceFade ("Surface Fade", Range(0.001, 0.25)) = 0.05
        _SurfaceDistortion ("Surface Distortion", Range(0, 0.5)) = 0.06
        _SurfaceWaveHeight ("Surface Wave Height", Range(0, 0.5)) = 0.06

        _WaveAmplitude ("Wave Amplitude", Range(0, 1)) = 0.12
        _WaveFrequency ("Wave Frequency", Range(0.1, 10)) = 2.5
        _WaveSpeed ("Wave Speed", Range(0, 10)) = 1.2
        _WaveDirection ("Wave Direction", Vector) = (1, 0.2, 0, 0)

        _Wave2Amplitude ("Wave 2 Amplitude", Range(0, 1)) = 0.06
        _Wave2Frequency ("Wave 2 Frequency", Range(0.1, 10)) = 4.2
        _Wave2Speed ("Wave 2 Speed", Range(0, 10)) = 2.1
        _Wave2Direction ("Wave 2 Direction", Vector) = (-0.6, 0.4, 0, 0)

        _NoiseStrength ("Noise Strength", Range(0, 1)) = 0.08
        _NoiseScale ("Noise Scale", Range(0.1, 10)) = 1.4
        _NoiseSpeed ("Noise Speed", Range(0, 10)) = 0.8

        _RippleStrength ("Ripple Strength", Range(0, 2)) = 1.0
        _RippleFrequency ("Ripple Frequency", Range(0.1, 20)) = 8.0
        _RippleSpeed ("Ripple Speed", Range(0, 10)) = 4.0
        _RippleDamping ("Ripple Damping", Range(0.1, 10)) = 2.2
        _RippleFalloff ("Ripple Falloff", Range(0.1, 10)) = 1.8
        _RippleDistanceScale ("Ripple Distance Scale", Range(0.1, 5)) = 1.0

        _FoamColor ("Foam Color", Color) = (0.9, 0.95, 1, 1)
        _FoamThreshold ("Foam Threshold", Range(0, 1)) = 0.35
        _FoamWidth ("Foam Width", Range(0.001, 1)) = 0.25
        _FoamIntensity ("Foam Intensity", Range(0, 2)) = 1.0
        _FoamBandWidth ("Foam Band Width", Range(0.001, 0.25)) = 0.05
        _WaveletScale ("Wavelet Scale", Range(0.1, 20)) = 6.0
        _WaveletSpeed ("Wavelet Speed", Range(0, 10)) = 1.2
        _WaveletSharpness ("Wavelet Sharpness", Range(0.5, 8)) = 3.0
        _WaveletJitter ("Wavelet Jitter", Range(0, 4)) = 0.0

        _RefractionStrength ("Refraction Strength", Range(0, 0.1)) = 0.02
        _RefractionScale ("Refraction Scale", Range(0.1, 10)) = 1.0
        _RefractionLumaThreshold ("Refraction Luma Threshold", Range(0, 1)) = 0.02
        _CausticsMaskTex ("Caustics Mask Texture", 2D) = "white" {}
        _CausticsMaskThreshold ("Caustics Mask Threshold", Range(0, 1)) = 0.5
        _CausticsMaskInvert ("Invert Caustics Mask", Float) = 0
        _CausticsColor ("Caustics Color", Color) = (0.7, 0.85, 1, 1)
        _CausticsIntensity ("Caustics Intensity", Range(0, 2)) = 0.6
        _CausticsScale ("Caustics Scale", Range(0.1, 10)) = 2.0
        _CausticsSpeed ("Caustics Speed", Range(0, 5)) = 0.6
        _CausticsDirection ("Caustics Direction", Vector) = (1, 0.2, 0, 0)
        _CausticsCells ("Caustics Cells", Range(1, 12)) = 6
        _CausticsJitter ("Caustics Jitter", Range(0, 1)) = 0.8
        _CausticsContrast ("Caustics Contrast", Range(0.5, 4)) = 2.0
        _CausticsSharpness ("Caustics Sharpness", Range(0, 1)) = 0.5
        _CausticsLineThickness ("Caustics Line Thickness", Range(0.01, 0.3)) = 0.08
        _CausticsBlobStrength ("Caustics Blob Strength", Range(0, 1)) = 0.4
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "RenderType"="Transparent"
            "RenderPipeline"="UniversalPipeline"
            "IgnoreProjector"="True"
            "CanUseSpriteAtlas"="True"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode"="Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define MAX_RIPPLES 16

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_CameraOpaqueTexture);
            SAMPLER(sampler_CameraOpaqueTexture);
            TEXTURE2D(_CausticsMaskTex);
            SAMPLER(sampler_CausticsMaskTex);

            float4 _MainTex_ST;
            float4 _Color;
            float4 _BaseColor;
            float4 _DepthColor;
            float4 _BeneathColor;
            float4 _FoamColor;

            float _DepthGradient;
            float _BeneathStrength;
            float _SurfaceHeight;
            float _SurfaceFade;
            float _SurfaceDistortion;
            float _SurfaceWaveHeight;

            float _WaveAmplitude;
            float _WaveFrequency;
            float _WaveSpeed;
            float2 _WaveDirection;

            float _Wave2Amplitude;
            float _Wave2Frequency;
            float _Wave2Speed;
            float2 _Wave2Direction;

            float _NoiseStrength;
            float _NoiseScale;
            float _NoiseSpeed;

            float _RippleStrength;
            float _RippleFrequency;
            float _RippleSpeed;
            float _RippleDamping;
            float _RippleFalloff;
            float _RippleDistanceScale;

            float _FoamThreshold;
            float _FoamWidth;
            float _FoamIntensity;
            float _FoamBandWidth;
            float _WaveletScale;
            float _WaveletSpeed;
            float _WaveletSharpness;
            float _WaveletJitter;
            float _RefractionStrength;
            float _RefractionScale;
            float _RefractionLumaThreshold;
            float _CausticsMaskThreshold;
            float _CausticsMaskInvert;
            float4 _CausticsColor;
            float _CausticsIntensity;
            float _CausticsScale;
            float _CausticsSpeed;
            float2 _CausticsDirection;
            float _CausticsCells;
            float _CausticsJitter;
            float _CausticsContrast;
            float _CausticsSharpness;
            float _CausticsLineThickness;
            float _CausticsBlobStrength;

            int _RippleCount;
            float4 _Ripples[MAX_RIPPLES];

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                float3 positionWS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color;
                output.positionWS = positionWS;
                output.screenPos = ComputeScreenPos(output.positionCS);
                return output;
            }

            float ComputeRipples(float2 worldPos)
            {
                float ripple = 0.0;
                int count = clamp(_RippleCount, 0, MAX_RIPPLES);

                for (int i = 0; i < MAX_RIPPLES; i++)
                {
                    if (i >= count) break;
                    float4 data = _Ripples[i];
                    float2 center = data.xy;
                    float strength = data.z * _RippleStrength;
                    float age = _Time.y - data.w;
                    if (age < 0.0) continue;

                    float dist = abs((worldPos.x - center.x) * _RippleDistanceScale);
                    float wave = sin(dist * _RippleFrequency - age * _RippleSpeed);
                    float envelope = exp(-age * _RippleDamping) * exp(-dist * _RippleFalloff);
                    ripple += wave * envelope * strength;
                }

                return ripple;
            }

            float ComputeWaves(float2 worldPos)
            {
                float2 dir1 = normalize(_WaveDirection);
                float2 dir2 = normalize(_Wave2Direction);
                float phase1 = dot(worldPos, dir1) * _WaveFrequency + _Time.y * _WaveSpeed;
                float phase2 = dot(worldPos, dir2) * _Wave2Frequency + _Time.y * _Wave2Speed;
                float wave1 = sin(phase1) * _WaveAmplitude;
                float wave2 = sin(phase2) * _Wave2Amplitude;
                float noise = sin((worldPos.x + worldPos.y) * _NoiseScale + _Time.y * _NoiseSpeed) * _NoiseStrength;
                return wave1 + wave2 + noise;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float2 Hash22(float2 p)
            {
                float n = Hash21(p);
                return frac(float2(n, n * 1.37) * 3.17);
            }

            float2 VoronoiEdgeCell(float2 p, float cells, float jitter)
            {
                float2 g = floor(p * cells);
                float2 f = frac(p * cells);
                float d1 = 8.0;
                float d2 = 8.0;

                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 o = float2(x, y);
                        float2 r = Hash22(g + o);
                        float2 pnt = o + r * jitter - f;
                        float d = dot(pnt, pnt);
                        if (d < d1)
                        {
                            d2 = d1;
                            d1 = d;
                        }
                        else if (d < d2)
                        {
                            d2 = d;
                        }
                    }
                }

                float edge = saturate(d2 - d1);
                float cell = saturate(1.0 - d1);
                return float2(edge, cell);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 worldPos = input.positionWS.xy;

                float ripple = ComputeRipples(worldPos);
                float waves = ComputeWaves(float2(worldPos.x, 0.0));
                float combined = waves + ripple;

                float surfaceLine = _SurfaceHeight + combined * _SurfaceWaveHeight;
                float surfaceMask = smoothstep(surfaceLine - _SurfaceFade, surfaceLine, uv.y);
                float distort = combined * _SurfaceDistortion * surfaceMask;
                uv.x += distort;

                float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float depthT = saturate(uv.y * _DepthGradient);
                float3 waterColor = lerp(_DepthColor.rgb, _BaseColor.rgb, depthT);
                float depthMask = saturate(1.0 - uv.y);
                waterColor = lerp(waterColor, _BeneathColor.rgb, depthMask * _BeneathStrength);

                float surfaceDist = abs(uv.y - surfaceLine);
                float foamBand = smoothstep(_FoamBandWidth, 0.0, surfaceDist);
                float waveletPhase = uv.x * _WaveletScale + _Time.y * _WaveletSpeed;
                float wavelet = sin(waveletPhase * 6.2831853 + _WaveletJitter);
                wavelet = saturate(wavelet * 0.5 + 0.5);
                wavelet = pow(wavelet, _WaveletSharpness);
                float foam = foamBand * wavelet * _FoamIntensity;

                float3 color = tex.rgb * input.color.rgb * _Color.rgb;
                color *= waterColor;
                color = lerp(color, _FoamColor.rgb, saturate(foam));

                float alpha = tex.a * input.color.a * _Color.a * _BaseColor.a;
                float fillMask = smoothstep(surfaceLine + _SurfaceFade, surfaceLine - _SurfaceFade, uv.y);
                alpha *= fillMask;

                float2 screenUV = input.screenPos.xy / max(0.0001, input.screenPos.w);
                float2 refractionOffset = float2(combined, waves) * _RefractionStrength * _RefractionScale;
                float3 behind = SAMPLE_TEXTURE2D(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, screenUV + refractionOffset).rgb;
                float luma = dot(behind, float3(0.2126, 0.7152, 0.0722));
                float refractionMask = step(_RefractionLumaThreshold, luma);
                float maskSample = SAMPLE_TEXTURE2D(_CausticsMaskTex, sampler_CausticsMaskTex, screenUV).r;
                float baseMask = smoothstep(_CausticsMaskThreshold, 1.0, maskSample);
                float invMask = smoothstep(_CausticsMaskThreshold, 1.0, 1.0 - maskSample);
                float causticsMask = lerp(baseMask, invMask, saturate(_CausticsMaskInvert));
                float weight = lerp(maskSample, 1.0 - maskSample, saturate(_CausticsMaskInvert));
                causticsMask *= weight;
                float2 causticsDir = normalize(_CausticsDirection);
                float2 causticsUV = (input.positionWS.xy * _CausticsScale) + causticsDir * (_Time.y * _CausticsSpeed);
                float2 voro = VoronoiEdgeCell(causticsUV, _CausticsCells, _CausticsJitter);
                float edge = voro.x;
                float cell = voro.y;
                float width = _CausticsLineThickness * (1.0 - 0.6 * _CausticsSharpness);
                float lines = 1.0 - smoothstep(0.0, max(0.005, width), edge);
                float blobExp = lerp(1.0, 8.0, _CausticsSharpness);
                float blobs = pow(saturate(1.0 - cell), blobExp);
                float causticMask = saturate(lines + blobs * _CausticsBlobStrength);
                causticMask = pow(saturate(causticMask), _CausticsContrast);
                float3 caustics = _CausticsColor.rgb * (causticMask * _CausticsIntensity);
                behind = saturate(behind + caustics * depthMask * refractionMask * causticsMask);

                float3 refracted = lerp(color, behind, refractionMask);
                float3 finalColor = lerp(refracted, color, alpha);
                return float4(finalColor, alpha);
            }
            ENDHLSL
        }
    }
}
