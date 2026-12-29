Shader "RedHood/StorybookToonTextured"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _BaseMap ("Base Map", 2D) = "white" {}
        _ShadowTint ("Shadow Tint", Color) = (0.12, 0.14, 0.21, 1)
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _RimColor ("Rim Color", Color) = (1, 0.9, 0.75, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.18
        _OutlineColor ("Outline Color", Color) = (0.10, 0.09, 0.15, 1)
        _OutlineWidth ("Outline Width", Range(0, 8)) = 2.0
        _QuadGaitAmp ("Quad Gait Amplitude", Float) = 0.0
        _QuadGaitSpeed ("Quad Gait Speed", Float) = 13.0
        _QuadBodyHeight ("Quad Body Height", Float) = 0.90
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 shadowCoord: TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                float2 uv         : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4  _BaseColor;
                float4 _BaseMap_ST;
                half4  _ShadowTint;
                half4  _EmissionColor;
                half4  _RimColor;
                half   _RimStrength;
                half4  _OutlineColor;
                half   _OutlineWidth;
                float  _QuadGaitAmp;
                float  _QuadGaitSpeed;
                float  _QuadBodyHeight;
            CBUFFER_END

            float3 DeformQuadrupedWS(float3 posWS)
            {
                if (_QuadGaitAmp <= 0.001) return posWS;

                float3 col0 = float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20);
                float3 col1 = float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21);
                float3 col2 = float3(UNITY_MATRIX_M._m02, UNITY_MATRIX_M._m12, UNITY_MATRIX_M._m22);
                float sx = length(col0);
                float sy = max(1e-4, length(col1));

                // Invariant per-instance phase offset encoded in 0..1% X/Y scale ratio (zero MaterialPropertyBlock overhead -> 100% SRP Batcher!)
                float seed01 = saturate((sx / sy - 1.0) * 100.0);
                float phi = _Time.y * _QuadGaitSpeed + seed01 * 6.2831853;

                // With Euler(-90, 0, 0) on unrigged Blender FBX: col0 = +Right, col2 = +Up, -col1 = +Forward
                float3 rightWS  = col0 / max(1e-4, sx);
                float3 upWS     = SafeNormalize(col2);
                float3 fwdWS    = SafeNormalize(-col1);
                float3 originWS = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);

                float3 rel = posWS - originWS;
                float lx = dot(rel, rightWS);
                float ly = dot(rel, upWS);
                float lz = dot(rel, fwdWS);

                float H = max(0.30, _QuadBodyHeight * sy);
                float ny = saturate(ly / H);

                // 1. Four-leg diagonal trot/gallop with ground-locked contact & arched forward lift
                float legMask   = 1.0 - smoothstep(0.08, 0.46, ny);
                float frontSign = clamp(lz / (0.16 * H), -1.0, 1.0);
                float sideSign  = clamp(lx / (0.04 * H), -1.0, 1.0);
                float diagPair  = frontSign * sideSign;

                float legPhase  = phi - frontSign * 0.45;
                float swing     = sin(legPhase) * diagPair;
                float pawLift   = max(0.0, cos(legPhase) * diagPair);

                float dX = 0.0;
                float dY = pawLift * (0.085 * H) * legMask * _QuadGaitAmp;
                float dZ = swing   * (0.155 * H) * legMask * _QuadGaitAmp;

                // 2. Spine breathing wave & secondary tail/banner overlapping drag
                float torsoMask = smoothstep(0.36, 0.85, ny);
                dY += sin(phi * 2.0 - 0.35) * (0.022 * H) * torsoMask * _QuadGaitAmp;

                float tailMask = smoothstep(-0.24 * H, -0.68 * H, lz) * smoothstep(0.16, 0.65, ny);
                dX += sin(phi - 1.15) * (0.068 * H) * tailMask * _QuadGaitAmp;

                float crestMask = smoothstep(0.75, 1.15, ly / H);
                dZ -= sin(phi * 2.0 - 0.85) * (0.022 * H) * crestMask * _QuadGaitAmp;

                return posWS + rightWS * dX + upWS * dY + fwdWS * dZ;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 rawWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 deformedWS = DeformQuadrupedWS(rawWS);
                float4 posCS = TransformWorldToHClip(deformedWS);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = posCS;
                OUT.positionWS = deformedWS;
                OUT.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                OUT.shadowCoord = TransformWorldToShadowCoord(deformedWS);
                OUT.fogFactor = ComputeFogFactor(posCS.z);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 frag(Varyings IN, FRONT_FACE_TYPE frontFace : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half3 normalWS = NormalizeNormalPerPixel(IN.normalWS);
                normalWS = IS_FRONT_VFACE(frontFace, normalWS, -normalWS);
                half3 viewDirWS = SafeNormalize(GetWorldSpaceViewDir(IN.positionWS));

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(IN.positionCS);
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #endif

                Light mainLight = GetMainLight(shadowCoord);
                half NdotL = dot(normalWS, mainLight.direction) * 0.5h + 0.5h;
                half litTerm = NdotL * lerp(0.45h, 1.0h, mainLight.shadowAttenuation);

                half band1 = smoothstep(0.36h, 0.40h, litTerm);
                half band2 = smoothstep(0.66h, 0.70h, litTerm);
                half ramp = lerp(0.0h, 0.55h, band1) + lerp(0.0h, 0.45h, band2);

                half4 texSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half3 albedo = texSample.rgb * _BaseColor.rgb;

                half3 shadowCol = albedo * lerp(_ShadowTint.rgb * 1.8h, half3(1, 1, 1), 0.34h);
                half3 litCol = albedo * mainLight.color;
                half3 direct = lerp(shadowCol, litCol, ramp);

                half3 ambient = SampleSH(normalWS) * albedo * 0.48h;

                half rimDot = 1.0h - saturate(dot(viewDirWS, normalWS));
                half rim = smoothstep(0.70h, 0.78h, rimDot) * _RimStrength;

                half3 color = direct + ambient + _RimColor.rgb * rim + _EmissionColor.rgb;
                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float  fogFactor  : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4  _BaseColor;
                float4 _BaseMap_ST;
                half4  _ShadowTint;
                half4  _EmissionColor;
                half4  _RimColor;
                half   _RimStrength;
                half4  _OutlineColor;
                half   _OutlineWidth;
                float  _QuadGaitAmp;
                float  _QuadGaitSpeed;
                float  _QuadBodyHeight;
            CBUFFER_END

            float3 DeformQuadrupedOutlineWS(float3 posWS)
            {
                if (_QuadGaitAmp <= 0.001) return posWS;

                float3 col0 = float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20);
                float3 col1 = float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21);
                float3 col2 = float3(UNITY_MATRIX_M._m02, UNITY_MATRIX_M._m12, UNITY_MATRIX_M._m22);
                float sx = length(col0);
                float sy = max(1e-4, length(col1));

                float seed01 = saturate((sx / sy - 1.0) * 100.0);
                float phi = _Time.y * _QuadGaitSpeed + seed01 * 6.2831853;

                float3 rightWS  = col0 / max(1e-4, sx);
                float3 upWS     = SafeNormalize(col2);
                float3 fwdWS    = SafeNormalize(-col1);
                float3 originWS = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);

                float3 rel = posWS - originWS;
                float lx = dot(rel, rightWS);
                float ly = dot(rel, upWS);
                float lz = dot(rel, fwdWS);

                float H = max(0.30, _QuadBodyHeight * sy);
                float ny = saturate(ly / H);

                float legMask   = 1.0 - smoothstep(0.08, 0.46, ny);
                float frontSign = clamp(lz / (0.16 * H), -1.0, 1.0);
                float sideSign  = clamp(lx / (0.04 * H), -1.0, 1.0);
                float diagPair  = frontSign * sideSign;

                float legPhase  = phi - frontSign * 0.45;
                float swing     = sin(legPhase) * diagPair;
                float pawLift   = max(0.0, cos(legPhase) * diagPair);

                float dX = 0.0;
                float dY = pawLift * (0.085 * H) * legMask * _QuadGaitAmp;
                float dZ = swing   * (0.155 * H) * legMask * _QuadGaitAmp;

                float torsoMask = smoothstep(0.36, 0.85, ny);
                dY += sin(phi * 2.0 - 0.35) * (0.022 * H) * torsoMask * _QuadGaitAmp;

                float tailMask = smoothstep(-0.24 * H, -0.68 * H, lz) * smoothstep(0.16, 0.65, ny);
                dX += sin(phi - 1.15) * (0.068 * H) * tailMask * _QuadGaitAmp;

                float crestMask = smoothstep(0.75, 1.15, ly / H);
                dZ -= sin(phi * 2.0 - 0.85) * (0.022 * H) * crestMask * _QuadGaitAmp;

                return posWS + rightWS * dX + upWS * dY + fwdWS * dZ;
            }

            Varyings vertOutline(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 deformedWS = DeformQuadrupedOutlineWS(TransformObjectToWorld(IN.positionOS.xyz));
                float3 viewDirWS = SafeNormalize(GetWorldSpaceViewDir(deformedWS));
                float4 posCS = TransformWorldToHClip(deformedWS - viewDirWS * 0.010);
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
                float3 normalCS = TransformWorldToHClipDir(normalWS);

                float2 screenOffset = normalize(normalCS.xy + float2(1e-5, 1e-5)) * (_OutlineWidth * 0.0022) * posCS.w;
                posCS.xy += screenOffset;

                OUT.positionCS = posCS;
                OUT.fogFactor = ComputeFogFactor(posCS.z);
                return OUT;
            }

            half4 fragOutline(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half3 col = MixFog(_OutlineColor.rgb, IN.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
