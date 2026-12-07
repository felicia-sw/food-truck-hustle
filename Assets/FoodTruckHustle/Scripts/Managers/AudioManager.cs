using System;
using System.Collections.Generic;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Global SFX manager listening to GameEvents.OnPlaySfx and key gameplay events.
    /// Plays Inspector-assigned AudioClips when available, or lightweight procedural synth clips as fallback
    /// so every action has audio feedback immediately.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Serializable]
        public struct SfxEntry
        {
            public string id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
        }

        [SerializeField] AudioSource sfxSource;
        [SerializeField] AudioSource bgmSource;
        AudioSource chopSfxSource;
        [SerializeField] AudioClip bgmClip;
        [SerializeField, Range(0f, 1f)] float masterVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] float bgmVolume = 0.28f;
        [SerializeField] bool playBgmOnStart = true;
        [SerializeField] SfxEntry[] clips;

        readonly Dictionary<string, SfxEntry> clipMap = new Dictionary<string, SfxEntry>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, AudioClip> proceduralCache = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
        static AudioClip cachedProceduralBgm;
        float bgmDuckMultiplier = 1f;
        bool isUrgentBgmPitch;

        public float MasterVolume
        {
            get => masterVolume;
            set
            {
                masterVolume = Mathf.Clamp01(value);
                AudioListener.volume = masterVolume;
                UpdateBgmVolume();
            }
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (sfxSource == null)
            {
                sfxSource = GetComponent<AudioSource>();
                if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.spatialBlend = 0f;
            }

            if (chopSfxSource == null)
            {
                var chopGo = new GameObject("Chop_AudioSource");
                chopGo.transform.SetParent(transform, false);
                chopSfxSource = chopGo.AddComponent<AudioSource>();
                chopSfxSource.playOnAwake = false;
                chopSfxSource.spatialBlend = 0f;
            }

            if (bgmSource == null)
            {
                var bgmGo = new GameObject("BGM_AudioSource");
                bgmGo.transform.SetParent(transform, false);
                bgmSource = bgmGo.AddComponent<AudioSource>();
                bgmSource.playOnAwake = false;
                bgmSource.loop = true;
                bgmSource.spatialBlend = 0f;
            }

            RebuildClipMap();
            masterVolume = GameSettings.MasterVolume;
            AudioListener.volume = masterVolume;
            UpdateBgmVolume();
        }

        void Start()
        {
            if (playBgmOnStart)
                StartBgm();
        }

        void OnEnable()
        {
            GameEvents.OnPlaySfx += PlaySfx;
            GameEvents.OnOrderCreated += HandleOrderCreated;
            GameEvents.OnOrderCompleted += HandleOrderCompleted;
            GameEvents.OnOrderFailed += HandleOrderFailed;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnTimeOfDayChanged += HandleTimeOfDayChanged;
        }

        void OnDisable()
        {
            GameEvents.OnPlaySfx -= PlaySfx;
            GameEvents.OnOrderCreated -= HandleOrderCreated;
            GameEvents.OnOrderCompleted -= HandleOrderCompleted;
            GameEvents.OnOrderFailed -= HandleOrderFailed;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnTimeOfDayChanged -= HandleTimeOfDayChanged;
        }

        void HandleGameStateChanged(GameState state)
        {
            bgmDuckMultiplier = (state == GameState.Paused || state == GameState.DayFailed) ? 0.45f : 1f;
            bool isFinalDay = GameManager.Instance != null && GameManager.Instance.CurrentDay >= GameManager.MaxChallengeDays;
            if (state == GameState.Open)
                SetBgmTension(isFinalDay);
            else
                SetBgmTension(false);
            UpdateBgmVolume();
        }

        void HandleTimeOfDayChanged(float t01, string _)
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Open) return;
            // Final hour (16:00-17:00, ~last 60s) or Day 5 raises BGM pitch to 1.05f for urgency
            bool isFinalHour = t01 >= (5f / 6f);
            bool isFinalDay = GameManager.Instance.CurrentDay >= GameManager.MaxChallengeDays;
            SetBgmTension(isFinalHour || isFinalDay);
        }

        void SetBgmTension(bool urgent)
        {
            if (isUrgentBgmPitch == urgent && bgmSource != null && Mathf.Approximately(bgmSource.pitch, urgent ? 1.05f : 1f))
                return;
            isUrgentBgmPitch = urgent;
            if (bgmSource != null)
                bgmSource.pitch = urgent ? 1.05f : 1.0f;
        }

        public void StartBgm()
        {
            if (chopSfxSource == null)
            {
                var chopGo = new GameObject("Chop_AudioSource");
                chopGo.transform.SetParent(transform, false);
                chopSfxSource = chopGo.AddComponent<AudioSource>();
                chopSfxSource.playOnAwake = false;
                chopSfxSource.spatialBlend = 0f;
            }

            if (bgmSource == null) return;
            AudioClip clipToPlay = bgmClip != null ? bgmClip : GetOrCreateProceduralBgm();
            if (clipToPlay == null) return;

            if (bgmSource.clip != clipToPlay)
                bgmSource.clip = clipToPlay;

            bgmSource.loop = true;
            UpdateBgmVolume();
            if (!bgmSource.isPlaying)
                bgmSource.Play();
        }

        void UpdateBgmVolume()
        {
            if (bgmSource != null)
                bgmSource.volume = bgmVolume * bgmDuckMultiplier;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var kv in proceduralCache)
            {
                if (kv.Value != null) Destroy(kv.Value);
            }
            proceduralCache.Clear();
        }

        void RebuildClipMap()
        {
            clipMap.Clear();
            if (clips == null) return;
            foreach (var entry in clips)
            {
                if (!string.IsNullOrEmpty(entry.id) && entry.clip != null)
                    clipMap[entry.id] = entry;
            }
        }

        void HandleOrderCreated(OrderEventData _) => PlaySfx("bell");
        void HandleOrderCompleted(OrderEventData _) => PlaySfx("happy");
        void HandleOrderFailed(OrderEventData _) => PlaySfx("angry");

        public void PlaySfx(string sfxId)
        {
            if (string.IsNullOrEmpty(sfxId) || sfxSource == null) return;

            bool isChop = string.Equals(sfxId, "chop", StringComparison.OrdinalIgnoreCase);
            AudioSource targetSource = isChop && chopSfxSource != null ? chopSfxSource : sfxSource;
            if (isChop)
                targetSource.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
            else
                sfxSource.pitch = 1f;

            if (clipMap.TryGetValue(sfxId, out var entry) && entry.clip != null)
            {
                float vol = entry.volume > 0f ? entry.volume : 1f;
                // AudioListener.volume already applies masterVolume; avoid quadratic double-attenuation
                targetSource.PlayOneShot(entry.clip, vol);
                return;
            }

            var fallback = GetOrCreateProceduralClip(sfxId);
            if (fallback != null)
                targetSource.PlayOneShot(fallback, 0.35f);
        }

        AudioClip GetOrCreateProceduralClip(string id)
        {
            string key = id.ToLowerInvariant();
            if (proceduralCache.TryGetValue(key, out var cached)) return cached;

            AudioClip clip = key switch
            {
                "cash"    => BuildTwoTone(880f, 1320f, 0.16f),
                "bell"    => BuildTone(1046f, 0.22f, decay: 6f),
                "happy"   => BuildTwoTone(587f, 880f, 0.22f),
                "angry"   => BuildTwoTone(220f, 155f, 0.28f),
                "error"   => BuildTone(180f, 0.14f, decay: 8f),
                "click"   => BuildTone(640f, 0.05f, decay: 18f),
                "chop"    => BuildTone(260f, 0.06f, decay: 20f),
                "trash"   => BuildTone(140f, 0.12f, decay: 10f),
                "open"    => BuildTwoTone(440f, 660f, 0.20f),
                "day_end" => BuildTwoTone(660f, 440f, 0.30f),
                "fail"    => BuildTwoTone(280f, 165f, 0.38f),
                "sauce"   => BuildTwoTone(480f, 720f, 0.14f),
                "pickup"  => BuildTone(560f, 0.06f, decay: 16f),
                "place"   => BuildTone(380f, 0.07f, decay: 16f),
                "save"    => BuildTwoTone(523.25f, 783.99f, 0.18f),
                _         => BuildTone(520f, 0.08f, decay: 12f),
            };

            proceduralCache[key] = clip;
            return clip;
        }

        static AudioClip GetOrCreateProceduralBgm()
        {
            if (cachedProceduralBgm != null) return cachedProceduralBgm;

            // Cozy 16-beat (8-second) cafe/food-truck loop at 120 BPM (Cmaj7 -> Am7 -> Fmaj7 -> G7)
            const int sampleRate = 22050;
            const float beatDur = 0.5f;
            const int totalBeats = 16;
            float totalDur = beatDur * totalBeats;
            int totalSamples = Mathf.RoundToInt(sampleRate * totalDur);
            float[] data = new float[totalSamples];

            float[] bassRoots = { 130.81f, 110.00f, 87.31f, 98.00f }; // C3, A2, F2, G2
            float[][] chordNotes =
            {
                new[] { 261.63f, 329.63f, 392.00f, 493.88f }, // Cmaj7
                new[] { 220.00f, 261.63f, 329.63f, 392.00f }, // Am7
                new[] { 174.61f, 220.00f, 261.63f, 329.63f }, // Fmaj7
                new[] { 196.00f, 246.94f, 293.66f, 349.23f }, // G7
            };
            float[] melody =
            {
                523.25f, 659.25f, 587.33f, 523.25f,
                440.00f, 523.25f, 659.25f, 587.33f,
                523.25f, 440.00f, 523.25f, 659.25f,
                587.33f, 493.88f, 392.00f, 493.88f
            };

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                int beatIdx = Mathf.Clamp(Mathf.FloorToInt(t / beatDur), 0, totalBeats - 1);
                int barIdx = beatIdx / 4;
                float beatT = t - beatIdx * beatDur;
                float barT = t - barIdx * (beatDur * 4f);

                // Warm bass pulse on beats 0 & 2 of each bar
                float bassEnv = Mathf.Exp(-3.2f * (barT % (beatDur * 2f)));
                float bass = Mathf.Sin(2f * Mathf.PI * bassRoots[barIdx] * t) * bassEnv * 0.22f;

                // Soft electric-piano chord pad
                float padEnv = Mathf.Sin(Mathf.Clamp01(barT / (beatDur * 4f)) * Mathf.PI) * 0.85f + 0.15f;
                float pad = 0f;
                var notes = chordNotes[barIdx];
                for (int n = 0; n < notes.Length; n++)
                    pad += Mathf.Sin(2f * Mathf.PI * notes[n] * t);
                pad = (pad / notes.Length) * padEnv * 0.16f;

                // Gentle marimba/kalimba melody pluck with smooth attack
                float attack = Mathf.Clamp01(beatT / 0.015f);
                float melEnv = attack * Mathf.Exp(-5.5f * beatT);
                float mel = (Mathf.Sin(2f * Mathf.PI * melody[beatIdx] * t) +
                             0.25f * Mathf.Sin(4f * Mathf.PI * melody[beatIdx] * t)) * melEnv * 0.18f;

                data[i] = Mathf.Clamp(bass + pad + mel, -0.75f, 0.75f);
            }

            // Crossfade seam edges (20ms) so the loop is completely click-free
            int fadeSamples = Mathf.Min(441, totalSamples / 10);
            for (int i = 0; i < fadeSamples; i++)
            {
                float k = (float)i / fadeSamples;
                data[i] *= k;
                data[totalSamples - 1 - i] *= k;
            }

            cachedProceduralBgm = AudioClip.Create("BGM_FoodTruckCozy", totalSamples, 1, sampleRate, false);
            cachedProceduralBgm.SetData(data, 0);
            return cachedProceduralBgm;
        }

        static AudioClip BuildTone(float freq, float duration, float decay)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-decay * t);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.5f;
            }
            var clip = AudioClip.Create($"SFX_{freq}", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildTwoTone(float freqA, float freqB, float duration)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            int half = samples / 2;
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float freq = i < half ? freqA : freqB;
                float localT = (float)(i < half ? i : i - half) / sampleRate;
                float env = Mathf.Exp(-8f * localT);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.5f;
            }
            var clip = AudioClip.Create($"SFX_{freqA}_{freqB}", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
