using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Handles Battle-Tribe Awakening feedback when Spirit reaches 100%, including 3D spirit ghosts,
    /// dynamic crimson-gold light burst, camera FOV punch, and post-processing impact spikes.
    /// </summary>
    public class AwakeningSystem : MonoBehaviour
    {
        void Start()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.AwakeningChanged += OnAwakeningChanged;
            }
        }

        void OnDestroy()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.AwakeningChanged -= OnAwakeningChanged;
            }
        }

        void OnAwakeningChanged(bool active)
        {
            var player = FindAnyObjectByType<RedHoodController>();
            Vector3 pos = player != null ? player.transform.position : Vector3.zero;
            Quaternion rot = player != null ? player.transform.rotation : Quaternion.identity;

            if (!active)
            {
                if (AutoAttackController.ActiveInstance != null && AutoAttackController.ActiveInstance.HasRelic(RelicKind.RelicBloodChalice))
                {
                    AutoAttackController.ActiveInstance.TriggerBloodChaliceFinale(pos);
                }
                return;
            }

            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayImpactCrown(pos, 1.4f, 8.8f, 3.0f, Palette.RedHoodPrimary, Palette.AccentEvoGold, 0.44f, true);
                FeelAndVfxManager.Instance.PlayTurbulentFirePlume(pos + Vector3.up * 0.15f, Palette.RedHoodPrimary, Palette.AccentEvoGold, 22, 1.4f, 1.45f, 1.35f, 2.35f);
                FeelAndVfxManager.Instance.PlayTurbulentRibbonSwirl(pos + Vector3.up * 0.55f, Palette.AccentAura, Palette.AccentEvoGold, 18, 1.6f, 1.45f, 2.45f);
                FeelAndVfxManager.Instance.PlayDistortionWave(pos, 1.6f, 13.5f, 0.38f, Palette.AccentEvoGold);
                FeelAndVfxManager.Instance.PlayDirectionalSparks(pos + Vector3.up * 0.8f, Vector3.zero, Palette.AccentEvoGold, 26, 1.45f, 1.25f, 2.4f);
                FeelAndVfxManager.Instance.PlayShockwaveRing(pos, 1.6f, 12.6f, Palette.AccentAura, Palette.VfxCoreWhite, 0.46f, true);
                FeelAndVfxManager.Instance.PlayVortexBurst(pos, 4.4f, Palette.AccentEvoGold, Palette.VfxCoreWhite, 0.56f);
                FeelAndVfxManager.Instance.PlayLightFlash(pos, Palette.AccentAura, 8.2f, 14.0f, 0.38f, true);
                FeelAndVfxManager.Instance.PlayGroundScorch(pos, 3.4f, Palette.AccentAura, 1.5f);
                FeelAndVfxManager.Instance.PlayAfterimage(pos, rot, Palette.RedHoodPrimary, Palette.AccentEvoGold, 0.36f);
                FeelAndVfxManager.Instance.TriggerImpactPostFx(0.48f, 0.52f, -4.5f, 0.32f);
                FeelAndVfxManager.Instance.SpawnFloatingText(pos + Vector3.up * 1.9f, L10n.Get("ui.banner.awakening", "戦闘民族覚醒！"), Palette.AccentAura, 1.55f);
                FeelAndVfxManager.Instance.FireImpulse(0.68f);
            }
            if (SynthAudioManager.Instance != null)
            {
                SynthAudioManager.Instance.PlayAwakening();
            }
        }
    }
}
