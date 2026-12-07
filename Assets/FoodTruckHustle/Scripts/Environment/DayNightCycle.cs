using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FoodTruckHustle
{
    /// <summary>
    /// Runs one business day from noon (0) to evening (1): the sun lowers, turns orange and dims, and ambient
    /// light drops. Raises GameEvents.TimeOfDayChanged; at 1 it stops by itself (Person 3 ends the day then).
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        [SerializeField] Light sun;
        [SerializeField] float dayLengthSeconds = 300f;
        [SerializeField] bool runOnStart = false;

        [Header("Noon -> evening")]
        [SerializeField] Color noonColor = new Color(1f, .96f, .88f);
        [SerializeField] Color eveningColor = new Color(1f, .55f, .3f);
        [SerializeField] float noonIntensity = 1.2f;
        [SerializeField] float eveningIntensity = 0.35f;
        [SerializeField] float noonPitch = 55f;
        [SerializeField] float eveningPitch = 6f;
        [SerializeField] float sunYaw = 150f;
        [SerializeField] float noonAmbient = 1f;
        [SerializeField] float eveningAmbient = 0.45f;

        [Header("Trilight Ambient (Evening Target)")]
        [SerializeField] Color eveningSkyColor = new Color(0.28f, 0.20f, 0.24f);
        [SerializeField] Color eveningEquatorColor = new Color(0.38f, 0.22f, 0.16f);
        [SerializeField] Color eveningGroundColor = new Color(0.14f, 0.11f, 0.12f);

        Color noonSkyColor;
        Color noonEquatorColor;
        Color noonGroundColor;
        bool ambientCaptured;

        VolumeProfile runtimePostProfile;
        ColorAdjustments postColorAdj;
        Vignette postVignette;

        public float Time01 { get; private set; }
        public float DayLengthSeconds
        {
            get => dayLengthSeconds;
            set => dayLengthSeconds = Mathf.Max(30f, value);
        }
        public bool Running { get; set; }
        public float Speed { get; set; } = 1f;

        void Awake()
        {
            CaptureNoonAmbient();
        }

        void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        void HandleGameStateChanged(GameState state)
        {
            Running = state == GameState.Open && Time01 < 1f;
        }

        void Start()
        {
            CaptureNoonAmbient();
            EnsureWarmPostProcessing();
            if (GameManager.Instance != null)
                Running = GameManager.Instance.CurrentState == GameState.Open && Time01 < 1f;
            else
                Running = runOnStart;
            Apply();
            GameEvents.RaiseTimeOfDayChanged(Time01);
        }

        void OnDestroy()
        {
            if (runtimePostProfile != null)
            {
                Destroy(runtimePostProfile);
                runtimePostProfile = null;
            }
        }

        void EnsureWarmPostProcessing()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                var urpCam = cam.GetComponent<UniversalAdditionalCameraData>();
                if (urpCam != null) urpCam.renderPostProcessing = true;
            }

            if (runtimePostProfile != null) return;
            var volGo = new GameObject("RuntimeWarmPostFX");
            volGo.transform.SetParent(transform, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;

            runtimePostProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            vol.profile = runtimePostProfile;

            var bloom = runtimePostProfile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.28f);
            bloom.scatter.Override(0.62f);

            postColorAdj = runtimePostProfile.Add<ColorAdjustments>(true);
            postColorAdj.saturation.Override(10f);
            postColorAdj.contrast.Override(6f);
            postColorAdj.colorFilter.Override(new Color(1f, 0.99f, 0.96f, 1f));

            postVignette = runtimePostProfile.Add<Vignette>(true);
            postVignette.intensity.Override(0.12f);
            postVignette.smoothness.Override(0.45f);
        }

        void Update()
        {
            if (Running && dayLengthSeconds > 0f)
                SetTime(Time01 + Time.deltaTime * Speed / dayLengthSeconds);
        }

        /// <summary>Jumps to a time of day (0 = noon, 1 = evening).</summary>
        public void SetTime(float t)
        {
            t = Mathf.Clamp01(t);
            if (t == Time01) return;
            Time01 = t;
            Apply();
            GameEvents.RaiseTimeOfDayChanged(t);
            if (t >= 1f) Running = false;
        }

        public void Restart()
        {
            Time01 = 0f;
            Apply();
            GameEvents.RaiseTimeOfDayChanged(0f);
            Running = true;
        }

        void CaptureNoonAmbient()
        {
            if (ambientCaptured) return;
            ambientCaptured = true;
            noonSkyColor = RenderSettings.ambientSkyColor;
            noonEquatorColor = RenderSettings.ambientEquatorColor;
            noonGroundColor = RenderSettings.ambientGroundColor;
        }

        void Apply()
        {
            CaptureNoonAmbient();
            float k = Mathf.SmoothStep(0f, 1f, Time01);
            RenderSettings.ambientIntensity = Mathf.Lerp(noonAmbient, eveningAmbient, k);
            RenderSettings.ambientSkyColor = Color.Lerp(noonSkyColor, eveningSkyColor, k);
            RenderSettings.ambientEquatorColor = Color.Lerp(noonEquatorColor, eveningEquatorColor, k);
            RenderSettings.ambientGroundColor = Color.Lerp(noonGroundColor, eveningGroundColor, k);

            if (postColorAdj != null)
            {
                postColorAdj.colorFilter.Override(Color.Lerp(
                    new Color(1f, 0.99f, 0.96f, 1f),
                    new Color(1f, 0.90f, 0.80f, 1f),
                    k));
            }
            if (postVignette != null)
                postVignette.intensity.Override(Mathf.Lerp(0.12f, 0.24f, k));

            if (sun == null) return;
            sun.color = Color.Lerp(noonColor, eveningColor, k);
            sun.intensity = Mathf.Lerp(noonIntensity, eveningIntensity, k);
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(noonPitch, eveningPitch, k), sunYaw, 0f);
        }
    }
}
