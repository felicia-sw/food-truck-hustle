using System.Collections;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Truck ceiling lights (ENV-09). They switch on in the evening (TimeOfDayChanged >= switchOnAt): the LED
    /// panels at once, the warm neon tubes (Lv1 TL) after a few start-up flickers, then an occasional flicker.
    /// </summary>
    public class CabinLights : MonoBehaviour
    {
        [SerializeField] float switchOnAt = 0.55f;
        [SerializeField] Light[] neonTubes;
        [SerializeField] Light[] ledPanels;
        [SerializeField] float flickersPerMinute = 3f;
        [Tooltip("Scales the scene intensities of the tubes and panels. At 1 the evening cabin was brighter than noon.")]
        [SerializeField, Range(0f, 1f)] float brightness = 0.4f;

        float[] neonBase;
        Coroutine startUp;

        public bool IsOn { get; private set; }

        void Awake()
        {
            neonBase = new float[neonTubes.Length];
            for (int i = 0; i < neonTubes.Length; i++) neonBase[i] = neonTubes[i] != null ? neonTubes[i].intensity * brightness : 0f;
            foreach (var l in ledPanels) if (l != null) l.intensity *= brightness;
            SetAll(false);
        }

        void OnEnable() => GameEvents.TimeOfDayChanged += OnTimeOfDay;
        void OnDisable() => GameEvents.TimeOfDayChanged -= OnTimeOfDay;

        void OnTimeOfDay(float t)
        {
            bool want = t >= switchOnAt;
            if (want != IsOn) Switch(want);
        }

        public void Switch(bool on)
        {
            IsOn = on;
            if (startUp != null) StopCoroutine(startUp);
            startUp = null;
            if (!on) { SetAll(false); return; }
            foreach (var l in ledPanels) if (l != null) l.enabled = true;
            startUp = StartCoroutine(NeonStartUp());
        }

        IEnumerator NeonStartUp()
        {
            for (int i = 0; i < 4; i++)
            {
                SetNeon(i % 2 == 1, 1f);
                yield return new WaitForSeconds(Random.Range(0.06f, 0.18f));
            }
            SetNeon(true, 1f);
            startUp = null;
        }

        void Update()
        {
            if (!IsOn || startUp != null || neonTubes.Length == 0) return;
            if (Random.value < flickersPerMinute / 60f * Time.deltaTime)
                StartCoroutine(Flicker(Random.Range(0, neonTubes.Length)));
        }

        IEnumerator Flicker(int index)
        {
            var tube = neonTubes[index];
            if (tube == null) yield break;
            for (int i = 0; i < 3 && IsOn; i++)
            {
                tube.intensity = neonBase[index] * 0.2f;
                yield return new WaitForSeconds(0.05f);
                tube.intensity = neonBase[index];
                yield return new WaitForSeconds(Random.Range(0.03f, 0.1f));
            }
        }

        void SetNeon(bool on, float scale)
        {
            for (int i = 0; i < neonTubes.Length; i++)
            {
                if (neonTubes[i] == null) continue;
                neonTubes[i].enabled = on;
                neonTubes[i].intensity = neonBase[i] * scale;
            }
        }

        void SetAll(bool on)
        {
            SetNeon(on, 1f);
            foreach (var l in ledPanels) if (l != null) l.enabled = on;
        }
    }
}
