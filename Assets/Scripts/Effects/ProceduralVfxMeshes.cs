using System.Collections.Generic;
using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Cached procedural 3D meshes and radial spark sprite texture for stylized URP toon VFX.
    /// </summary>
    public static class ProceduralVfxMeshes
    {
        private static Mesh _crescentArc;
        private static Mesh _hollowRing;
        private static Mesh _tornadoCone;
        private static Mesh _impactCrown;
        private static Mesh _energyLance;
        private static Mesh _softDisc;
        private static Mesh _telegraphQuad;
        private static Mesh _afterimageSilhouette;
        private static Mesh _fireballDome;
        private static Mesh _flamePillar;
        private static Mesh _thornVineRing;
        private static Mesh _crystalSpikeCluster;
        private static Texture2D _sparkSprite;
        private static Texture2D _fantasyStarTex;
        private static Texture2D _streakTex;
        private static Texture2D _softSmokeTex;

        /// <summary>
        /// True 3D volumetric double-beveled crescent slash mesh (3-row cross-section with raised spine crest).
        /// </summary>
        public static Mesh GetCrescentArc()
        {
            if (_crescentArc != null) return _crescentArc;

            const int segs = 34;
            float startDeg = -82f;
            float endDeg = 82f;
            float rIn = 0.38f;
            float rOut = 1.04f;

            var verts = new Vector3[(segs + 1) * 3];
            var uvs = new Vector2[(segs + 1) * 3];
            var tris = new List<int>(segs * 12);

            for (int i = 0; i <= segs; i++)
            {
                float u = (float)i / segs;
                float ang = Mathf.Lerp(startDeg, endDeg, u) * Mathf.Deg2Rad;
                float taper = Mathf.Max(0f, Mathf.Sin(u * Mathf.PI));
                float localIn = Mathf.Lerp(0.86f, rIn, taper);
                float localOut = Mathf.Lerp(0.91f, rOut, Mathf.Pow(taper, 0.32f));
                float localSpine = Mathf.Lerp(localIn, localOut, 0.74f);
                float spineY = taper * 0.18f;

                float sinA = Mathf.Sin(ang);
                float cosA = Mathf.Cos(ang);

                int vBase = i * 3;
                verts[vBase]     = new Vector3(sinA * localIn, -0.02f * taper, cosA * localIn);
                verts[vBase + 1] = new Vector3(sinA * localSpine, spineY, cosA * localSpine);
                verts[vBase + 2] = new Vector3(sinA * localOut, 0.03f * taper, cosA * localOut);

                uvs[vBase]     = new Vector2(u, 0f);
                uvs[vBase + 1] = new Vector2(u, 0.72f);
                uvs[vBase + 2] = new Vector2(u, 1f);

                if (i < segs)
                {
                    int b0 = i * 3;
                    int b1 = (i + 1) * 3;
                    // Inner bevel strip (row 0 -> row 1)
                    tris.Add(b0);
                    tris.Add(b0 + 1);
                    tris.Add(b1 + 1);
                    tris.Add(b0);
                    tris.Add(b1 + 1);
                    tris.Add(b1);
                    // Outer cutting bevel strip (row 1 -> row 2)
                    tris.Add(b0 + 1);
                    tris.Add(b0 + 2);
                    tris.Add(b1 + 2);
                    tris.Add(b0 + 1);
                    tris.Add(b1 + 2);
                    tris.Add(b1 + 1);
                }
            }

            _crescentArc = BuildMesh("VfxCrescentArc3D", verts, uvs, tris.ToArray());
            return _crescentArc;
        }

        /// <summary>
        /// 3D flared open-ended cylinder crown mesh for rising fantasy shockwaves and flame-pillar bases.
        /// </summary>
        public static Mesh GetImpactCrownMesh()
        {
            if (_impactCrown != null) return _impactCrown;

            const int segs = 32;
            const float rBottom = 0.56f;
            const float rTop = 1.04f;
            const float height = 0.90f;

            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new List<int>(segs * 6);

            for (int i = 0; i <= segs; i++)
            {
                float u = (float)i / segs;
                float ang = u * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);

                verts[i * 2]     = new Vector3(c * rBottom, 0.02f, s * rBottom);
                verts[i * 2 + 1] = new Vector3(c * rTop, height, s * rTop);
                uvs[i * 2]       = new Vector2(u, 0f);
                uvs[i * 2 + 1]   = new Vector2(u, 1f);

                if (i < segs)
                {
                    int b = i * 2;
                    tris.Add(b);
                    tris.Add(b + 1);
                    tris.Add(b + 3);
                    tris.Add(b);
                    tris.Add(b + 3);
                    tris.Add(b + 2);
                }
            }

            _impactCrown = BuildMesh("VfxImpactCrown3D", verts, uvs, tris.ToArray());
            return _impactCrown;
        }

        public static Mesh GetHollowRing()
        {
            if (_hollowRing != null) return _hollowRing;

            const int segs = 36;
            float rIn = 0.56f;
            float rOut = 1.0f;
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new List<int>(segs * 6);

            for (int i = 0; i <= segs; i++)
            {
                float u = (float)i / segs;
                float ang = u * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);

                verts[i * 2] = new Vector3(c * rIn, 0f, s * rIn);
                verts[i * 2 + 1] = new Vector3(c * rOut, 0.03f, s * rOut);
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);

                if (i < segs)
                {
                    int b = i * 2;
                    tris.Add(b);
                    tris.Add(b + 1);
                    tris.Add(b + 3);
                    tris.Add(b);
                    tris.Add(b + 3);
                    tris.Add(b + 2);
                }
            }

            _hollowRing = BuildMesh("VfxHollowRing", verts, uvs, tris.ToArray());
            return _hollowRing;
        }

        public static Mesh GetTornadoCone()
        {
            if (_tornadoCone != null) return _tornadoCone;

            const int radSegs = 28;
            const int hSegs = 8;
            var verts = new Vector3[(radSegs + 1) * (hSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * hSegs * 6);

            for (int y = 0; y <= hSegs; y++)
            {
                float v = (float)y / hSegs;
                float radius = Mathf.Lerp(0.40f, 1.05f, Mathf.Pow(v, 0.72f));
                float height = v * 1.75f;
                float twist = v * 0.9f;
                for (int x = 0; x <= radSegs; x++)
                {
                    float u = (float)x / radSegs;
                    float ang = u * Mathf.PI * 2f + twist;
                    int idx = y * (radSegs + 1) + x;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * radius, height, Mathf.Sin(ang) * radius);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            for (int y = 0; y < hSegs; y++)
            {
                for (int x = 0; x < radSegs; x++)
                {
                    int row0 = y * (radSegs + 1);
                    int row1 = (y + 1) * (radSegs + 1);
                    tris.Add(row0 + x);
                    tris.Add(row1 + x);
                    tris.Add(row1 + x + 1);
                    tris.Add(row0 + x);
                    tris.Add(row1 + x + 1);
                    tris.Add(row0 + x + 1);
                }
            }

            _tornadoCone = BuildMesh("VfxTornadoCone", verts, uvs, tris.ToArray());
            return _tornadoCone;
        }

        public static Mesh GetEnergyLance()
        {
            if (_energyLance != null) return _energyLance;

            const int radSegs = 16;
            const int lenSegs = 10;
            var verts = new Vector3[(radSegs + 1) * (lenSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * lenSegs * 6);

            for (int l = 0; l <= lenSegs; l++)
            {
                float v = (float)l / lenSegs; // 0 tail (-Z) -> 1 tip (+Z)
                float z = Mathf.Lerp(-1.0f, 1.0f, v);
                float profile = Mathf.Max(0f, Mathf.Sin(v * Mathf.PI));
                float r = Mathf.Max(0.005f, Mathf.Pow(profile, 0.55f) * 0.52f);
                for (int c = 0; c <= radSegs; c++)
                {
                    float u = (float)c / radSegs;
                    float ang = u * Mathf.PI * 2f;
                    int idx = l * (radSegs + 1) + c;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.78f, z);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            for (int l = 0; l < lenSegs; l++)
            {
                for (int c = 0; c < radSegs; c++)
                {
                    int row0 = l * (radSegs + 1);
                    int row1 = (l + 1) * (radSegs + 1);
                    tris.Add(row0 + c);
                    tris.Add(row0 + c + 1);
                    tris.Add(row1 + c + 1);
                    tris.Add(row0 + c);
                    tris.Add(row1 + c + 1);
                    tris.Add(row1 + c);
                }
            }

            _energyLance = BuildMesh("VfxEnergyLance", verts, uvs, tris.ToArray());
            return _energyLance;
        }

        public static Mesh GetSoftDisc()
        {
            if (_softDisc != null) return _softDisc;

            const int radSegs = 32;
            var verts = new Vector3[(radSegs + 1) * 2];
            var uvs = new Vector2[(radSegs + 1) * 2];
            var tris = new List<int>(radSegs * 6);

            for (int i = 0; i <= radSegs; i++)
            {
                float u = (float)i / radSegs;
                float ang = u * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);
                verts[i * 2] = new Vector3(0f, 0f, 0f);
                verts[i * 2 + 1] = new Vector3(c, 0f, s);
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);

                if (i < radSegs)
                {
                    int b = i * 2;
                    tris.Add(b);
                    tris.Add(b + 3);
                    tris.Add(b + 1);
                    tris.Add(b);
                    tris.Add(b + 2);
                    tris.Add(b + 3);
                }
            }

            _softDisc = BuildMesh("VfxSoftDisc", verts, uvs, tris.ToArray());
            return _softDisc;
        }

        public static Mesh GetTelegraphQuad()
        {
            if (_telegraphQuad != null) return _telegraphQuad;

            var verts = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, 0.5f),
                new Vector3(-0.5f, 0f, 0.5f)
            };
            var uvs = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            };
            var tris = new[] { 0, 2, 1, 0, 3, 2 };
            _telegraphQuad = BuildMesh("VfxTelegraphQuad", verts, uvs, tris);
            return _telegraphQuad;
        }

        /// <summary>
        /// Stylized standing hooded-cloak silhouette mesh (~1.35m tall) used for Mikiri & Shura Awakening afterimages.
        /// </summary>
        public static Mesh GetAfterimageSilhouette()
        {
            if (_afterimageSilhouette != null) return _afterimageSilhouette;

            const int radSegs = 14;
            float[] heights = { 0.06f, 0.42f, 0.86f, 1.14f, 1.38f };
            float[] radiiX  = { 0.48f, 0.36f, 0.34f, 0.25f, 0.05f };
            float[] radiiZ  = { 0.44f, 0.32f, 0.28f, 0.24f, 0.05f };
            int rings = heights.Length;

            var verts = new Vector3[(radSegs + 1) * rings];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * (rings - 1) * 6);

            for (int r = 0; r < rings; r++)
            {
                float v = (float)r / (rings - 1);
                for (int s = 0; s <= radSegs; s++)
                {
                    float u = (float)s / radSegs;
                    float ang = u * Mathf.PI * 2f;
                    int idx = r * (radSegs + 1) + s;
                    float zFlare = r <= 1 && Mathf.Sin(ang) < 0f ? 1.25f : 1.0f;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * radiiX[r], heights[r], Mathf.Sin(ang) * radiiZ[r] * zFlare);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < radSegs; s++)
                {
                    int row0 = r * (radSegs + 1);
                    int row1 = (r + 1) * (radSegs + 1);
                    tris.Add(row0 + s);
                    tris.Add(row1 + s);
                    tris.Add(row1 + s + 1);
                    tris.Add(row0 + s);
                    tris.Add(row1 + s + 1);
                    tris.Add(row0 + s + 1);
                }
            }

            _afterimageSilhouette = BuildMesh("VfxAfterimageSilhouette", verts, uvs, tris.ToArray());
            return _afterimageSilhouette;
        }

        /// <summary>
        /// 3D UV-mapped explosion hemisphere dome (radius ~1.0, height ~0.92) for volumetric Voronoi fireball blasts.
        /// </summary>
        public static Mesh GetFireballDomeMesh()
        {
            if (_fireballDome != null) return _fireballDome;

            const int radSegs = 24;
            const int elevSegs = 10;
            var verts = new Vector3[(radSegs + 1) * (elevSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * elevSegs * 6);

            for (int e = 0; e <= elevSegs; e++)
            {
                float v = (float)e / elevSegs;
                float phi = v * Mathf.PI * 0.5f;
                float r = Mathf.Cos(phi);
                float y = Mathf.Sin(phi) * 0.94f;
                for (int s = 0; s <= radSegs; s++)
                {
                    float u = (float)s / radSegs;
                    float theta = u * Mathf.PI * 2f;
                    // Subtle organic lobing so the fireball silhouette feels hand-crafted rather than a rigid CAD sphere
                    float lobe = 1.0f + 0.05f * Mathf.Sin(theta * 5f + v * 4f) * Mathf.Sin(v * Mathf.PI);
                    int idx = e * (radSegs + 1) + s;
                    verts[idx] = new Vector3(Mathf.Cos(theta) * r * lobe, y, Mathf.Sin(theta) * r * lobe);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            for (int e = 0; e < elevSegs; e++)
            {
                for (int s = 0; s < radSegs; s++)
                {
                    int row0 = e * (radSegs + 1);
                    int row1 = (e + 1) * (radSegs + 1);
                    tris.Add(row0 + s);
                    tris.Add(row1 + s);
                    tris.Add(row1 + s + 1);
                    tris.Add(row0 + s);
                    tris.Add(row1 + s + 1);
                    tris.Add(row0 + s + 1);
                }
            }

            _fireballDome = BuildMesh("VfxFireballDome3D", verts, uvs, tris.ToArray());
            return _fireballDome;
        }

        /// <summary>
        /// Tall 3D twisted flame/thunder column cylinder (normalized height 1.0, base flare -> helical column).
        /// </summary>
        public static Mesh GetFlamePillarMesh()
        {
            if (_flamePillar != null) return _flamePillar;

            const int radSegs = 22;
            const int hSegs = 10;
            var verts = new Vector3[(radSegs + 1) * (hSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * hSegs * 6);

            for (int y = 0; y <= hSegs; y++)
            {
                float v = (float)y / hSegs;
                float baseFlare = Mathf.Exp(-v * 6.5f) * 0.34f;
                float topTaper = Mathf.Lerp(0.56f, 0.36f, v);
                float radius = topTaper + baseFlare;
                float twist = v * 1.45f;
                for (int x = 0; x <= radSegs; x++)
                {
                    float u = (float)x / radSegs;
                    float ang = u * Mathf.PI * 2f + twist;
                    float flute = 1.0f + 0.08f * Mathf.Sin(u * Mathf.PI * 2f * 6f);
                    int idx = y * (radSegs + 1) + x;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * radius * flute, v, Mathf.Sin(ang) * radius * flute);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            for (int y = 0; y < hSegs; y++)
            {
                for (int x = 0; x < radSegs; x++)
                {
                    int row0 = y * (radSegs + 1);
                    int row1 = (y + 1) * (radSegs + 1);
                    tris.Add(row0 + x);
                    tris.Add(row1 + x);
                    tris.Add(row1 + x + 1);
                    tris.Add(row0 + x);
                    tris.Add(row1 + x + 1);
                    tris.Add(row0 + x + 1);
                }
            }

            _flamePillar = BuildMesh("VfxFlamePillar3D", verts, uvs, tris.ToArray());
            return _flamePillar;
        }

        /// <summary>
        /// 3D intertwined thorny vine wreath mesh (unit radius ~0.88) with protruding 3D briar spikes for Berry Traps & Bramble Snares.
        /// </summary>
        public static Mesh GetThornVineRingMesh()
        {
            if (_thornVineRing != null) return _thornVineRing;

            var verts = new List<Vector3>(512);
            var uvs = new List<Vector2>(512);
            var tris = new List<int>(1024);

            // Two braided organic vine tubes + 14 sharp 3D thorn cones
            for (int strand = 0; strand < 2; strand++)
            {
                const int ringSegs = 32;
                const int tubeSegs = 5;
                int baseVert = verts.Count;
                float phase = strand * Mathf.PI;

                for (int i = 0; i <= ringSegs; i++)
                {
                    float u = (float)i / ringSegs;
                    float theta = u * Mathf.PI * 2f;
                    float braidR = 0.82f + 0.09f * Mathf.Cos(theta * 5f + phase);
                    float braidY = 0.085f + 0.045f * Mathf.Sin(theta * 5f + phase);
                    Vector3 center = new Vector3(Mathf.Cos(theta) * braidR, braidY, Mathf.Sin(theta) * braidR);
                    Vector3 radial = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));

                    for (int t = 0; t <= tubeSegs; t++)
                    {
                        float tv = (float)t / tubeSegs;
                        float phi = tv * Mathf.PI * 2f;
                        const float tubeR = 0.055f;
                        Vector3 offset = radial * (Mathf.Cos(phi) * tubeR) + Vector3.up * (Mathf.Sin(phi) * tubeR);
                        verts.Add(center + offset);
                        uvs.Add(new Vector2(u, tv));
                    }
                }

                for (int i = 0; i < ringSegs; i++)
                {
                    for (int t = 0; t < tubeSegs; t++)
                    {
                        int r0 = baseVert + i * (tubeSegs + 1);
                        int r1 = baseVert + (i + 1) * (tubeSegs + 1);
                        tris.Add(r0 + t);
                        tris.Add(r1 + t);
                        tris.Add(r1 + t + 1);
                        tris.Add(r0 + t);
                        tris.Add(r1 + t + 1);
                        tris.Add(r0 + t + 1);
                    }
                }
            }

            // Protruding 3D briar thorns angled upward and outward
            const int thornCount = 14;
            for (int k = 0; k < thornCount; k++)
            {
                float theta = (k / (float)thornCount) * Mathf.PI * 2f;
                float r = 0.82f + 0.07f * Mathf.Cos(theta * 5f);
                Vector3 root = new Vector3(Mathf.Cos(theta) * r, 0.09f, Mathf.Sin(theta) * r);
                Vector3 outDir = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));
                Vector3 tangent = new Vector3(-Mathf.Sin(theta), 0f, Mathf.Cos(theta));
                float tiltSign = (k % 2 == 0) ? 1f : -0.6f;
                Vector3 tip = root + outDir * (0.16f * tiltSign) + Vector3.up * 0.26f + tangent * 0.06f;

                int b = verts.Count;
                const float br = 0.052f;
                verts.Add(root + outDir * br);
                verts.Add(root + tangent * br);
                verts.Add(root - outDir * br);
                verts.Add(root - tangent * br);
                verts.Add(tip);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(0.25f, 0f));
                uvs.Add(new Vector2(0.5f, 0f));
                uvs.Add(new Vector2(0.75f, 0f));
                uvs.Add(new Vector2(0.5f, 1f));

                for (int s = 0; s < 4; s++)
                {
                    int n = (s + 1) % 4;
                    tris.Add(b + s);
                    tris.Add(b + 4);
                    tris.Add(b + n);
                }
            }

            _thornVineRing = BuildMesh("VfxThornVineRing3D", verts.ToArray(), uvs.ToArray(), tris.ToArray());
            return _thornVineRing;
        }

        /// <summary>
        /// Cluster of 7 angled 3D faceted crystal shards jutting out of the ground for Stage 2 Glacial Frost Nova.
        /// </summary>
        public static Mesh GetCrystalSpikeClusterMesh()
        {
            if (_crystalSpikeCluster != null) return _crystalSpikeCluster;

            var verts = new List<Vector3>(160);
            var uvs = new List<Vector2>(160);
            var tris = new List<int>(320);

            for (int c = 0; c < 7; c++)
            {
                bool isCenter = (c == 0);
                float ang = isCenter ? 0f : ((c - 1) / 6f) * Mathf.PI * 2f + 0.25f;
                Vector3 basePos = isCenter
                    ? Vector3.zero
                    : new Vector3(Mathf.Cos(ang) * 0.48f, 0f, Mathf.Sin(ang) * 0.48f);
                Vector3 axis = isCenter
                    ? Vector3.up
                    : (Vector3.up * 1.15f + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 0.58f).normalized;
                float height = isCenter ? 1.28f : (c % 2 == 0 ? 0.96f : 0.78f);
                float width = isCenter ? 0.22f : 0.16f;

                Quaternion rot = Quaternion.FromToRotation(Vector3.up, axis);
                int b = verts.Count;
                const int sides = 5;
                for (int ring = 0; ring < 2; ring++)
                {
                    float y = ring == 0 ? 0f : height * 0.68f;
                    float r = ring == 0 ? width * 0.85f : width;
                    for (int s = 0; s <= sides; s++)
                    {
                        float u = (float)s / sides;
                        float a = u * Mathf.PI * 2f;
                        verts.Add(basePos + rot * new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                        uvs.Add(new Vector2(u, ring * 0.68f));
                    }
                }

                int tipIdx = verts.Count;
                verts.Add(basePos + rot * new Vector3(0f, height, 0f));
                uvs.Add(new Vector2(0.5f, 1f));

                int stride = sides + 1;
                for (int s = 0; s < sides; s++)
                {
                    int r0 = b + s;
                    int r1 = b + stride + s;
                    tris.Add(r0);
                    tris.Add(r1);
                    tris.Add(r1 + 1);
                    tris.Add(r0);
                    tris.Add(r1 + 1);
                    tris.Add(r0 + 1);

                    tris.Add(r1);
                    tris.Add(tipIdx);
                    tris.Add(r1 + 1);
                }
            }

            _crystalSpikeCluster = BuildMesh("VfxCrystalSpikeCluster3D", verts.ToArray(), uvs.ToArray(), tris.ToArray());
            return _crystalSpikeCluster;
        }

        public static Texture2D GetSparkSpriteTexture()
        {
            if (_sparkSprite != null) return _sparkSprite;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float orb = Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f);
                    float starX = Mathf.Clamp01(1f - Mathf.Abs(nx) * 4.5f) * Mathf.Clamp01(1f - Mathf.Abs(ny) * 1.15f);
                    float starY = Mathf.Clamp01(1f - Mathf.Abs(ny) * 4.5f) * Mathf.Clamp01(1f - Mathf.Abs(nx) * 1.15f);
                    float alpha = Mathf.Clamp01(Mathf.Max(orb, (starX + starY) * 0.72f));
                    tex.SetPixel(x, y, new Color(Palette.VfxCoreWhite.r, Palette.VfxCoreWhite.g, Palette.VfxCoreWhite.b, alpha));
                }
            }
            tex.Apply();
            _sparkSprite = tex;
            return _sparkSprite;
        }

        /// <summary>
        /// Crisp 128x128 4-point fantasy diamond starlight (✦) with diagonal micro-rays and soft halo.
        /// </summary>
        public static Texture2D GetFantasyStarTexture()
        {
            if (_fantasyStarTex != null) return _fantasyStarTex;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float radialMask = Mathf.Clamp01(1f - d);

                    float core = Mathf.Pow(radialMask, 2.8f);
                    float rayH = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(ny) * 8.5f), 1.5f) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(nx)), 1.35f);
                    float rayV = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(nx) * 8.5f), 1.5f) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(ny)), 1.35f);

                    // 45-degree subtle secondary diamond rays
                    float dx = (nx + ny) * 0.7071f;
                    float dy = (nx - ny) * 0.7071f;
                    float diagA = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(dy) * 12f), 1.8f) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(dx) * 1.6f), 2.0f) * 0.45f;
                    float diagB = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(dx) * 12f), 1.8f) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(dy) * 1.6f), 2.0f) * 0.45f;

                    float alpha = Mathf.Clamp01(core + rayH + rayV + diagA + diagB) * Mathf.SmoothStep(0f, 0.14f, radialMask);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            _fantasyStarTex = tex;
            return _fantasyStarTex;
        }

        /// <summary>
        /// Tapered 128x32 needle light-spark texture for velocity-stretched directional slash/hit sparks.
        /// </summary>
        public static Texture2D GetStreakTexture()
        {
            if (_streakTex != null) return _streakTex;

            const int w = 128;
            const int h = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < h; y++)
            {
                float ny = ((y - (h - 1) * 0.5f) / ((h - 1) * 0.5f));
                float across = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(ny)), 2.2f);
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1);
                    // Asymmetric comet profile: bright head around u=0.72, silky tail toward u=0, clean taper at u=1
                    float along = u < 0.72f
                        ? Mathf.Pow(Mathf.Clamp01(u / 0.72f), 1.35f)
                        : Mathf.Pow(Mathf.Clamp01((1f - u) / 0.28f), 1.45f);
                    float alpha = Mathf.Clamp01(across * along);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            _streakTex = tex;
            return _streakTex;
        }

        /// <summary>
        /// Soft 64x64 cloud wisp texture for billowing ground dust and impact mist.
        /// </summary>
        public static Texture2D GetSoftSmokeTexture()
        {
            if (_softSmokeTex != null) return _softSmokeTex;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float lobe = 0.85f + 0.15f * Mathf.Sin(Mathf.Atan2(ny, nx) * 3f + d * 4f);
                    float falloff = Mathf.SmoothStep(0.94f, 0.12f, d / lobe);
                    float alpha = falloff * falloff * 0.78f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            _softSmokeTex = tex;
            return _softSmokeTex;
        }

        static Mesh BuildMesh(string name, Vector3[] verts, Vector2[] uvs, int[] tris)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
