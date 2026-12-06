using UnityEngine;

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
        [SerializeField] bool runOnStart = true;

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

        public float Time01 { get; private set; }
        public float DayLengthSeconds => dayLengthSeconds;
        public bool Running { get; set; }
        public float Speed { get; set; } = 1f;

        void Start()
        {
            Running = runOnStart;
            Apply();
            GameEvents.RaiseTimeOfDayChanged(Time01);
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

        void Apply()
        {
            float k = Mathf.SmoothStep(0f, 1f, Time01);
            RenderSettings.ambientIntensity = Mathf.Lerp(noonAmbient, eveningAmbient, k);
            if (sun == null) return;
            sun.color = Color.Lerp(noonColor, eveningColor, k);
            sun.intensity = Mathf.Lerp(noonIntensity, eveningIntensity, k);
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(noonPitch, eveningPitch, k), sunYaw, 0f);
        }
    }
}
