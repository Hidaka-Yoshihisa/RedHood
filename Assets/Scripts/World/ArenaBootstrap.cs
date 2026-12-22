using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Ensures the active stage's procedural toon 3D arena (Full Moon Forest,
    /// Silver Frost Gorge, or Crimson Castle Ruins) is built at startup and supports
    /// live biome rebuilding when switching stages in the Expedition Prep Hub.
    /// </summary>
    public class ArenaBootstrap : MonoBehaviour
    {
        public static ArenaBootstrap Instance { get; private set; }
        public StageId CurrentStage { get; private set; } = StageId.FullMoonForest;

        void Awake()
        {
            Instance = this;
            StageId initial = StageId.FullMoonForest;
            if (LiveServicesBootstrap.Instance != null && LiveServicesBootstrap.Instance.Progress != null)
            {
                initial = LiveServicesBootstrap.Instance.Progress.GetSelectedStage();
            }
            ApplyStage(initial, forceRebuild: true);
        }

        void Start()
        {
            if (LiveServicesBootstrap.Instance != null && LiveServicesBootstrap.Instance.Progress != null)
            {
                StageId saved = LiveServicesBootstrap.Instance.Progress.GetSelectedStage();
                if (saved != CurrentStage)
                {
                    ApplyStage(saved, forceRebuild: true);
                }
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ApplyStage(StageId stage, bool forceRebuild = false)
        {
            if (!forceRebuild && stage == CurrentStage && transform.childCount > 0)
            {
                ForestArenaBuilder.ApplyStagePreviewLighting(stage);
                return;
            }
            CurrentStage = stage;
            ForestArenaBuilder.BuildArena(transform, stage);
        }
    }
}
