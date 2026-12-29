using UnityEngine;

namespace RedHoodSurvivor
{
    public enum ChestVariant
    {
        StandardGranny = 0,
        ForestElder = 1,
        GlacialCrystal = 2,
        CrimsonReliquary = 3
    }

    /// <summary>
    /// Dropped by defeated Mid-Bosses and Treasure Wolves. Supports Standard Granny Chest
    /// plus 3 biome-exclusive 3D chests (Forest Elder, Glacial Crystal, Crimson Reliquary).
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class GrannyChest : MonoBehaviour
    {
        public bool Collected { get; private set; }
        public ChestVariant Variant { get; private set; } = ChestVariant.StandardGranny;

        private Transform _visualPivot;
        private Transform _beaconTransform;
        private float _bobTime;
        private bool _built;

        void Awake()
        {
            var col = GetComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.20f;
        }

        void Start()
        {
            if (!_built)
            {
                SetupVariant(Variant);
            }
        }

        public void SetupVariant(ChestVariant variant)
        {
            Variant = variant;
            _built = true;

            if (_visualPivot != null) Destroy(_visualPivot.gameObject);
            if (_beaconTransform != null) Destroy(_beaconTransform.gameObject);

            BuildVisual(variant);
        }

        void BuildVisual(ChestVariant variant)
        {
            _visualPivot = new GameObject("ChestVisual").transform;
            _visualPivot.SetParent(transform, false);
            _visualPivot.localPosition = new Vector3(0f, 0.45f, 0f);

            Color beaconCol = Palette.AccentXP;

            if (variant == ChestVariant.ForestElder)
            {
                // Stage 1 Exclusive: Ancient Moss-Wood & Emerald-Gold Elder Chest with 3D Vine Wreath
                var elderWood = ToonMaterialFactory.CreateToon(new Color(0.26f, 0.34f, 0.20f), 2.0f, 0.24f);
                var goldMat = ToonMaterialFactory.CreateToon(Palette.AccentEvoGold, 1.8f, 0.50f, Palette.AccentEvoGold * 0.85f);
                var emeraldMat = ToonMaterialFactory.CreateToon(Palette.AccentHeal, 1.6f, 0.55f, Palette.AccentHeal * 1.15f);
                beaconCol = Palette.AccentHeal;

                CreatePart("Body", PrimitiveType.Cube, _visualPivot, new Vector3(0f, -0.08f, 0f), Vector3.zero, new Vector3(1.02f, 0.54f, 0.76f), elderWood);
                CreatePart("Lid", PrimitiveType.Cylinder, _visualPivot, new Vector3(0f, 0.22f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.76f, 0.51f, 0.76f), elderWood);
                CreatePart("GoldBandL", PrimitiveType.Cube, _visualPivot, new Vector3(-0.32f, 0.05f, 0f), Vector3.zero, new Vector3(0.11f, 0.70f, 0.80f), goldMat);
                CreatePart("GoldBandR", PrimitiveType.Cube, _visualPivot, new Vector3(0.32f, 0.05f, 0f), Vector3.zero, new Vector3(0.11f, 0.70f, 0.80f), goldMat);
                CreatePart("EmeraldCore", PrimitiveType.Sphere, _visualPivot, new Vector3(0f, 0.16f, 0.40f), Vector3.zero, new Vector3(0.28f, 0.28f, 0.18f), emeraldMat);
                CreatePart("LeafCrownL", PrimitiveType.Sphere, _visualPivot, new Vector3(-0.24f, 0.44f, 0f), new Vector3(0f, 0f, 24f), new Vector3(0.36f, 0.14f, 0.24f), emeraldMat);
                CreatePart("LeafCrownR", PrimitiveType.Sphere, _visualPivot, new Vector3(0.24f, 0.44f, 0f), new Vector3(0f, 0f, -24f), new Vector3(0.36f, 0.14f, 0.24f), emeraldMat);

                var vineGo = new GameObject("ElderVineWreath");
                vineGo.transform.SetParent(_visualPivot, false);
                vineGo.transform.localPosition = new Vector3(0f, -0.24f, 0f);
                vineGo.transform.localScale = new Vector3(0.78f, 0.95f, 0.78f);
                vineGo.AddComponent<MeshFilter>().sharedMesh = ProceduralVfxMeshes.GetThornVineRingMesh();
                vineGo.AddComponent<MeshRenderer>().sharedMaterial = emeraldMat;
            }
            else if (variant == ChestVariant.GlacialCrystal)
            {
                // Stage 2 Exclusive: Crystalline Aurora Ice Chest with 3D Frost Crystal Spikes
                var iceBodyMat = ToonMaterialFactory.CreateToon(new Color(0.54f, 0.84f, 0.98f), 1.8f, 0.55f, Palette.FrostCrystal * 0.42f);
                var silverMat = ToonMaterialFactory.CreateToon(Palette.FrostPineSnow, 1.8f, 0.45f, Palette.VfxCoreWhite * 0.35f);
                var crystalMat = ToonMaterialFactory.CreateToon(Palette.FrostCrystal, 1.5f, 0.65f, Palette.FrostCrystal * 1.25f);
                beaconCol = Palette.FrostCrystal;

                CreatePart("Body", PrimitiveType.Cube, _visualPivot, new Vector3(0f, -0.06f, 0f), Vector3.zero, new Vector3(0.98f, 0.56f, 0.74f), iceBodyMat);
                CreatePart("Lid", PrimitiveType.Cube, _visualPivot, new Vector3(0f, 0.24f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0.86f, 0.26f, 0.66f), silverMat);
                CreatePart("SilverBandL", PrimitiveType.Cube, _visualPivot, new Vector3(-0.32f, 0.04f, 0f), Vector3.zero, new Vector3(0.10f, 0.68f, 0.78f), silverMat);
                CreatePart("SilverBandR", PrimitiveType.Cube, _visualPivot, new Vector3(0.32f, 0.04f, 0f), Vector3.zero, new Vector3(0.10f, 0.68f, 0.78f), silverMat);
                CreatePart("AuroraGem", PrimitiveType.Cube, _visualPivot, new Vector3(0f, 0.12f, 0.40f), new Vector3(0f, 0f, 45f), new Vector3(0.24f, 0.24f, 0.14f), crystalMat);

                var spikesGo = new GameObject("ChestCrystalCrown");
                spikesGo.transform.SetParent(_visualPivot, false);
                spikesGo.transform.localPosition = new Vector3(0f, 0.32f, 0f);
                spikesGo.transform.localScale = new Vector3(0.55f, 0.48f, 0.55f);
                spikesGo.AddComponent<MeshFilter>().sharedMesh = ProceduralVfxMeshes.GetCrystalSpikeClusterMesh();
                spikesGo.AddComponent<MeshRenderer>().sharedMaterial = crystalMat;
            }
            else if (variant == ChestVariant.CrimsonReliquary)
            {
                // Stage 3 Exclusive: Obsidian & Blood-Moon Gothic Reliquary Coffer
                var obsidianMat = ToonMaterialFactory.CreateToon(Palette.RuinsPillarDark, 2.2f, 0.28f);
                var crimsonMat = ToonMaterialFactory.CreateToon(Palette.RuinsEclipse, 1.7f, 0.55f, Palette.RuinsEclipse * 1.15f);
                var runeGoldMat = ToonMaterialFactory.CreateToon(Palette.RuinsRuneGold, 1.8f, 0.50f, Palette.RuinsRuneGold * 0.85f);
                beaconCol = Palette.RuinsEclipse;

                CreatePart("Body", PrimitiveType.Cube, _visualPivot, new Vector3(0f, -0.06f, 0f), Vector3.zero, new Vector3(1.06f, 0.56f, 0.74f), obsidianMat);
                CreatePart("CoffinLid", PrimitiveType.Cube, _visualPivot, new Vector3(0f, 0.26f, 0f), Vector3.zero, new Vector3(0.92f, 0.24f, 0.64f), obsidianMat);
                CreatePart("GoldTrimL", PrimitiveType.Cube, _visualPivot, new Vector3(-0.36f, 0.05f, 0f), Vector3.zero, new Vector3(0.10f, 0.72f, 0.78f), runeGoldMat);
                CreatePart("GoldTrimR", PrimitiveType.Cube, _visualPivot, new Vector3(0.36f, 0.05f, 0f), Vector3.zero, new Vector3(0.10f, 0.72f, 0.78f), runeGoldMat);
                CreatePart("BloodCrossV", PrimitiveType.Cube, _visualPivot, new Vector3(0f, 0.10f, 0.39f), Vector3.zero, new Vector3(0.12f, 0.52f, 0.08f), crimsonMat);
                CreatePart("BloodCrossH", PrimitiveType.Cube, _visualPivot, new Vector3(0f, 0.18f, 0.39f), Vector3.zero, new Vector3(0.36f, 0.12f, 0.08f), crimsonMat);
                CreatePart("HornSpireL", PrimitiveType.Cube, _visualPivot, new Vector3(-0.44f, 0.42f, 0f), new Vector3(0f, 0f, 22f), new Vector3(0.10f, 0.32f, 0.14f), crimsonMat);
                CreatePart("HornSpireR", PrimitiveType.Cube, _visualPivot, new Vector3(0.44f, 0.42f, 0f), new Vector3(0f, 0f, -22f), new Vector3(0.10f, 0.32f, 0.14f), crimsonMat);
            }
            else
            {
                var woodMat = ToonMaterialFactory.CreateToon(Palette.Bark, 2.0f, 0.2f);
                var goldMat = ToonMaterialFactory.CreateToon(Palette.AccentEvoGold, 1.8f, 0.45f, Palette.AccentEvoGold * 0.7f);
                var ribbonMat = ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 1.8f, 0.35f, Palette.RedHoodPrimary * 0.45f);

                CreatePart("Body", PrimitiveType.Cube, _visualPivot, new Vector3(0f, -0.08f, 0f), Vector3.zero, new Vector3(0.95f, 0.52f, 0.72f), woodMat);
                CreatePart("Lid", PrimitiveType.Cylinder, _visualPivot, new Vector3(0f, 0.20f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.72f, 0.48f, 0.72f), woodMat);
                CreatePart("GoldBandL", PrimitiveType.Cube, _visualPivot, new Vector3(-0.30f, 0.04f, 0f), Vector3.zero, new Vector3(0.10f, 0.66f, 0.76f), goldMat);
                CreatePart("GoldBandR", PrimitiveType.Cube, _visualPivot, new Vector3(0.30f, 0.04f, 0f), Vector3.zero, new Vector3(0.10f, 0.66f, 0.76f), goldMat);
                CreatePart("RibbonCenter", PrimitiveType.Cube, _visualPivot, new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(0.16f, 0.72f, 0.78f), ribbonMat);
                CreatePart("LockClasp", PrimitiveType.Sphere, _visualPivot, new Vector3(0f, 0.14f, 0.38f), Vector3.zero, new Vector3(0.22f, 0.22f, 0.14f), goldMat);
            }

            var beamMat = ToonMaterialFactory.CreateToon(beaconCol, 0f, 0.5f, beaconCol * 1.25f);
            _beaconTransform = CreatePart("Beacon", PrimitiveType.Cylinder, transform, new Vector3(0f, 2.3f, 0f), Vector3.zero, new Vector3(0.20f, 2.3f, 0.20f), beamMat).transform;
        }

        void Update()
        {
            if (Collected || _visualPivot == null) return;
            _bobTime += Time.deltaTime;
            _visualPivot.Rotate(Vector3.up, 68f * Time.deltaTime, Space.World);
            _visualPivot.localPosition = new Vector3(0f, 0.50f + Mathf.Sin(_bobTime * 3.2f) * 0.12f, 0f);
        }

        public void Collect(RedHoodController player)
        {
            if (Collected) return;
            Collected = true;

            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayLevelUpConfetti(transform.position);
            }
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.OpenGrannyChest(Variant);
            }
            Destroy(gameObject);
        }

        public static ChestVariant GetStageExclusiveVariant(StageId stage)
        {
            return stage switch
            {
                StageId.SilverFrostGorge => ChestVariant.GlacialCrystal,
                StageId.CrimsonCastleRuins => ChestVariant.CrimsonReliquary,
                _ => ChestVariant.ForestElder
            };
        }

        static GameObject CreatePart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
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
