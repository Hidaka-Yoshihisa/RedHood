using Unity.Cinemachine;
using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Handles Title idle camera orbit, Hub close-up framing (left-shifted),
    /// gameplay top-down follow rig, and spring-damped FOV impact punches synchronized with major SE/VFX.
    /// </summary>
    public class CameraRigController : MonoBehaviour
    {
        public static CameraRigController Instance { get; private set; }

        public Transform Target;
        public CinemachineCamera VCam;
        public CinemachineFollow FollowComponent;

        private CinemachineRotationComposer _composer;
        private readonly Vector3 _gameplayOffset = new Vector3(0f, 13.5f, -10.5f);
        private readonly Vector3 _titleOffset = new Vector3(0f, 3.6f, -5.8f);
        private readonly Vector3 _hubOffset = new Vector3(1.50f, 1.48f, -3.45f);
        private readonly Vector3 _defaultTargetOffset = new Vector3(0f, 0.7f, 0f);
        private readonly Vector3 _hubTargetOffset = new Vector3(1.50f, 0.80f, 0f);
        private float _orbitAngle = 155f;

        private const float BaseFov = 50f;
        private float _fovPunchTimer;
        private float _fovPunchDuration = 0.22f;
        private float _fovPunchDelta;

        public float CurrentLensFov => VCam != null ? VCam.Lens.FieldOfView : BaseFov;

        void Awake()
        {
            Instance = this;
            _composer = GetComponent<CinemachineRotationComposer>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void TriggerFovPunch(float deltaFov = -3.6f, float duration = 0.22f)
        {
            if (!GameSettings.ScreenShakeEnabled) return;
            _fovPunchDuration = Mathf.Max(0.08f, duration);
            _fovPunchTimer = _fovPunchDuration;
            _fovPunchDelta = Mathf.Clamp(deltaFov, -7.5f, 6.0f);
        }

        void Update()
        {
            if (VCam == null || FollowComponent == null) return;

            RunState state = GameLoop.Instance != null ? GameLoop.Instance.State : RunState.Title;
            float lerpFactor = 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime);

            if (state == RunState.Title)
            {
                _orbitAngle += 5.0f * Time.unscaledDeltaTime;
                Quaternion rot = Quaternion.Euler(0f, _orbitAngle, 0f);
                FollowComponent.FollowOffset = Vector3.Lerp(FollowComponent.FollowOffset, rot * _titleOffset, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
                if (_composer != null) _composer.TargetOffset = Vector3.Lerp(_composer.TargetOffset, _defaultTargetOffset, lerpFactor);
            }
            else if (state == RunState.Hub)
            {
                FollowComponent.FollowOffset = Vector3.Lerp(FollowComponent.FollowOffset, _hubOffset, lerpFactor);
                if (_composer != null) _composer.TargetOffset = Vector3.Lerp(_composer.TargetOffset, _hubTargetOffset, lerpFactor);
            }
            else
            {
                FollowComponent.FollowOffset = Vector3.Lerp(FollowComponent.FollowOffset, _gameplayOffset, lerpFactor);
                if (_composer != null) _composer.TargetOffset = Vector3.Lerp(_composer.TargetOffset, _defaultTargetOffset, lerpFactor);
            }

            if (_fovPunchTimer > 0f)
            {
                _fovPunchTimer -= Time.unscaledDeltaTime;
                float u = 1f - Mathf.Clamp01(_fovPunchTimer / _fovPunchDuration);
                // Fast inward punch with subtle spring rebound back to BaseFov
                float spring = Mathf.Sin(u * Mathf.PI * 1.45f) * (1f - u);
                VCam.Lens.FieldOfView = BaseFov + _fovPunchDelta * spring;
                if (_fovPunchTimer <= 0f)
                {
                    _fovPunchTimer = 0f;
                    VCam.Lens.FieldOfView = BaseFov;
                }
            }
            else if (Mathf.Abs(VCam.Lens.FieldOfView - BaseFov) > 0.001f)
            {
                VCam.Lens.FieldOfView = BaseFov;
            }
        }
    }
}
