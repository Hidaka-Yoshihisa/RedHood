Shader "RedHood/StorybookDistortion"
{
    Properties
    {
        _BaseColor ("Rim Tint", Color) = (0.75, 0.95, 1.0, 1)
        _CoreColor ("Prismatic Highlight", Color) = (1.0, 0.98, 0.92, 1)
        _Progress ("Progress", Range(0, 1)) = 0.0
        _ShapeMode ("Shape Mode (0=Slash, 1=Ring)", Float) = 0.0
        _DistortStrength ("Distortion Strength", Range(0.0, 0.15)) = 0.042
        _Speed ("Scroll Speed", Float) = 4.5
        _Alpha ("Alpha", Range(0, 1)) = 0.88
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+25" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        LOD 100

        Pass
        {
            Name "StorybookDistortionPass"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                half  _Progress;
                half  _ShapeMode;
                half  _DistortStrength;
                half  _Speed;
                half  _Alpha;
            CBUFFER_END

            float distHash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float distNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = distHash21(i);
                float b = distHash21(i + float2(1.0, 0.0));
                float c = distHash21(i + float2(0.0, 1.0));
                float d = distHash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;
                float t = _Time.y * _Speed;
                float prog = saturate(_Progress);
                int shapeMode = (int)(_ShapeMode + 0.5);

                float mask = 0.0;
                float2 waveGrad = float2(0.0, 0.0);
                float rimHighlight = 0.0;

                if (shapeMode == 0)
                {
                    // Slash trajectory air-warp (nattuhan-style curved slash wake distortion)
                    float edgeX = smoothstep(0.0, 0.18, uv.x) * smoothstep(1.0, 0.70, uv.x);
                    float edgeY = smoothstep(0.02, 0.24, uv.y) * smoothstep(1.0, 0.76, uv.y);
                    float sweep = smoothstep(prog - 0.18, prog + 0.10, uv.x + 0.30);
                    mask = edgeX * edgeY * sweep;

                    float2 nUv = float2(uv.x * 7.0 - t * 1.15, uv.y * 5.0 + t * 0.35);
                    float n1 = distNoise(nUv);
                    float n2 = distNoise(nUv * 1.9 + float2(2.3, -1.7));
                    waveGrad = (float2(n1, n2) - 0.5) * 2.0;
                    rimHighlight = smoothstep(0.55, 0.88, uv.y) * mask * 0.42;
                }
                else
                {
                    // Radial shockwave air-refraction ring
                    float rim = smoothstep(0.05, 0.38, uv.y) * smoothstep(1.0, 0.62, uv.y);
                    mask = rim;
                    float ang = uv.x * 6.2831853;
                    float ripple = sin(uv.y * 18.0 - t * 2.6) * 0.65 + (distNoise(float2(uv.x * 10.0, uv.y * 4.0 - t)) - 0.5) * 0.7;
                    waveGrad = float2(cos(ang), sin(ang)) * ripple;
                    rimHighlight = smoothstep(0.62, 0.90, rim) * 0.32;
                }

                float lifeFade = (1.0 - prog) * (1.0 - prog * 0.5);
                float strength = _DistortStrength * mask * lifeFade;
                float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionCS);

                // Subtle prismatic RGB dispersion across the warped air boundary
                half r = SampleSceneColor(saturate(screenUV + waveGrad * (strength * 1.16))).r;
                half g = SampleSceneColor(saturate(screenUV + waveGrad * strength)).g;
                half b = SampleSceneColor(saturate(screenUV + waveGrad * (strength * 0.84))).b;
                half3 refracted = half3(r, g, b);

                half3 sheen = lerp(_BaseColor.rgb, _CoreColor.rgb, 0.55h) * (half)(rimHighlight * lifeFade * 1.45);
                half finalAlpha = saturate((half)(mask * lifeFade) * _Alpha);
                return half4(refracted + sheen, finalAlpha);
            }
            ENDHLSL
        }
    }
}
