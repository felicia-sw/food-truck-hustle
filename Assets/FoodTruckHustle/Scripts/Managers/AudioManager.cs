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
        [SerializeField, Range(0f, 1f)] float masterVolume = 0.8f;
        [SerializeField] SfxEntry[] clips;

        readonly Dictionary<string, SfxEntry> clipMap = new Dictionary<string, SfxEntry>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, AudioClip> proceduralCache = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);

        public float MasterVolume
        {
            get => masterVolume;
            set
            {
                masterVolume = Mathf.Clamp01(value);
                AudioListener.volume = masterVolume;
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

            RebuildClipMap();
            AudioListener.volume = masterVolume;
        }

        void OnEnable()
        {
            GameEvents.OnPlaySfx += PlaySfx;
            GameEvents.OnOrderCreated += HandleOrderCreated;
            GameEvents.OnOrderCompleted += HandleOrderCompleted;
            GameEvents.OnOrderFailed += HandleOrderFailed;
        }

        void OnDisable()
        {
            GameEvents.OnPlaySfx -= PlaySfx;
            GameEvents.OnOrderCreated -= HandleOrderCreated;
            GameEvents.OnOrderCompleted -= HandleOrderCompleted;
            GameEvents.OnOrderFailed -= HandleOrderFailed;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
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

            if (clipMap.TryGetValue(sfxId, out var entry) && entry.clip != null)
            {
                float vol = entry.volume > 0f ? entry.volume : 1f;
                sfxSource.PlayOneShot(entry.clip, vol * masterVolume);
                return;
            }

            var fallback = GetOrCreateProceduralClip(sfxId);
            if (fallback != null)
                sfxSource.PlayOneShot(fallback, 0.35f * masterVolume);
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
                _         => BuildTone(520f, 0.08f, decay: 12f),
            };

            proceduralCache[key] = clip;
            return clip;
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
