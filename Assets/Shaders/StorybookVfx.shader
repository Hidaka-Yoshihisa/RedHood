Shader "RedHood/StorybookVfx"
{
    Properties
    {
        _BaseColor ("Edge Color", Color) = (0.95, 0.25, 0.35, 1)
        _CoreColor ("Core Color", Color) = (1.0, 0.97, 0.90, 1)
        _Progress ("Progress", Range(0, 1)) = 0.0
        _Mode ("VFX Mode", Float) = 0.0
        _Speed ("Scroll Speed", Float) = 3.5
        _Alpha ("Alpha", Range(0, 1)) = 0.92
        _HdrBoost ("HDR Core Boost", Range(1, 6)) = 2.65
        _SrcBlend ("Src Blend", Float) = 5.0
        _DstBlend ("Dst Blend", Float) = 1.0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        LOD 100

        Pass
        {
            Name "StorybookVfxPass"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite Off
            Blend [_SrcBlend] [_DstBlend]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float  fogFactor  : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float3 normalWS   : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                half  _Progress;
                half  _Mode;
                half  _Speed;
                half  _Alpha;
                half  _HdrBoost;
                half  _SrcBlend;
                half  _DstBlend;
            CBUFFER_END

            float vfxHash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float2 vfxHash22(float2 p)
            {
                float n = sin(dot(p, float2(41.0, 289.0)));
                return frac(float2(262144.0, 32768.0) * n);
            }

            float vfxNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = vfxHash21(i);
                float b = vfxHash21(i + float2(1.0, 0.0));
                float c = vfxHash21(i + float2(0.0, 1.0));
                float d = vfxHash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float vfxFbm(float2 p)
            {
                return vfxNoise(p) * 0.65 + vfxNoise(p * 2.13 + 3.7) * 0.35;
            }

            // Fast 3x3 cellular Voronoi noise for fantasy crystal/flame dissolve
            float vfxVoronoi(float2 p)
            {
                float2 g = floor(p);
                float2 f = frac(p);
                float minDist = 1.0;
                [unroll]
                for (int y = -1; y <= 1; y++)
                {
                    [unroll]
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 lattice = float2((float)x, (float)y);
                        float2 offset = vfxHash22(g + lattice);
                        float2 diff = lattice + offset - f;
                        minDist = min(minDist, dot(diff, diff));
                    }
                }
                return sqrt(minDist);
            }

            // Polar polygon radius helper for geometric fantasy magic circles
            float magicPolygonRadius(float theta, float sides, float radius)
            {
                float seg = 6.2831853 / sides;
                float halfSeg = seg * 0.5;
                float localA = fmod(theta + 62.831853, seg) - halfSeg;
                return radius * cos(halfSeg) / max(0.25, cos(localA));
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                return OUT;
            }

            half4 frag(Varyings IN, FRONT_FACE_TYPE frontFace : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float2 uv = IN.uv;
                float t = _Time.y * _Speed;
                float prog = saturate(_Progress);
                int mode = (int)(_Mode + 0.5);

                half shapeAlpha = 1.0h;
                half coreMask = 0.0h;
                half hdrScale = _HdrBoost;
                half3 edgeHdr = (mode == 7) ? (_BaseColor.rgb * 0.35h) : (_BaseColor.rgb * 1.38h);

                if (mode == 0)
                {
                    // 3D Fantasy Crescent Slash: dual-UV Voronoi flame wisps + blazing spine crest
                    float n1 = vfxFbm(float2(uv.x * 8.5 - t * 1.15, uv.y * 5.5));
                    float vor = 1.0 - saturate(vfxVoronoi(float2(uv.x * 6.5 - t * 0.95, uv.y * 4.2 + t * 0.25)));
                    float flame = n1 * 0.58 + vor * 0.56;

                    float edgeFade = smoothstep(0.0, 0.15, uv.x) * smoothstep(1.0, 0.64, uv.x);
                    float sweepMask = smoothstep(prog - 0.16, prog + 0.08, uv.x + 0.36);
                    float bladeBand = smoothstep(0.02, 0.22, uv.y) * smoothstep(1.0, 0.84, uv.y);

                    // Blazing sharp leading spine along outer blade curve (uv.y ~ 0.70..0.90)
                    float spineCrest = smoothstep(0.60, 0.82, uv.y) * smoothstep(0.98, 0.86, uv.y) * edgeFade * sweepMask;
                    float raw = edgeFade * sweepMask * bladeBand * (0.62 + 0.64 * flame) + spineCrest * 0.40;
                    float erode = prog * 0.54;
                    shapeAlpha = smoothstep(0.16 + erode, 0.34 + erode, raw);
                    coreMask = pow(saturate(smoothstep(0.58, 0.88, raw) * smoothstep(0.45, 0.86, uv.y) + spineCrest * 0.75), 1.6);
                }
                else if (mode == 1)
                {
                    // Arcane Double-Filament Shockwave Ring with Voronoi energy crackle
                    float n = vfxFbm(float2(uv.x * 14.0 + t * 0.55, uv.y * 5.0 - t * 0.85));
                    float vor = 1.0 - saturate(vfxVoronoi(float2(uv.x * 10.0 - t * 0.4, uv.y * 3.5)));
                    float outerFil = smoothstep(0.56, 0.78, uv.y) * smoothstep(0.98, 0.82, uv.y);
                    float innerFil = smoothstep(0.10, 0.25, uv.y) * smoothstep(0.42, 0.27, uv.y) * 0.68;
                    float rim = saturate(outerFil + innerFil);
                    float wave = 0.80 + 0.20 * sin(uv.x * 6.28318 * 10.0 + t * 2.4);
                    float raw = rim * wave * (0.66 + 0.36 * n + 0.34 * vor);
                    float erode = prog * 0.48;
                    shapeAlpha = smoothstep(0.16 + erode, 0.34 + erode, raw);
                    coreMask = pow(saturate(smoothstep(0.56, 0.86, raw) + outerFil * 0.35), 1.7);
                }
                else if (mode == 2)
                {
                    // Helical Fantasy Vortex / Mana Tornado: crisp twin counter-spirals + Voronoi sparks
                    float n = vfxFbm(float2(uv.x * 8.5 - t * 0.7, uv.y * 6.5 - t * 1.25));
                    float spiralA = pow(sin((uv.x * 4.0 + uv.y * 2.8 - t * 0.95) * 3.14159) * 0.5 + 0.5, 2.4);
                    float spiralB = pow(sin((uv.x * 3.0 - uv.y * 3.2 + t * 0.75) * 3.14159) * 0.5 + 0.5, 3.0) * 0.55;
                    float capFade = smoothstep(0.04, 0.22, uv.y) * smoothstep(1.0, 0.62, uv.y);
                    float val = saturate(spiralA + spiralB) * capFade * (0.68 + 0.54 * n);
                    float erode = prog * 0.50;
                    shapeAlpha = smoothstep(0.24 + erode, 0.42 + erode, val);
                    coreMask = pow(smoothstep(0.64, 0.92, val), 1.6);
                }
                else if (mode == 3)
                {
                    // Prismatic Energy Lance / Crystal Bolt: diamond-bright core + plasma sheath
                    float n = vfxNoise(float2(uv.x * 7.0, uv.y * 11.0 - t * 2.5));
                    float endTaper = smoothstep(0.0, 0.14, uv.y) * smoothstep(1.0, 0.76, uv.y);
                    float pulse = 0.84 + 0.16 * sin(uv.y * 20.0 - t * 3.4);
                    float fresnelBand = pow(saturate(sin(uv.x * 3.14159)), 0.75);
                    shapeAlpha = smoothstep(0.14, 0.34, endTaper * pulse * (0.76 + 0.38 * n));
                    coreMask = smoothstep(0.42, 0.84, endTaper * fresnelBand);
                }
                else if (mode == 4)
                {
                    // Enchanted Elemental Ground Zone: delicate luminous rim + subtle translucent wisps
                    float n = vfxFbm(float2(uv.x * 10.0 + t * 0.35, uv.y * 7.0 - t * 0.85));
                    float vor = 1.0 - saturate(vfxVoronoi(float2(uv.x * 8.0 - t * 0.25, uv.y * 5.0 - t * 0.6)));
                    float outerEdge = smoothstep(1.0, 0.78, uv.y);
                    float ring = smoothstep(0.72, 0.86, uv.y) * smoothstep(0.99, 0.88, uv.y);
                    float swirl = sin(uv.x * 6.28318 * 6.0 + uv.y * 5.0 - t * 1.5) * 0.5 + 0.5;
                    float wisps = outerEdge * smoothstep(0.25, 0.85, uv.y) * swirl * vor * (0.22 + 0.28 * n);
                    shapeAlpha = saturate(wisps * 0.42 + ring * 0.85);
                    coreMask = pow(saturate(ring * 0.72 + smoothstep(0.62, 0.90, wisps)), 1.6);
                    hdrScale = min(hdrScale, 1.75h);
                }
                else if (mode == 6)
                {
                    // 3D BakeMesh Fresnel Spirit Ghost with astral Voronoi starlight
                    half3 nWS = NormalizeNormalPerPixel(IN.normalWS);
                    nWS = IS_FRONT_VFACE(frontFace, nWS, -nWS);
                    half3 vWS = SafeNormalize(GetWorldSpaceViewDir(IN.positionWS));
                    half fresnel = pow(1.0h - saturate(dot(vWS, nWS)), 1.55h);
                    float wisp = vfxFbm(IN.positionWS.xy * 5.5 + float2(IN.positionWS.z * 3.5, -t * 1.3));
                    float starCell = 1.0 - saturate(vfxVoronoi(IN.positionWS.xy * 4.2 + float2(0.0, -t * 0.9)));
                    float raw = (0.20 + 0.92 * fresnel) * (0.64 + 0.42 * wisp + 0.28 * starCell);
                    float erode = prog * 0.60;
                    shapeAlpha = smoothstep(0.12 + erode, 0.34 + erode, raw);
                    coreMask = smoothstep(0.46, 0.84, fresnel * (0.76 + 0.42 * starCell));
                }
                else if (mode == 7)
                {
                    // Ground Impact Scorch / Ember Crater Decal (Alpha-blended)
                    float n = vfxFbm(float2(uv.x * 11.0, uv.y * 5.0 - prog * 0.6));
                    float radial = smoothstep(1.0, 0.35, uv.y);
                    float blastRing = smoothstep(0.32, 0.58, uv.y) * smoothstep(0.96, 0.68, uv.y);
                    float raw = (radial * 0.60 + blastRing * 0.75) * (0.58 + 0.68 * n);
                    float erode = prog * 0.68;
                    shapeAlpha = smoothstep(0.16 + erode, 0.36 + erode, raw);
                    coreMask = saturate(blastRing * n * 1.45) * saturate(1.0 - prog * 2.6);
                    hdrScale = lerp(1.0h, _HdrBoost, saturate(1.0 - prog * 2.4));
                }
                else if (mode == 8)
                {
                    // 3D Fantasy Geometric Magic Circle (魔法陣: crisp filigree lines, hollow center so character stays razor-sharp!)
                    float r = uv.y;
                    float theta = uv.x * 6.2831853;

                    // Outer twin filigree circles + rotating arcane rune blocks
                    float ringOuter = 1.0 - smoothstep(0.0, 0.018, abs(r - 0.95));
                    float ringMid   = 1.0 - smoothstep(0.0, 0.015, abs(r - 0.82));
                    float ringInner = 1.0 - smoothstep(0.0, 0.014, abs(r - 0.42));

                    float runeBand = smoothstep(0.835, 0.855, r) * smoothstep(0.935, 0.915, r);
                    float runeCell = frac((uv.x + t * 0.025) * 28.0);
                    float runeHash = step(0.36, vfxHash21(float2(floor((uv.x + t * 0.025) * 28.0), 7.0)));
                    float runes = runeBand * smoothstep(0.18, 0.28, runeCell) * smoothstep(0.82, 0.72, runeCell) * runeHash;

                    // Inscribed 6-point Hexagram (two interlocked rotating equilateral triangles, clear inside r < 0.36)
                    float triA = magicPolygonRadius(theta + t * 0.14, 3.0, 0.81);
                    float triB = magicPolygonRadius(theta + 1.0471975 + t * 0.14, 3.0, 0.81);
                    float lineTriA = (1.0 - smoothstep(0.0, 0.017, abs(r - triA))) * step(r, 0.83);
                    float lineTriB = (1.0 - smoothstep(0.0, 0.017, abs(r - triB))) * step(r, 0.83);

                    // Counter-rotating inner compass ticks (leaving r < 0.38 completely open for Red Hood!)
                    float spokeWave = abs(sin((theta - t * 0.08) * 6.0));
                    float spokes = smoothstep(0.975, 0.999, spokeWave) * smoothstep(0.42, 0.46, r) * smoothstep(0.82, 0.78, r);

                    float sigil = saturate(ringOuter + ringMid + ringInner * 0.80 + runes * 0.88 + lineTriA * 0.92 + lineTriB * 0.92 + spokes * 0.75);
                    float rimHalo = smoothstep(0.70, 0.94, r) * smoothstep(1.0, 0.95, r) * 0.16;
                    float erode = prog * 0.44;

                    shapeAlpha = saturate(smoothstep(0.06 + erode * 0.5, 0.28 + erode, sigil) + rimHalo * (1.0 - prog));
                    coreMask = pow(saturate(sigil * 0.78), 1.85);
                    hdrScale = min(hdrScale, 2.05h);
                }
                else if (mode == 9)
                {
                    // 3D Rising Impact Crown (flared cylinder: crisp jewel-toned flame spikes)
                    float vor = 1.0 - saturate(vfxVoronoi(float2(uv.x * 11.0, uv.y * 3.5 - t * 1.4)));
                    float spikes = 0.50 + 0.28 * sin(uv.x * 6.28318 * 9.0 + t * 1.2) + 0.24 * sin(uv.x * 6.28318 * 15.0 - t * 1.8);
                    float heightLimit = saturate(spikes * (1.02 - prog * 0.55));
                    float crownMask = smoothstep(heightLimit, heightLimit - 0.26, uv.y) * smoothstep(0.0, 0.12, uv.y);
                    float baseHot = smoothstep(0.36, 0.04, uv.y) * crownMask;
                    float raw = crownMask * (0.55 + 0.62 * vor);
                    shapeAlpha = smoothstep(0.20, 0.40, raw) * 0.88h;
                    coreMask = pow(saturate(baseHot * 0.75 + smoothstep(0.62, 0.92, raw) * 0.55), 1.7);
                    hdrScale = min(hdrScale, 2.15h);
                }
                else if (mode == 10)
                {
                    // 3D Volumetric Voronoi Fireball Explosion Dome (pole-free stereographic 3D projection: white-gold core -> fiery orange/crimson magma fissures + dark billowing toon smoke!)
                    half3 nWS = NormalizeNormalPerPixel(IN.normalWS);
                    nWS = IS_FRONT_VFACE(frontFace, nWS, -nWS);
                    half3 vWS = SafeNormalize(GetWorldSpaceViewDir(IN.positionWS));
                    float ndotv = saturate(dot(nWS, vWS));

                    // Singularity-free stereographic hemisphere projection (zero pole pinch, zero UV seam!)
                    float2 sphereP = nWS.xz / (0.62 + saturate(nWS.y) * 0.68);
                    float2 drift = float2(t * 0.08, -t * 0.22);
                    float vor1 = vfxVoronoi(sphereP * 2.65 + drift);
                    float vor2 = vfxVoronoi(sphereP * 4.80 - drift * 1.3 + float2(2.1, 1.4));
                    float fbm = vfxFbm(sphereP * 3.60 + drift * 1.6);

                    float billowLobe = (1.0 - saturate(vor1)) * 0.66 + fbm * 0.46;
                    float magmaCrack = smoothstep(0.32, 0.64, vor1 * 0.68 + vor2 * 0.42) * saturate(1.05 - prog * 0.72);
                    float flashPhase = saturate(1.0 - prog * 3.6);
                    float groundBlend = smoothstep(0.0, 0.11, uv.y);
                    float rimSoft = smoothstep(0.02, 0.22, ndotv);

                    float erode = prog * 0.82;
                    shapeAlpha = smoothstep(0.14 + erode, 0.34 + erode, billowLobe + flashPhase * 0.55) * groundBlend * rimSoft;

                    // 3-stop fiery palette (Charcoal Smoke -> Rich Fiery Orange/Crimson -> White-Gold Core, avoiding pastel pink!)
                    half3 fieryMid = lerp(_BaseColor.rgb * 1.95h, half3(1.0h, 0.52h, 0.10h) * 2.10h, 0.48h);
                    half3 darkSmoke = lerp(_BaseColor.rgb * 0.15h, half3(0.11h, 0.08h, 0.10h), 0.72h);
                    float smokeCool = saturate((prog - 0.08) * 1.85) * (1.0 - magmaCrack * 0.88);
                    edgeHdr = lerp(fieryMid, darkSmoke, (half)smokeCool);
                    coreMask = saturate(flashPhase * 0.88 + pow(magmaCrack, 1.25) * 1.15 + pow(ndotv, 1.8) * saturate(1.0 - prog * 1.8) * 0.45);
                    hdrScale = lerp(_HdrBoost * 1.12h, 1.35h, (half)prog);
                }
                else if (mode == 11)
                {
                    // Organic Bubbling Wine & Blazing Hellfire Puddle (spilled liquid silhouette + swirling fire currents + round boiling bubbles)
                    float r = uv.y;
                    float theta = uv.x * 6.2831853;
                    float2 p = float2(cos(theta), sin(theta)) * r;

                    float warp = vfxFbm(p * 3.0 + float2(t * 0.10, -t * 0.14)) * 0.26 + vfxNoise(p * 6.4 - t * 0.22) * 0.10;
                    float organicR = r + warp - 0.16;
                    float puddle = smoothstep(0.98, 0.72, organicR);
                    float puddleRim = smoothstep(0.58, 0.80, organicR) * puddle;

                    // Swirling FBM fire tongues + small round boiling droplets (vorB < 0.16 at cell centers, no polygonal cell borders!)
                    float swirlA = vfxFbm(p * 3.8 + float2(sin(t * 0.3) * 0.4, -t * 0.75));
                    float swirlB = vfxFbm(p * 6.5 + float2(-t * 0.25, -t * 1.05));
                    float flameCurrents = smoothstep(0.42, 0.80, swirlA * 0.62 + swirlB * 0.48 + puddleRim * 0.28) * puddle;

                    float vorB = vfxVoronoi(p * 5.8 + float2(sin(t * 0.4) * 0.3, -t * 0.35));
                    float roundBubbles = smoothstep(0.15, 0.04, vorB) * puddle * smoothstep(0.85, 0.25, organicR);

                    edgeHdr = lerp(_BaseColor.rgb * 0.42h, _BaseColor.rgb * 1.65h, (half)saturate(flameCurrents + puddleRim * 0.55));
                    shapeAlpha = puddle * saturate(0.52 + flameCurrents * 0.44 + roundBubbles * 0.45);
                    coreMask = pow(saturate(flameCurrents * 0.80 + roundBubbles * 0.95 + puddleRim * 0.45), 1.65);
                    hdrScale = min(hdrScale, 2.15h);
                }
                else if (mode == 12)
                {
                    // Creeping Thorny Bramble Vines & Toxic Spore Patch (organic briar tendrils, zero geometric circles)
                    float r = uv.y;
                    float theta = uv.x * 6.2831853;
                    float2 p = float2(cos(theta), sin(theta)) * r;

                    float patchWarp = vfxFbm(p * 4.0) * 0.28;
                    float patchMask = smoothstep(0.98, 0.66, r + patchWarp - 0.14);

                    float curlA = theta + r * 3.2 + (vfxFbm(p * 3.6) - 0.5) * 2.1;
                    float curlB = theta - r * 2.6 + (vfxNoise(p * 5.0) - 0.5) * 1.8;
                    float vineA = smoothstep(0.76, 0.96, abs(sin(curlA * 4.0)));
                    float vineB = smoothstep(0.80, 0.97, abs(sin(curlB * 3.0)));
                    float vines = saturate(vineA + vineB * 0.85) * patchMask;

                    float sporeCell = 1.0 - saturate(vfxVoronoi(p * 5.6 + float2(0.0, -t * 0.16)));
                    float spores = smoothstep(0.60, 0.88, sporeCell) * patchMask;

                    edgeHdr = lerp(_BaseColor.rgb * 0.44h, _BaseColor.rgb * 1.42h, (half)saturate(vines * 0.85 + spores * 0.65));
                    shapeAlpha = patchMask * saturate(0.24 + vines * 0.70 + spores * 0.55);
                    coreMask = pow(saturate(spores * 0.92 + vines * 0.36), 1.55);
                    hdrScale = min(hdrScale, 1.95h);
                }
                else if (mode == 13)
                {
                    // Surging Martial-Arts Battle-Ki Shock-Aura (crisp outward ki ripples + sharp flame perimeter, clean translucent interior)
                    float r = uv.y;
                    float theta = uv.x * 6.2831853;
                    float2 p = float2(cos(theta), sin(theta)) * r;

                    float innerClear = smoothstep(0.32, 0.50, r);
                    float wavePhase = frac(r * 2.4 - t * 0.55 + vfxFbm(p * 3.2) * 0.22);
                    float kiRipple = smoothstep(0.72, 0.92, wavePhase) * smoothstep(1.0, 0.93, wavePhase) * smoothstep(0.92, 0.52, r);

                    float2 rimDir = float2(cos(theta), sin(theta));
                    float flameWarp = vfxFbm(rimDir * 4.8 + float2(0.0, -t * 0.95));
                    float tipR = 0.86 + 0.13 * flameWarp;
                    float outerRim = smoothstep(tipR - 0.13, tipR - 0.03, r) * smoothstep(tipR + 0.02, tipR - 0.05, r);
                    float radialStreaks = pow(abs(sin(theta * 18.0 + flameWarp * 4.5)), 5.0) * smoothstep(0.60, 0.88, r) * smoothstep(0.98, 0.86, r) * 0.45;

                    float raw = innerClear * saturate(kiRipple * 0.65 + outerRim * 0.98 + radialStreaks);
                    float erode = prog * 0.42;
                    shapeAlpha = smoothstep(0.08 + erode * 0.5, 0.30 + erode, raw);
                    coreMask = pow(saturate(outerRim * 0.90 + kiRipple * 0.65 + radialStreaks), 1.55);
                    hdrScale = min(hdrScale, 2.10h);
                }
                else if (mode == 14)
                {
                    // Clean Dashed Throw Target Reticle (for lobbed Apple Bombs & Wine Bottles — no magic runes!)
                    float dash = smoothstep(0.18, 0.28, frac(uv.x * 8.0 + t * 0.12)) * smoothstep(0.88, 0.78, frac(uv.x * 8.0 + t * 0.12));
                    float outerBand = smoothstep(0.60, 0.76, uv.y) * smoothstep(0.98, 0.84, uv.y) * dash;
                    float innerBand = smoothstep(0.08, 0.20, uv.y) * smoothstep(0.34, 0.22, uv.y) * 0.65;
                    shapeAlpha = saturate(outerBand + innerBand) * (1.0 - prog * 0.30);
                    coreMask = saturate(outerBand * 0.82);
                    hdrScale = min(hdrScale, 1.95h);
                }
                else if (mode == 15)
                {
                    // 3D Faceted Ice Crystal Shards & Prismatic Pillars
                    half3 nWS = NormalizeNormalPerPixel(IN.normalWS);
                    nWS = IS_FRONT_VFACE(frontFace, nWS, -nWS);
                    half3 vWS = SafeNormalize(GetWorldSpaceViewDir(IN.positionWS));
                    half rim = pow(1.0h - saturate(dot(vWS, nWS)), 1.35h);
                    float facet = 1.0 - saturate(vfxVoronoi(float2(uv.x * 4.0, uv.y * 5.0)));
                    float tipGlow = smoothstep(0.18, 0.94, uv.y);
                    float erode = saturate((prog - 0.52) * 2.1);
                    shapeAlpha = saturate((0.56 + rim * 0.52 + facet * 0.34) * (1.0 - erode));
                    coreMask = saturate(rim * 0.76 + tipGlow * 0.56 + facet * 0.30);
                    hdrScale = min(hdrScale, 2.35h);
                }
                else
                {
                    // Mode 5: Wolf Telegraph Lane — crisp, high-readability warning chevrons (Alpha-blended)
                    float edgeX = smoothstep(0.0, 0.12, uv.x) * smoothstep(1.0, 0.88, uv.x);
                    float border = (uv.x < 0.12 || uv.x > 0.88) ? 1.0 : 0.0;
                    float chevronY = uv.y * 6.0 - abs(uv.x - 0.5) * 1.8 - t * 1.5;
                    float stripe = smoothstep(0.45, 0.65, frac(chevronY));
                    shapeAlpha = edgeX * (0.28 + 0.42 * stripe + 0.30 * border);
                    coreMask = saturate(border * 0.85 + stripe * 0.45);
                    hdrScale = 1.25h;
                }

                half3 coreHdr = _CoreColor.rgb * hdrScale;
                half3 col = lerp(edgeHdr, coreHdr, coreMask);

                // Avoid MixFog brightening dark pixels when using Additive blending (_DstBlend == 1)
                if (_DstBlend > 1.5h)
                {
                    col = MixFog(col, IN.fogFactor);
                }

                half finalAlpha = saturate(shapeAlpha * _Alpha * (1.0h - prog * 0.15h));
                return half4(col, finalAlpha);
            }
            ENDHLSL
        }
    }
}
