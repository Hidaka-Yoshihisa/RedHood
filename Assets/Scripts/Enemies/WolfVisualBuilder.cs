using UnityEngine;

namespace RedHoodSurvivor
{
    public enum WolfKind
    {
        Hungry,
        SwarmPup,
        Lunge,
        ArmoredBrute,
        ShadowStalker,
        HowlerShaman,
        GoldenTreasureWolf,
        GrannyMidBoss,
        AlphaBoss,
        BomberPup,
        PackBannerLeader,
        FrostHound,
        ReaperWolf,
        LumberBruteMidBoss,
        TwinFangMidBoss
    }

    public struct BipedBoneBind
    {
        public Transform Transform;
        public Quaternion BindLocalRot;
        public Vector3 PitchAxisLocal; // world Right (+X)
        public Vector3 YawAxisLocal;   // world Up (+Y)
        public Vector3 RollAxisLocal;  // world Forward (+Z)

        public bool IsValid => Transform != null;

        public void SetAngles(float pitchDeg, float yawDeg, float rollDeg)
        {
            if (Transform == null) return;
            Quaternion q = BindLocalRot;
            if (Mathf.Abs(yawDeg) > 0.001f) q = Quaternion.AngleAxis(yawDeg, YawAxisLocal) * q;
            if (Mathf.Abs(pitchDeg) > 0.001f) q = Quaternion.AngleAxis(pitchDeg, PitchAxisLocal) * q;
            if (Mathf.Abs(rollDeg) > 0.001f) q = Quaternion.AngleAxis(rollDeg, RollAxisLocal) * q;
            Transform.localRotation = q;
        }
    }

    public sealed class WolfRig
    {
        public Transform BodyPivot;
        public Transform Head;
        public Transform Tail;
        public Transform[] Legs;
        public Transform TelegraphLine;
        public Renderer[] BodyRenderers;

        // Dedicated 3D Meshy Bipedal Boss model rig extensions
        public bool UsesBipedModel;
        public float BasePivotScale = 1f;
        public float BasePivotY;
        public Transform ModelRoot;
        public Vector3 HipsBindLocalPos;
        public BipedBoneBind Hips;
        public BipedBoneBind Spine;
        public BipedBoneBind Spine01;
        public BipedBoneBind Spine02;
        public BipedBoneBind Neck;
        public BipedBoneBind HeadBone;
        public BipedBoneBind LeftUpLeg;
        public BipedBoneBind LeftLeg;
        public BipedBoneBind RightUpLeg;
        public BipedBoneBind RightLeg;
        public BipedBoneBind LeftShoulder;
        public BipedBoneBind LeftArm;
        public BipedBoneBind LeftForeArm;
        public BipedBoneBind RightShoulder;
        public BipedBoneBind RightArm;
        public BipedBoneBind RightForeArm;
    }

    /// <summary>
    /// Builds stylized 3D toon wolves for all 9 enemy archetypes with distinct silhouettes,
    /// color-coded coats, armor/horns/scarves/crowns, and StorybookVfx telegraph lanes.
    /// </summary>
    public static class WolfVisualBuilder
    {
        private static Material _hungryMat;
        private static Material _hungryBellyMat;
        private static Material _pupMat;
        private static Material _lungeMat;
        private static Material _scarfMat;
        private static Material _bruteCoatMat;
        private static Material _ironArmorMat;
        private static Material _shadowCoatMat;
        private static Material _shadowTrimMat;
        private static Material _shamanCoatMat;
        private static Material _shamanHornMat;
        private static Material _goldCoatMat;
        private static Material _bossMat;
        private static Material _bonnetMat;
        private static Material _eyeMat;
        private static Material _cyanEyeMat;
        private static Material _fangMat;
        private static Material _telegraphMat;
        private static Material _frostTelegraphMat;
        private static Material _bomberCoatMat;
        private static Material _kegMat;
        private static Material _fuseGlowMat;
        private static Material _bannerCoatMat;
        private static Material _frostCoatMat;
        private static Material _frostCrystalMat;
        private static Material _reaperCoatMat;
        private static Material _reaperBladeMat;
        private static Material _timberWoodMat;
        private static readonly System.Collections.Generic.Dictionary<WolfKind, Material> _bossModelMats =
            new System.Collections.Generic.Dictionary<WolfKind, Material>(4);

        static void EnsureMaterials()
        {
            if (_hungryMat != null) return;
            _hungryMat = ToonMaterialFactory.CreateToon(Palette.WolfPrimary, 2.0f, 0.16f);
            _hungryBellyMat = ToonMaterialFactory.CreateToon(Palette.WolfSecondary, 1.8f, 0.12f);
            _pupMat = ToonMaterialFactory.CreateToon(new Color(0.62f, 0.42f, 0.30f), 1.8f, 0.18f);
            _lungeMat = ToonMaterialFactory.CreateToon(Palette.WolfPrimary * 0.85f, 2.2f, 0.22f);
            _scarfMat = ToonMaterialFactory.CreateToon(Palette.WolfScarf, 1.8f, 0.25f, Palette.WolfScarf * 0.35f);
            _bruteCoatMat = ToonMaterialFactory.CreateToon(new Color(0.28f, 0.31f, 0.36f), 2.4f, 0.18f);
            _ironArmorMat = ToonMaterialFactory.CreateToon(new Color(0.58f, 0.63f, 0.70f), 2.2f, 0.42f);
            _shadowCoatMat = ToonMaterialFactory.CreateToon(Palette.OutfitShadowIndigo, 2.0f, 0.26f);
            _shadowTrimMat = ToonMaterialFactory.CreateToon(Palette.OutfitShadowTrim, 1.8f, 0.35f, Palette.OutfitShadowTrim * 0.45f);
            _shamanCoatMat = ToonMaterialFactory.CreateToon(new Color(0.84f, 0.86f, 0.94f), 2.1f, 0.28f);
            _shamanHornMat = ToonMaterialFactory.CreateToon(Palette.AccentWine, 1.8f, 0.40f, Palette.AccentWine * 0.45f);
            _goldCoatMat = ToonMaterialFactory.CreateToon(Palette.AccentEvoGold, 2.2f, 0.48f, Palette.AccentEvoGold * 0.35f);
            _bossMat = ToonMaterialFactory.CreateToon(Palette.BossPrimary, 2.6f, 0.28f);
            _bonnetMat = ToonMaterialFactory.CreateToon(Palette.BossBonnet, 1.8f, 0.12f);
            _eyeMat = ToonMaterialFactory.CreateToon(Palette.AccentDanger, 1.0f, 0.5f, Palette.AccentDanger * 1.4f);
            _cyanEyeMat = ToonMaterialFactory.CreateToon(Palette.AccentMikiri, 1.0f, 0.5f, Palette.AccentMikiri * 1.4f);
            _fangMat = ToonMaterialFactory.CreateToon(Palette.WolfFang, 1.2f, 0.2f);
            _telegraphMat = ToonMaterialFactory.CreateVfx(Palette.AccentDanger, Palette.VfxCoreWhite, 5, 4.5f, 0.72f);
            _frostTelegraphMat = ToonMaterialFactory.CreateVfx(Palette.AccentMikiri, Palette.VfxCoreWhite, 5, 5.2f, 0.78f);
            _bomberCoatMat = ToonMaterialFactory.CreateToon(new Color(0.32f, 0.24f, 0.22f), 1.9f, 0.20f);
            _kegMat = ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 1.8f, 0.32f, Palette.AccentDanger * 0.42f);
            _fuseGlowMat = ToonMaterialFactory.CreateToon(Palette.AccentEvoGold, 1.2f, 0.6f, Palette.AccentEvoGold * 1.9f);
            _bannerCoatMat = ToonMaterialFactory.CreateToon(new Color(0.38f, 0.22f, 0.26f), 2.2f, 0.24f);
            _frostCoatMat = ToonMaterialFactory.CreateToon(new Color(0.66f, 0.86f, 0.96f), 2.0f, 0.36f, Palette.AccentMikiri * 0.18f);
            _frostCrystalMat = ToonMaterialFactory.CreateToon(Palette.AccentMikiri, 1.6f, 0.55f, Palette.AccentMikiri * 0.85f);
            _reaperCoatMat = ToonMaterialFactory.CreateToon(new Color(0.14f, 0.10f, 0.20f), 2.2f, 0.30f);
            _reaperBladeMat = ToonMaterialFactory.CreateToon(new Color(0.86f, 0.90f, 0.96f), 1.6f, 0.52f, Palette.AccentDanger * 0.35f);
            _timberWoodMat = ToonMaterialFactory.CreateToon(new Color(0.46f, 0.29f, 0.17f), 2.2f, 0.16f);
        }

        public static float GetScaleForKind(WolfKind kind)
        {
            return kind switch
            {
                WolfKind.SwarmPup => 0.68f,
                WolfKind.BomberPup => 0.78f,
                WolfKind.Lunge => 1.05f,
                WolfKind.FrostHound => 1.08f,
                WolfKind.ReaperWolf => 1.12f,
                WolfKind.HowlerShaman => 1.14f,
                WolfKind.GoldenTreasureWolf => 1.18f,
                WolfKind.PackBannerLeader => 1.22f,
                WolfKind.ArmoredBrute => 1.38f,
                WolfKind.ShadowStalker => 0.98f,
                WolfKind.TwinFangMidBoss => 1.82f,
                WolfKind.GrannyMidBoss => 2.15f,
                WolfKind.LumberBruteMidBoss => 2.25f,
                WolfKind.AlphaBoss => 2.85f,
                _ => 0.90f
            };
        }

        public static WolfRig BuildVisual(Transform parent, WolfKind kind)
        {
            EnsureMaterials();

            if (TryBuildBipedBossVisual(parent, kind, out WolfRig bossRig))
            {
                return bossRig;
            }

            var rig = new WolfRig();
            float scale = GetScaleForKind(kind);
            rig.BasePivotScale = scale;
            rig.BasePivotY = 0.45f * scale;

            Material coatMat = kind switch
            {
                WolfKind.SwarmPup => _pupMat,
                WolfKind.BomberPup => _bomberCoatMat,
                WolfKind.Lunge => _lungeMat,
                WolfKind.ArmoredBrute => _bruteCoatMat,
                WolfKind.LumberBruteMidBoss => _bruteCoatMat,
                WolfKind.ShadowStalker => _shadowCoatMat,
                WolfKind.HowlerShaman => _shamanCoatMat,
                WolfKind.TwinFangMidBoss => _shamanCoatMat,
                WolfKind.PackBannerLeader => _bannerCoatMat,
                WolfKind.FrostHound => _frostCoatMat,
                WolfKind.ReaperWolf => _reaperCoatMat,
                WolfKind.GoldenTreasureWolf => _goldCoatMat,
                WolfKind.GrannyMidBoss => _bossMat,
                WolfKind.AlphaBoss => _bossMat,
                _ => _hungryMat
            };

            Material eyeUsed = (kind == WolfKind.ShadowStalker || kind == WolfKind.HowlerShaman || kind == WolfKind.FrostHound) ? _cyanEyeMat : _eyeMat;

            var bodyPivot = new GameObject("WolfBody").transform;
            bodyPivot.SetParent(parent, false);
            bodyPivot.localPosition = new Vector3(0f, 0.45f * scale, 0f);
            bodyPivot.localScale = Vector3.one * scale;
            rig.BodyPivot = bodyPivot;

            var torsoGo = CreateMeshPart("Torso", ProceduralCharMeshes.GetWolfTorsoMesh(), bodyPivot, Vector3.zero, Vector3.zero, Vector3.one, coatMat);
            CreatePart("ChestTuft", PrimitiveType.Sphere, bodyPivot, new Vector3(0f, -0.02f, 0.26f), Vector3.zero, new Vector3(0.40f, 0.36f, 0.34f), _hungryBellyMat);

            var head = new GameObject("Head").transform;
            head.SetParent(bodyPivot, false);
            head.localPosition = new Vector3(0f, 0.25f, 0.40f);
            rig.Head = head;

            var skullGo = CreateMeshPart("Skull", ProceduralCharMeshes.GetWolfHeadMesh(), head, Vector3.zero, new Vector3(4f, 0f, 0f), Vector3.one, coatMat);
            CreatePart("Nose", PrimitiveType.Sphere, head, new Vector3(0f, -0.04f, 0.36f), Vector3.zero, new Vector3(0.085f, 0.075f, 0.085f), _bossMat);
            CreateMeshPart("EarL", ProceduralCharMeshes.GetWolfEarMesh(), head, new Vector3(-0.13f, 0.16f, -0.02f), new Vector3(-6f, 0f, 16f), Vector3.one, coatMat);
            CreateMeshPart("EarR", ProceduralCharMeshes.GetWolfEarMesh(), head, new Vector3(0.13f, 0.16f, -0.02f), new Vector3(-6f, 0f, -16f), Vector3.one, coatMat);
            CreatePart("EyeL", PrimitiveType.Sphere, head, new Vector3(-0.105f, 0.075f, 0.14f), Vector3.zero, new Vector3(0.07f, 0.07f, 0.05f), eyeUsed);
            CreatePart("EyeR", PrimitiveType.Sphere, head, new Vector3(0.105f, 0.075f, 0.14f), Vector3.zero, new Vector3(0.07f, 0.07f, 0.05f), eyeUsed);
            CreatePart("FangL", PrimitiveType.Cube, head, new Vector3(-0.055f, -0.10f, 0.24f), new Vector3(12f, 0f, 8f), new Vector3(0.035f, 0.07f, 0.035f), _fangMat);
            CreatePart("FangR", PrimitiveType.Cube, head, new Vector3(0.055f, -0.10f, 0.24f), new Vector3(12f, 0f, -8f), new Vector3(0.035f, 0.07f, 0.035f), _fangMat);

            // Archetype-specific silhouette props
            switch (kind)
            {
                case WolfKind.Lunge:
                    CreatePart("Scarf", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, 0.16f, 0.28f), new Vector3(16f, 0f, 0f), new Vector3(0.46f, 0.09f, 0.46f), _scarfMat);
                    break;

                case WolfKind.ArmoredBrute:
                    CreatePart("IronHelm", PrimitiveType.Sphere, head, new Vector3(0f, 0.11f, 0.02f), Vector3.zero, new Vector3(0.36f, 0.22f, 0.38f), _ironArmorMat);
                    CreatePart("HelmCrest", PrimitiveType.Cube, head, new Vector3(0f, 0.22f, 0.00f), Vector3.zero, new Vector3(0.06f, 0.14f, 0.30f), _scarfMat);
                    CreatePart("PauldronL", PrimitiveType.Sphere, bodyPivot, new Vector3(-0.24f, 0.16f, 0.22f), Vector3.zero, new Vector3(0.24f, 0.20f, 0.28f), _ironArmorMat);
                    CreatePart("PauldronR", PrimitiveType.Sphere, bodyPivot, new Vector3(0.24f, 0.16f, 0.22f), Vector3.zero, new Vector3(0.24f, 0.20f, 0.28f), _ironArmorMat);
                    break;

                case WolfKind.ShadowStalker:
                    CreatePart("ShadowScarf", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, 0.16f, 0.28f), new Vector3(16f, 0f, 0f), new Vector3(0.46f, 0.09f, 0.46f), _shadowTrimMat);
                    CreatePart("ShadowTailBlade", PrimitiveType.Cube, bodyPivot, new Vector3(0f, 0.20f, -0.46f), new Vector3(35f, 0f, 0f), new Vector3(0.06f, 0.24f, 0.14f), _shadowTrimMat);
                    break;

                case WolfKind.HowlerShaman:
                    CreatePart("HornL", PrimitiveType.Cylinder, head, new Vector3(-0.09f, 0.24f, 0.04f), new Vector3(-18f, 0f, 22f), new Vector3(0.05f, 0.16f, 0.05f), _shamanHornMat);
                    CreatePart("HornR", PrimitiveType.Cylinder, head, new Vector3(0.09f, 0.24f, 0.04f), new Vector3(-18f, 0f, -22f), new Vector3(0.05f, 0.16f, 0.05f), _shamanHornMat);
                    CreateMeshPart("ShamanMane", ProceduralCharMeshes.GetAlphaManeMesh(), bodyPivot, new Vector3(0f, 0.14f, 0.24f), new Vector3(72f, 0f, 0f), Vector3.one * 0.85f, _shamanHornMat);
                    break;

                case WolfKind.GoldenTreasureWolf:
                    CreateMeshPart("GoldMane", ProceduralCharMeshes.GetAlphaManeMesh(), bodyPivot, new Vector3(0f, 0.15f, 0.24f), new Vector3(72f, 0f, 0f), Vector3.one * 0.90f, _scarfMat);
                    CreatePart("GoldCrown", PrimitiveType.Cylinder, head, new Vector3(0f, 0.21f, 0.02f), Vector3.zero, new Vector3(0.20f, 0.06f, 0.20f), _scarfMat);
                    break;

                case WolfKind.GrannyMidBoss:
                    CreateMeshPart("GrannyBonnet", ProceduralCharMeshes.GetGrannyBonnetMesh(), head, new Vector3(0f, 0.14f, -0.04f), new Vector3(-12f, 0f, 0f), Vector3.one, _bonnetMat);
                    CreatePart("GrannyGlassesL", PrimitiveType.Cylinder, head, new Vector3(-0.105f, 0.075f, 0.18f), new Vector3(90f, 0f, 0f), new Vector3(0.13f, 0.02f, 0.13f), _scarfMat);
                    CreatePart("GrannyGlassesR", PrimitiveType.Cylinder, head, new Vector3(0.105f, 0.075f, 0.18f), new Vector3(90f, 0f, 0f), new Vector3(0.13f, 0.02f, 0.13f), _scarfMat);
                    break;

                case WolfKind.AlphaBoss:
                    CreateMeshPart("AlphaMane", ProceduralCharMeshes.GetAlphaManeMesh(), bodyPivot, new Vector3(0f, 0.15f, 0.24f), new Vector3(72f, 0f, 0f), Vector3.one, _scarfMat);
                    break;

                case WolfKind.BomberPup:
                    CreatePart("PowderKeg", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, 0.29f, -0.02f), new Vector3(0f, 0f, 90f), new Vector3(0.34f, 0.24f, 0.34f), _kegMat);
                    CreatePart("KegBandL", PrimitiveType.Cylinder, bodyPivot, new Vector3(-0.14f, 0.29f, -0.02f), new Vector3(0f, 0f, 90f), new Vector3(0.36f, 0.03f, 0.36f), _ironArmorMat);
                    CreatePart("KegBandR", PrimitiveType.Cylinder, bodyPivot, new Vector3(0.14f, 0.29f, -0.02f), new Vector3(0f, 0f, 90f), new Vector3(0.36f, 0.03f, 0.36f), _ironArmorMat);
                    CreatePart("KegFuseSpark", PrimitiveType.Sphere, bodyPivot, new Vector3(0f, 0.50f, -0.02f), Vector3.zero, new Vector3(0.16f, 0.16f, 0.16f), _fuseGlowMat);
                    break;

                case WolfKind.PackBannerLeader:
                    CreateMeshPart("LeaderMane", ProceduralCharMeshes.GetAlphaManeMesh(), bodyPivot, new Vector3(0f, 0.14f, 0.24f), new Vector3(72f, 0f, 0f), Vector3.one * 0.88f, _goldCoatMat);
                    CreatePart("BannerPole", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, 0.68f, -0.08f), new Vector3(-6f, 0f, 0f), new Vector3(0.045f, 0.58f, 0.045f), _timberWoodMat);
                    CreatePart("WarBanner", PrimitiveType.Cube, bodyPivot, new Vector3(0f, 0.94f, -0.28f), new Vector3(-6f, 0f, 0f), new Vector3(0.04f, 0.42f, 0.38f), _scarfMat);
                    CreatePart("BannerCrest", PrimitiveType.Cube, bodyPivot, new Vector3(0f, 0.94f, -0.28f), new Vector3(-6f, 0f, 45f), new Vector3(0.055f, 0.18f, 0.18f), _goldCoatMat);
                    break;

                case WolfKind.FrostHound:
                    CreatePart("IceHornL", PrimitiveType.Cube, head, new Vector3(-0.11f, 0.22f, 0.02f), new Vector3(-24f, 0f, 24f), new Vector3(0.06f, 0.24f, 0.08f), _frostCrystalMat);
                    CreatePart("IceHornR", PrimitiveType.Cube, head, new Vector3(0.11f, 0.22f, 0.02f), new Vector3(-24f, 0f, -24f), new Vector3(0.06f, 0.24f, 0.08f), _frostCrystalMat);
                    CreatePart("IceSpine1", PrimitiveType.Cube, bodyPivot, new Vector3(0f, 0.26f, 0.14f), new Vector3(-18f, 0f, 0f), new Vector3(0.08f, 0.26f, 0.12f), _frostCrystalMat);
                    CreatePart("IceSpine2", PrimitiveType.Cube, bodyPivot, new Vector3(0f, 0.24f, -0.08f), new Vector3(-26f, 0f, 0f), new Vector3(0.07f, 0.24f, 0.11f), _frostCrystalMat);
                    CreatePart("IceSpine3", PrimitiveType.Cube, bodyPivot, new Vector3(0f, 0.20f, -0.28f), new Vector3(-34f, 0f, 0f), new Vector3(0.06f, 0.20f, 0.10f), _frostCrystalMat);
                    break;

                case WolfKind.ReaperWolf:
                    CreateMeshPart("ReaperHood", ProceduralCharMeshes.GetGrannyBonnetMesh(), head, new Vector3(0f, 0.13f, -0.04f), new Vector3(-10f, 0f, 0f), Vector3.one * 0.96f, _scarfMat);
                    CreatePart("ReaperScytheL", PrimitiveType.Cube, bodyPivot, new Vector3(-0.26f, 0.26f, 0.04f), new Vector3(18f, -24f, 42f), new Vector3(0.04f, 0.48f, 0.14f), _reaperBladeMat);
                    CreatePart("ReaperScytheR", PrimitiveType.Cube, bodyPivot, new Vector3(0.26f, 0.26f, 0.04f), new Vector3(18f, 24f, -42f), new Vector3(0.04f, 0.48f, 0.14f), _reaperBladeMat);
                    break;

                case WolfKind.LumberBruteMidBoss:
                    CreatePart("IronHelm", PrimitiveType.Sphere, head, new Vector3(0f, 0.12f, 0.02f), Vector3.zero, new Vector3(0.38f, 0.24f, 0.40f), _ironArmorMat);
                    CreatePart("TimberLogL", PrimitiveType.Cylinder, bodyPivot, new Vector3(-0.30f, 0.20f, 0.16f), new Vector3(90f, 0f, 0f), new Vector3(0.24f, 0.28f, 0.24f), _timberWoodMat);
                    CreatePart("TimberLogR", PrimitiveType.Cylinder, bodyPivot, new Vector3(0.30f, 0.20f, 0.16f), new Vector3(90f, 0f, 0f), new Vector3(0.24f, 0.28f, 0.24f), _timberWoodMat);
                    CreatePart("GreatAxeShaft", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, 0.42f, -0.06f), new Vector3(22f, 0f, 0f), new Vector3(0.06f, 0.44f, 0.06f), _timberWoodMat);
                    CreatePart("GreatAxeBladeL", PrimitiveType.Cube, bodyPivot, new Vector3(-0.20f, 0.66f, 0.06f), new Vector3(22f, 0f, 12f), new Vector3(0.34f, 0.26f, 0.05f), _ironArmorMat);
                    CreatePart("GreatAxeBladeR", PrimitiveType.Cube, bodyPivot, new Vector3(0.20f, 0.66f, 0.06f), new Vector3(22f, 0f, -12f), new Vector3(0.34f, 0.26f, 0.05f), _ironArmorMat);
                    break;

                case WolfKind.TwinFangMidBoss:
                    CreateMeshPart("TwinMane", ProceduralCharMeshes.GetAlphaManeMesh(), bodyPivot, new Vector3(0f, 0.15f, 0.24f), new Vector3(72f, 0f, 0f), Vector3.one * 0.95f, _scarfMat);
                    CreatePart("TwinFangBladeL", PrimitiveType.Cube, head, new Vector3(-0.18f, -0.02f, 0.18f), new Vector3(8f, -22f, 14f), new Vector3(0.04f, 0.10f, 0.34f), _reaperBladeMat);
                    CreatePart("TwinFangBladeR", PrimitiveType.Cube, head, new Vector3(0.18f, -0.02f, 0.18f), new Vector3(8f, 22f, -14f), new Vector3(0.04f, 0.10f, 0.34f), _reaperBladeMat);
                    break;
            }

            rig.Legs = new Transform[4];
            rig.Legs[0] = CreateMeshPart("LegFL", ProceduralCharMeshes.GetWolfLegMesh(), bodyPivot, new Vector3(-0.16f, -0.22f, 0.24f), new Vector3(0f, 0f, 4f), Vector3.one, coatMat).transform;
            rig.Legs[1] = CreateMeshPart("LegFR", ProceduralCharMeshes.GetWolfLegMesh(), bodyPivot, new Vector3(0.16f, -0.22f, 0.24f), new Vector3(0f, 0f, -4f), Vector3.one, coatMat).transform;
            rig.Legs[2] = CreateMeshPart("LegBL", ProceduralCharMeshes.GetWolfLegMesh(), bodyPivot, new Vector3(-0.16f, -0.22f, -0.26f), new Vector3(0f, 0f, 4f), Vector3.one, coatMat).transform;
            rig.Legs[3] = CreateMeshPart("LegBR", ProceduralCharMeshes.GetWolfLegMesh(), bodyPivot, new Vector3(0.16f, -0.22f, -0.26f), new Vector3(0f, 0f, -4f), Vector3.one, coatMat).transform;

            var tailGo = CreateMeshPart("Tail", ProceduralCharMeshes.GetBushyTailMesh(), bodyPivot, new Vector3(0f, 0.06f, -0.44f), Vector3.zero, Vector3.one, coatMat);
            rig.Tail = tailGo.transform;

            var teleGo = new GameObject("TelegraphLine");
            teleGo.transform.SetParent(parent, false);
            teleGo.transform.localPosition = new Vector3(0f, 0.04f, 4.5f);
            teleGo.transform.localScale = new Vector3(0.65f * scale, 1f, 9f);
            var teleFilter = teleGo.AddComponent<MeshFilter>();
            teleFilter.sharedMesh = ProceduralVfxMeshes.GetTelegraphQuad();
            var teleRend = teleGo.AddComponent<MeshRenderer>();
            teleRend.sharedMaterial = kind == WolfKind.FrostHound ? _frostTelegraphMat : _telegraphMat;
            teleRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            teleRend.receiveShadows = false;
            teleGo.SetActive(false);
            rig.TelegraphLine = teleGo.transform;

            rig.BodyRenderers = new[] { torsoGo.GetComponent<Renderer>(), skullGo.GetComponent<Renderer>() };
            return rig;
        }

        static bool TryBuildBipedBossVisual(Transform parent, WolfKind kind, out WolfRig rig)
        {
            rig = null;
            string modelName;
            float modelScale;
            float groundLiftRaw;
            float zCenterOffset;
            float outlineW;

            switch (kind)
            {
                case WolfKind.LumberBruteMidBoss:
                    modelName = "Boss_LumberBrute";
                    modelScale = 1.52f;    // ~3.28m tall heavy juggernaut
                    groundLiftRaw = 0.19f; // minY = -0.19
                    zCenterOffset = -0.02f;
                    outlineW = 0.36f;
                    break;
                case WolfKind.GrannyMidBoss:
                    modelName = "Boss_GrannyWolf";
                    modelScale = 1.36f;    // ~3.05m tall towering granny wolf
                    groundLiftRaw = 0.23f; // minY = -0.23
                    zCenterOffset = -0.22f; // hipsZ = 0.269
                    outlineW = 0.34f;
                    break;
                case WolfKind.TwinFangMidBoss:
                    modelName = "Boss_TwinFang";
                    modelScale = 1.28f;    // ~2.58m tall agile assassin wolf
                    groundLiftRaw = 0.09f; // minY = -0.09
                    zCenterOffset = -0.05f;
                    outlineW = 0.34f;
                    break;
                case WolfKind.AlphaBoss:
                    modelName = "Boss_AlphaKing";
                    modelScale = 1.94f;    // ~4.05m tall colossal Werewolf King
                    groundLiftRaw = 0.15f; // minY = -0.15
                    zCenterOffset = -0.04f;
                    outlineW = 0.40f;
                    break;
                default:
                    return false;
            }

            GameObject prefab = Resources.Load<GameObject>("Models/Bosses/" + modelName);
            if (prefab == null) return false;

            if (!_bossModelMats.TryGetValue(kind, out Material bossMat) || bossMat == null)
            {
                Texture2D albedo = Resources.Load<Texture2D>("Models/Bosses/" + modelName + "_Albedo");
                bossMat = albedo != null
                    ? ToonMaterialFactory.CreateToonTextured(Color.white, albedo, outlineW, 0.22f)
                    : ToonMaterialFactory.CreateToon(Palette.BossPrimary, outlineW, 0.22f);
                if (bossMat != null)
                {
                    bossMat.SetColor("_ShadowTint", new Color(0.36f, 0.32f, 0.42f, 1f));
                }
                _bossModelMats[kind] = bossMat;
            }

            rig = new WolfRig
            {
                UsesBipedModel = true,
                BasePivotScale = modelScale,
                BasePivotY = groundLiftRaw * modelScale
            };

            var bodyPivot = new GameObject("BossBodyPivot").transform;
            bodyPivot.SetParent(parent, false);
            bodyPivot.localPosition = new Vector3(0f, rig.BasePivotY, 0f);
            bodyPivot.localRotation = Quaternion.identity;
            bodyPivot.localScale = Vector3.one * modelScale;
            rig.BodyPivot = bodyPivot;

            var modelGo = Object.Instantiate(prefab, bodyPivot, false);
            modelGo.name = modelName + "_Model";
            modelGo.transform.localPosition = new Vector3(0f, 0f, zCenterOffset);
            modelGo.transform.localRotation = Quaternion.identity;
            modelGo.transform.localScale = Vector3.one;
            rig.ModelRoot = modelGo.transform;

            var rendList = new System.Collections.Generic.List<Renderer>(4);
            foreach (var r in modelGo.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SkinnedMeshRenderer smr)
                {
                    smr.updateWhenOffscreen = true;
                }
                int slotCount = Mathf.Max(1, r.sharedMaterials.Length);
                Material[] mats = new Material[slotCount];
                for (int i = 0; i < slotCount; i++) mats[i] = bossMat;
                r.sharedMaterials = mats;
                rendList.Add(r);
            }
            rig.BodyRenderers = rendList.ToArray();

            // Cache coordinate-independent SmartRigArmature bones relative to parent (+X Right, +Y Up, +Z Forward)
            rig.Hips = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "Hips"));
            if (rig.Hips.IsValid) rig.HipsBindLocalPos = rig.Hips.Transform.localPosition;
            rig.Spine = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "Spine"));
            rig.Spine01 = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "Spine01"));
            rig.Spine02 = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "Spine02"));
            rig.Neck = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "neck"));
            rig.HeadBone = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "Head"));
            rig.Head = rig.HeadBone.Transform;

            rig.LeftUpLeg = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "LeftUpLeg"));
            rig.LeftLeg = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "LeftLeg"));
            rig.RightUpLeg = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "RightUpLeg"));
            rig.RightLeg = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "RightLeg"));

            rig.LeftShoulder = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "LeftShoulder"));
            rig.LeftArm = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "LeftArm"));
            rig.LeftForeArm = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "LeftForeArm"));
            rig.RightShoulder = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "RightShoulder"));
            rig.RightArm = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "RightArm"));
            rig.RightForeArm = CaptureBone(bodyPivot, FindChildIgnoreCase(modelGo.transform, "RightForeArm"));

            // Telegraph lane on ground (Y = 0.04)
            float scale = GetScaleForKind(kind);
            var teleGo = new GameObject("TelegraphLine");
            teleGo.transform.SetParent(parent, false);
            teleGo.transform.localPosition = new Vector3(0f, 0.04f, 4.5f);
            teleGo.transform.localScale = new Vector3(0.65f * scale, 1f, 9f);
            var teleFilter = teleGo.AddComponent<MeshFilter>();
            teleFilter.sharedMesh = ProceduralVfxMeshes.GetTelegraphQuad();
            var teleRend = teleGo.AddComponent<MeshRenderer>();
            teleRend.sharedMaterial = _telegraphMat;
            teleRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            teleRend.receiveShadows = false;
            teleGo.SetActive(false);
            rig.TelegraphLine = teleGo.transform;

            return true;
        }

        static Transform FindChildIgnoreCase(Transform root, string targetName)
        {
            if (root == null) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (string.Equals(t.name, targetName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return t;
                }
            }
            return null;
        }

        static BipedBoneBind CaptureBone(Transform refRoot, Transform bone)
        {
            var bind = new BipedBoneBind { Transform = bone };
            if (bone == null || refRoot == null) return bind;
            bind.BindLocalRot = bone.localRotation;
            Transform p = bone.parent != null ? bone.parent : refRoot;
            bind.PitchAxisLocal = p.InverseTransformDirection(refRoot.right).normalized;
            bind.YawAxisLocal = p.InverseTransformDirection(refRoot.up).normalized;
            bind.RollAxisLocal = p.InverseTransformDirection(refRoot.forward).normalized;
            return bind;
        }

        static GameObject CreateMeshPart(string name, Mesh mesh, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            return go;
        }

        static GameObject CreatePart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }
    }
}
