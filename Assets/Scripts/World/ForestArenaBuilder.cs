using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Builds all 3 stylized Storybook 3D arenas:
    /// 1) Full Moon Forest (emerald moss, lush trees, warm lanterns, mushrooms)
    /// 2) Silver Frost Gorge (snowy clearing, alpine pines, glowing ice crystals, frost obelisks)
    /// 3) Crimson Castle Ruins (gothic flagstones, ruined pillars & arches, fire braziers, crimson runes)
    /// Also configures the Cinemachine 3.x camera rig and stage baseline lighting/fog.
    /// </summary>
    public static class ForestArenaBuilder
    {
        public static void BuildArena(Transform arenaRoot, StageId stage = StageId.FullMoonForest)
        {
            // Clear existing children so rebuilds / live stage previews are idempotent
            for (int i = arenaRoot.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Object.Destroy(arenaRoot.GetChild(i).gameObject);
                else Object.DestroyImmediate(arenaRoot.GetChild(i).gameObject);
            }

            switch (stage)
            {
                case StageId.SilverFrostGorge:
                    BuildSilverFrostGorge(arenaRoot);
                    break;
                case StageId.CrimsonCastleRuins:
                    BuildCrimsonCastleRuins(arenaRoot);
                    break;
                default:
                    BuildFullMoonForest(arenaRoot);
                    break;
            }

            ApplyStagePreviewLighting(stage);
        }

        public static void ApplyStagePreviewLighting(StageId stage)
        {
            Light dir = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional) { dir = l; break; }
            }

            switch (stage)
            {
                case StageId.SilverFrostGorge:
                    if (dir != null) { dir.color = Palette.FrostDawn; dir.intensity = 1.24f; }
                    RenderSettings.fogColor = Palette.FrostFog;
                    RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.94f, 1f);
                    RenderSettings.ambientEquatorColor = new Color(0.36f, 0.50f, 0.64f, 1f);
                    break;
                case StageId.CrimsonCastleRuins:
                    if (dir != null) { dir.color = Palette.RuinsDusk; dir.intensity = 1.12f; }
                    RenderSettings.fogColor = Palette.RuinsFog;
                    RenderSettings.ambientSkyColor = new Color(0.56f, 0.34f, 0.44f, 1f);
                    RenderSettings.ambientEquatorColor = new Color(0.34f, 0.22f, 0.30f, 1f);
                    break;
                default:
                    if (dir != null) { dir.color = Palette.SunDay; dir.intensity = 1.20f; }
                    RenderSettings.fogColor = Palette.SkyBottom;
                    RenderSettings.ambientSkyColor = Palette.AmbientSky;
                    RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
                    break;
            }
        }

        static void BuildFullMoonForest(Transform arenaRoot)
        {
            Texture2D mossTex = CreateMossTexture(64, 77);
            Material floorMat = ToonMaterialFactory.CreateSurface(Palette.Floor, mossTex, new Vector2(18f, 18f));
            Material ringMat = ToonMaterialFactory.CreateSurface(Palette.FloorAccent, mossTex, new Vector2(5f, 5f));
            Material barkMat = ToonMaterialFactory.CreateToon(Palette.Bark, 2.0f, 0.12f);
            Material foliageMat = ToonMaterialFactory.CreateToon(Palette.Foliage, 2.2f, 0.18f);
            Material foliageHiMat = ToonMaterialFactory.CreateToon(Palette.FoliageHighlight, 2.2f, 0.22f);
            Material capMat = ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 1.8f, 0.24f);
            Material stemMat = ToonMaterialFactory.CreateToon(Palette.RedHoodSecondary, 1.6f, 0.12f);
            Material stoneMat = ToonMaterialFactory.CreateToon(Palette.Stone, 2.0f, 0.14f);
            Material lanternGlowMat = ToonMaterialFactory.CreateToon(Palette.LanternWarm, 1.4f, 0.4f, Palette.LanternWarm * 1.45f);

            var floor = CreateProp("ForestFloor", PrimitiveType.Cylinder, arenaRoot, new Vector3(0f, -0.25f, 0f), Vector3.zero, new Vector3(72f, 0.25f, 72f), floorMat, false);
            floor.layer = 0;

            CreateProp("ClearingRing", PrimitiveType.Cylinder, arenaRoot, new Vector3(0f, 0.002f, 0f), Vector3.zero, new Vector3(11f, 0.002f, 11f), ringMat, false);

            var rng = new System.Random(1594);
            const int perimeterTrees = 42;
            for (int i = 0; i < perimeterTrees; i++)
            {
                float angle = (i / (float)perimeterTrees) * Mathf.PI * 2f + (float)(rng.NextDouble() * 0.10 - 0.05);
                float dist = 30.0f + (float)rng.NextDouble() * 6.5f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                float h = 0.95f + (float)rng.NextDouble() * 0.65f;
                CreateTree(arenaRoot, $"PerimeterTree_{i}", pos, h, barkMat, i % 2 == 0 ? foliageMat : foliageHiMat);
            }

            for (int i = 0; i < 24; i++)
            {
                float angle = (i / 24f) * Mathf.PI * 2f + (float)(rng.NextDouble() * 0.2);
                float dist = 18f + (float)rng.NextDouble() * 10f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                CreateProp($"Shrub_{i}", PrimitiveType.Sphere, arenaRoot, pos + new Vector3(0f, 0.45f, 0f), Vector3.zero, new Vector3(1.5f, 0.95f, 1.5f), i % 2 == 0 ? foliageMat : foliageHiMat, false);
                if (i % 3 == 0)
                {
                    CreateMushroom(arenaRoot, $"MidMushroom_{i}", pos + new Vector3(0.85f, 0f, 0.4f), capMat, stemMat);
                }
            }

            Vector3[] lanternPositions =
            {
                new Vector3(9f, 0f, 8f),
                new Vector3(-11f, 0f, 9f),
                new Vector3(10f, 0f, -10f),
                new Vector3(-9f, 0f, -9f),
                new Vector3(0f, 0f, 16f),
                new Vector3(0f, 0f, -16f)
            };
            for (int i = 0; i < lanternPositions.Length; i++)
            {
                CreateLantern(arenaRoot, $"Lantern_{i}", lanternPositions[i], barkMat, stoneMat, lanternGlowMat, Palette.LanternWarm);
            }

            for (int i = 0; i < 14; i++)
            {
                float angle = (i / 14f) * Mathf.PI * 2f + 0.25f;
                float dist = 12f + (float)rng.NextDouble() * 16f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                if (i % 3 == 0)
                {
                    CreateProp($"Stump_{i}", PrimitiveType.Cylinder, arenaRoot, pos + new Vector3(0f, 0.22f, 0f), new Vector3(0f, (float)rng.NextDouble() * 360f, 3f), new Vector3(0.85f, 0.22f, 0.85f), barkMat, false);
                    CreateMushroom(arenaRoot, $"Mushroom_{i}", pos + new Vector3(0.55f, 0f, 0.25f), capMat, stemMat);
                }
                else
                {
                    CreateProp($"Rock_{i}", PrimitiveType.Sphere, arenaRoot, pos + new Vector3(0f, 0.2f, 0f), new Vector3(8f, (float)rng.NextDouble() * 360f, 5f), new Vector3(1.1f, 0.58f, 0.9f), stoneMat, false);
                }
            }
        }

        static void BuildSilverFrostGorge(Transform arenaRoot)
        {
            Texture2D snowTex = CreateMossTexture(64, 2026);
            Material floorMat = ToonMaterialFactory.CreateSurface(Palette.FrostFloor, snowTex, new Vector2(16f, 16f));
            Material iceRingMat = ToonMaterialFactory.CreateSurface(Palette.FrostFloorAccent, snowTex, new Vector2(6f, 6f));
            Material barkMat = ToonMaterialFactory.CreateToon(Palette.Bark * 0.88f, 1.8f, 0.14f);
            Material pineMat = ToonMaterialFactory.CreateToon(Palette.FrostPine, 2.0f, 0.22f);
            Material snowMat = ToonMaterialFactory.CreateToon(Palette.FrostPineSnow, 1.8f, 0.34f);
            Material crystalMat = ToonMaterialFactory.CreateToon(Palette.FrostCrystal, 1.5f, 0.55f, Palette.FrostCrystal * 0.85f);
            Material frostStoneMat = ToonMaterialFactory.CreateToon(Palette.FrostStone, 2.0f, 0.18f);
            Material frostGlowMat = ToonMaterialFactory.CreateToon(Palette.FrostLantern, 1.4f, 0.5f, Palette.FrostLantern * 1.45f);

            var floor = CreateProp("FrostFloor", PrimitiveType.Cylinder, arenaRoot, new Vector3(0f, -0.25f, 0f), Vector3.zero, new Vector3(72f, 0.25f, 72f), floorMat, false);
            floor.layer = 0;

            CreateProp("FrozenClearingRing", PrimitiveType.Cylinder, arenaRoot, new Vector3(0f, 0.002f, 0f), Vector3.zero, new Vector3(13f, 0.002f, 13f), iceRingMat, false);

            var rng = new System.Random(2408);
            // Perimeter alpine snow-capped pines & jagged ice cliffs
            const int perimeterCount = 42;
            for (int i = 0; i < perimeterCount; i++)
            {
                float angle = (i / (float)perimeterCount) * Mathf.PI * 2f + (float)(rng.NextDouble() * 0.08 - 0.04);
                float dist = 30.2f + (float)rng.NextDouble() * 6.0f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                float s = 0.95f + (float)rng.NextDouble() * 0.65f;
                if (i % 4 == 0)
                {
                    CreateIceCrystalCluster(arenaRoot, $"PerimeterCrystal_{i}", pos, s * 1.45f, crystalMat, frostStoneMat);
                }
                else
                {
                    CreateSnowPine(arenaRoot, $"SnowPine_{i}", pos, s, barkMat, pineMat, snowMat);
                }
            }

            // Mid-ring crystalline formations & snow boulders
            for (int i = 0; i < 20; i++)
            {
                float angle = (i / 20f) * Mathf.PI * 2f + (float)(rng.NextDouble() * 0.18);
                float dist = 19f + (float)rng.NextDouble() * 9.5f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                if (i % 2 == 0)
                {
                    CreateIceCrystalCluster(arenaRoot, $"MidCrystal_{i}", pos, 0.72f + (float)rng.NextDouble() * 0.35f, crystalMat, frostStoneMat);
                }
                else
                {
                    CreateProp($"FrostBoulder_{i}", PrimitiveType.Sphere, arenaRoot, pos + new Vector3(0f, 0.38f, 0f), new Vector3(10f, (float)rng.NextDouble() * 360f, 8f), new Vector3(1.5f, 0.85f, 1.3f), frostStoneMat, false);
                    CreateProp($"BoulderSnowCap_{i}", PrimitiveType.Sphere, arenaRoot, pos + new Vector3(0f, 0.72f, 0f), Vector3.zero, new Vector3(1.25f, 0.32f, 1.1f), snowMat, false);
                }
            }

            // 6 Frost Obelisk Lanterns
            Vector3[] obeliskPositions =
            {
                new Vector3(10f, 0f, 9f),
                new Vector3(-10f, 0f, 9f),
                new Vector3(10f, 0f, -9f),
                new Vector3(-10f, 0f, -9f),
                new Vector3(0f, 0f, 16.5f),
                new Vector3(0f, 0f, -16.5f)
            };
            for (int i = 0; i < obeliskPositions.Length; i++)
            {
                CreateLantern(arenaRoot, $"FrostObelisk_{i}", obeliskPositions[i], frostStoneMat, snowMat, frostGlowMat, Palette.FrostLantern);
            }

            // Inner snowdrifts & frozen stones
            for (int i = 0; i < 12; i++)
            {
                float angle = (i / 12f) * Mathf.PI * 2f + 0.35f;
                float dist = 12f + (float)rng.NextDouble() * 14f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                CreateProp($"SnowDrift_{i}", PrimitiveType.Sphere, arenaRoot, pos + new Vector3(0f, 0.14f, 0f), new Vector3(0f, (float)rng.NextDouble() * 360f, 0f), new Vector3(1.55f, 0.34f, 1.15f), i % 3 == 0 ? crystalMat : snowMat, false);
            }
        }

        static void BuildCrimsonCastleRuins(Transform arenaRoot)
        {
            Texture2D stoneTex = CreateStoneTileTexture(64);
            Material floorMat = ToonMaterialFactory.CreateSurface(Palette.RuinsFloor, stoneTex, new Vector2(14f, 14f));
            Material ritualRingMat = ToonMaterialFactory.CreateSurface(Palette.RuinsFloorAccent, stoneTex, new Vector2(5f, 5f));
            Material stoneMat = ToonMaterialFactory.CreateToon(Palette.RuinsStone, 2.0f, 0.16f);
            Material darkPillarMat = ToonMaterialFactory.CreateToon(Palette.RuinsPillarDark, 2.0f, 0.14f);
            Material flameMat = ToonMaterialFactory.CreateToon(Palette.RuinsBrazierFlame, 1.3f, 0.65f, Palette.RuinsBrazierFlame * 1.65f);
            Material runeMat = ToonMaterialFactory.CreateToon(Palette.RuinsRuneGold, 1.4f, 0.55f, Palette.RuinsRuneGold * 1.15f);

            var floor = CreateProp("RuinsFloor", PrimitiveType.Cylinder, arenaRoot, new Vector3(0f, -0.25f, 0f), Vector3.zero, new Vector3(72f, 0.25f, 72f), floorMat, false);
            floor.layer = 0;

            CreateProp("RitualRing", PrimitiveType.Cylinder, arenaRoot, new Vector3(0f, 0.002f, 0f), Vector3.zero, new Vector3(12.5f, 0.002f, 12.5f), ritualRingMat, false);
            CreateProp("InnerGoldSeal", PrimitiveType.Cylinder, arenaRoot, new Vector3(0f, 0.004f, 0f), Vector3.zero, new Vector3(5.6f, 0.002f, 5.6f), darkPillarMat, false);

            var rng = new System.Random(6661);
            // Perimeter gothic stone pillars & broken arches
            const int pillarCount = 36;
            for (int i = 0; i < pillarCount; i++)
            {
                float angle = (i / (float)pillarCount) * Mathf.PI * 2f;
                float dist = 30.5f + (i % 2 == 0 ? 0.5f : 2.8f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                float h = (i % 3 == 0) ? 2.6f : (i % 3 == 1 ? 4.4f : 3.5f);
                CreateRuinPillar(arenaRoot, $"GothicPillar_{i}", pos, angle * Mathf.Rad2Deg, h, stoneMat, darkPillarMat, i % 4 == 0 ? runeMat : null);
            }

            // Mid-ring crumbling wall blocks & crimson rune obelisks
            for (int i = 0; i < 18; i++)
            {
                float angle = (i / 18f) * Mathf.PI * 2f + 0.12f;
                float dist = 19.5f + (float)rng.NextDouble() * 8.5f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                if (i % 3 == 0)
                {
                    CreateRuinPillar(arenaRoot, $"MidObelisk_{i}", pos, (float)rng.NextDouble() * 360f, 1.9f, darkPillarMat, stoneMat, flameMat);
                }
                else
                {
                    CreateProp($"RuinBlock_{i}", PrimitiveType.Cube, arenaRoot, pos + new Vector3(0f, 0.42f, 0f), new Vector3(4f, (float)rng.NextDouble() * 360f, -6f), new Vector3(1.6f, 0.85f, 1.1f), stoneMat, false);
                }
            }

            // 6 Gothic Fire Braziers lighting the courtyard
            Vector3[] brazierPositions =
            {
                new Vector3(10.5f, 0f, 8.5f),
                new Vector3(-10.5f, 0f, 8.5f),
                new Vector3(10.5f, 0f, -8.5f),
                new Vector3(-10.5f, 0f, -8.5f),
                new Vector3(0f, 0f, 16.5f),
                new Vector3(0f, 0f, -16.5f)
            };
            for (int i = 0; i < brazierPositions.Length; i++)
            {
                CreateFireBrazier(arenaRoot, $"Brazier_{i}", brazierPositions[i], darkPillarMat, stoneMat, flameMat);
            }

            // Scattered masonry stones
            for (int i = 0; i < 10; i++)
            {
                float angle = (i / 10f) * Mathf.PI * 2f + 0.42f;
                float dist = 12.5f + (float)rng.NextDouble() * 14f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                CreateProp($"Debris_{i}", PrimitiveType.Cube, arenaRoot, pos + new Vector3(0f, 0.18f, 0f), new Vector3(12f, (float)rng.NextDouble() * 360f, 7f), new Vector3(0.95f, 0.36f, 0.78f), stoneMat, false);
            }
        }

        public static CameraRigController SetupCameraRig(Transform playerTransform)
        {
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            mainCam.fieldOfView = 50f;
            var brain = mainCam.GetComponent<CinemachineBrain>();
            if (brain == null) brain = mainCam.gameObject.AddComponent<CinemachineBrain>();

            var rigGo = GameObject.Find("RedHoodVCam");
            if (rigGo == null) rigGo = new GameObject("RedHoodVCam");

            var vcam = rigGo.GetComponent<CinemachineCamera>();
            if (vcam == null) vcam = rigGo.AddComponent<CinemachineCamera>();
            vcam.Target.TrackingTarget = playerTransform;
            vcam.Target.LookAtTarget = playerTransform;
            vcam.Lens.FieldOfView = 50f;

            var follow = rigGo.GetComponent<CinemachineFollow>();
            if (follow == null) follow = rigGo.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0f, 13.5f, -10.5f);
            follow.TrackerSettings = new TrackerSettings
            {
                BindingMode = BindingMode.WorldSpace,
                PositionDamping = new Vector3(0.55f, 0.55f, 0.55f)
            };

            var composer = rigGo.GetComponent<CinemachineRotationComposer>();
            if (composer == null) composer = rigGo.AddComponent<CinemachineRotationComposer>();
            composer.TargetOffset = new Vector3(0f, 0.7f, 0f);
            composer.Damping = new Vector2(0.35f, 0.35f);

            var listener = rigGo.GetComponent<CinemachineImpulseListener>();
            if (listener == null) listener = rigGo.AddComponent<CinemachineImpulseListener>();

            var controller = rigGo.GetComponent<CameraRigController>();
            if (controller == null) controller = rigGo.AddComponent<CameraRigController>();
            controller.Target = playerTransform;
            controller.VCam = vcam;
            controller.FollowComponent = follow;

            rigGo.transform.position = playerTransform.position + follow.FollowOffset;
            rigGo.transform.LookAt(playerTransform.position + composer.TargetOffset);
            mainCam.transform.SetPositionAndRotation(rigGo.transform.position, rigGo.transform.rotation);

            return controller;
        }

        static void CreateTree(Transform parent, string name, Vector3 pos, float scale, Material barkMat, Material foliageMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.localScale = Vector3.one * scale;

            CreateProp("Trunk", PrimitiveType.Cylinder, root, new Vector3(0f, 1.1f, 0f), new Vector3(2f, 0f, -2f), new Vector3(0.82f, 1.1f, 0.82f), barkMat, false);
            CreateProp("CrownLow", PrimitiveType.Sphere, root, new Vector3(0f, 2.2f, 0f), Vector3.zero, new Vector3(3.6f, 2.5f, 3.6f), foliageMat, false);
            CreateProp("CrownHigh", PrimitiveType.Sphere, root, new Vector3(0.15f, 3.5f, -0.1f), Vector3.zero, new Vector3(2.6f, 2.1f, 2.6f), foliageMat, false);
        }

        static void CreateSnowPine(Transform parent, string name, Vector3 pos, float scale, Material barkMat, Material pineMat, Material snowMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.localScale = Vector3.one * scale;

            CreateProp("Trunk", PrimitiveType.Cylinder, root, new Vector3(0f, 0.9f, 0f), Vector3.zero, new Vector3(0.65f, 0.9f, 0.65f), barkMat, false);
            CreateProp("Tier1", PrimitiveType.Sphere, root, new Vector3(0f, 1.85f, 0f), Vector3.zero, new Vector3(3.3f, 1.65f, 3.3f), pineMat, false);
            CreateProp("Snow1", PrimitiveType.Sphere, root, new Vector3(0f, 2.30f, 0f), Vector3.zero, new Vector3(2.85f, 0.75f, 2.85f), snowMat, false);
            CreateProp("Tier2", PrimitiveType.Sphere, root, new Vector3(0f, 3.15f, 0f), Vector3.zero, new Vector3(2.35f, 1.55f, 2.35f), pineMat, false);
            CreateProp("Snow2", PrimitiveType.Sphere, root, new Vector3(0f, 3.65f, 0f), Vector3.zero, new Vector3(1.85f, 0.72f, 1.85f), snowMat, false);
            CreateProp("TipSnow", PrimitiveType.Sphere, root, new Vector3(0f, 4.45f, 0f), Vector3.zero, new Vector3(1.1f, 1.15f, 1.1f), snowMat, false);
        }

        static void CreateIceCrystalCluster(Transform parent, string name, Vector3 pos, float scale, Material crystalMat, Material baseMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.localScale = Vector3.one * scale;

            CreateProp("Base", PrimitiveType.Cylinder, root, new Vector3(0f, 0.18f, 0f), Vector3.zero, new Vector3(1.5f, 0.18f, 1.5f), baseMat, false);
            CreateProp("ShardMain", PrimitiveType.Cube, root, new Vector3(0f, 1.35f, 0f), new Vector3(6f, 22f, -5f), new Vector3(0.75f, 2.5f, 0.75f), crystalMat, false);
            CreateProp("ShardSideA", PrimitiveType.Cube, root, new Vector3(0.55f, 0.85f, 0.25f), new Vector3(-18f, 45f, -24f), new Vector3(0.48f, 1.55f, 0.48f), crystalMat, false);
            CreateProp("ShardSideB", PrimitiveType.Cube, root, new Vector3(-0.48f, 0.72f, -0.32f), new Vector3(20f, -30f, 22f), new Vector3(0.44f, 1.35f, 0.44f), crystalMat, false);
        }

        static void CreateRuinPillar(Transform parent, string name, Vector3 pos, float yawDeg, float height, Material stoneMat, Material darkMat, Material runeMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            CreateProp("Plinth", PrimitiveType.Cube, root, new Vector3(0f, 0.25f, 0f), Vector3.zero, new Vector3(1.65f, 0.5f, 1.65f), darkMat, false);
            CreateProp("Shaft", PrimitiveType.Cylinder, root, new Vector3(0f, height * 0.5f + 0.3f, 0f), Vector3.zero, new Vector3(1.05f, height * 0.5f, 1.05f), stoneMat, false);
            CreateProp("Capital", PrimitiveType.Cube, root, new Vector3(0f, height + 0.35f, 0f), new Vector3(0f, 0f, height < 3f ? 9f : 0f), new Vector3(1.55f, 0.42f, 1.55f), darkMat, false);
            if (runeMat != null)
            {
                CreateProp("RuneBand", PrimitiveType.Cylinder, root, new Vector3(0f, height * 0.62f, 0f), Vector3.zero, new Vector3(1.12f, 0.14f, 1.12f), runeMat, false);
            }
        }

        static void CreateFireBrazier(Transform parent, string name, Vector3 pos, Material darkMat, Material stoneMat, Material flameMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            CreateProp("Pedestal", PrimitiveType.Cylinder, root, new Vector3(0f, 0.55f, 0f), Vector3.zero, new Vector3(0.75f, 0.55f, 0.75f), darkMat, false);
            CreateProp("Bowl", PrimitiveType.Cylinder, root, new Vector3(0f, 1.25f, 0f), Vector3.zero, new Vector3(1.15f, 0.22f, 1.15f), stoneMat, false);
            CreateProp("FlameCore", PrimitiveType.Cube, root, new Vector3(0f, 1.72f, 0f), new Vector3(24f, 45f, 18f), new Vector3(0.55f, 0.78f, 0.55f), flameMat, false);

            var lightGo = new GameObject("BrazierLight");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.95f, 0f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = Palette.RuinsBrazierFlame;
            pt.intensity = 3.8f;
            pt.range = 9.5f;
        }

        static void CreateLantern(Transform parent, string name, Vector3 pos, Material postMat, Material capMat, Material glowMat, Color lightColor)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            CreateProp("Base", PrimitiveType.Cylinder, root, new Vector3(0f, 0.15f, 0f), Vector3.zero, new Vector3(0.55f, 0.15f, 0.55f), capMat, false);
            CreateProp("Post", PrimitiveType.Cylinder, root, new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(0.16f, 1.0f, 0.16f), postMat, false);
            CreateProp("Lamp", PrimitiveType.Cube, root, new Vector3(0f, 2.15f, 0f), Vector3.zero, new Vector3(0.36f, 0.42f, 0.36f), glowMat, false);
            CreateProp("Cap", PrimitiveType.Cylinder, root, new Vector3(0f, 2.45f, 0f), Vector3.zero, new Vector3(0.52f, 0.08f, 0.52f), capMat, false);

            var lightGo = new GameObject("LanternLight");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.1f, 0f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = lightColor;
            pt.intensity = 3.2f;
            pt.range = 8.5f;
        }

        static void CreateMushroom(Transform parent, string name, Vector3 pos, Material capMat, Material stemMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            CreateProp("Stem", PrimitiveType.Cylinder, root, new Vector3(0f, 0.12f, 0f), Vector3.zero, new Vector3(0.12f, 0.12f, 0.12f), stemMat, false);
            CreateProp("Cap", PrimitiveType.Sphere, root, new Vector3(0f, 0.25f, 0f), Vector3.zero, new Vector3(0.32f, 0.16f, 0.32f), capMat, false);
        }

        static GameObject CreateProp(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null)
                {
                    if (Application.isPlaying) Object.Destroy(c);
                    else Object.DestroyImmediate(c);
                }
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        static Texture2D CreateMossTexture(int size, int seed)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Point;
            var rng = new System.Random(seed);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = (float)rng.NextDouble();
                    float v = 0.88f + n * 0.20f;
                    if ((x + y * 3) % 19 == 0) v = 1.08f;
                    tex.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D CreateStoneTileTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Point;
            var rng = new System.Random(4242);
            int tile = size / 4;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool mortar = (x % tile == 0) || (y % tile == 0);
                    bool checker = ((x / tile) + (y / tile)) % 2 == 0;
                    float n = (float)rng.NextDouble() * 0.12f;
                    float v = mortar ? 0.62f : (checker ? 0.90f + n : 0.80f + n);
                    tex.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
