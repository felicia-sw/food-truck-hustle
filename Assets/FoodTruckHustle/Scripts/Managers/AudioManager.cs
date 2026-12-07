using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        [SerializeField] AudioClip[] bgmTracks;
        [SerializeField, Range(0f, 1f)] float masterVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] float bgmVolume = 0.28f;
        [SerializeField, Range(0f, 1f)] float musicVolumeScale = 0.7f;
        [SerializeField, Range(0f, 1f)] float sfxVolumeScale = 0.85f;
        [SerializeField] bool playBgmOnStart = true;
        [SerializeField] SfxEntry[] clips;

        // Royalty-free BGM tracks (freetouse.com):
        //   0: "At Ease" by Hazelwood — https://freetouse.com/music
        //   1: "Cloud" by Lukrembo    — https://freetouse.com/music
        public static readonly string[] BgmTrackNames =
        {
            "At Ease - Hazelwood",
            "Cloud - Lukrembo"
        };

        static readonly string[] BgmResourcePaths =
        {
            "BGM/AtEase_Hazelwood",
            "BGM/Cloud_Lukrembo"
        };

        public static int BgmTrackCount => BgmTrackNames.Length;
        public static string GetBgmTrackName(int index)
        {
            int i = Mathf.Clamp(index, 0, BgmTrackNames.Length - 1);
            return BgmTrackNames[i];
        }

        readonly Dictionary<string, SfxEntry> clipMap = new Dictionary<string, SfxEntry>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, AudioClip> proceduralCache = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> overlayBgmSuppressors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static readonly AudioClip[] cachedProceduralBgms = new AudioClip[4];
        static readonly AudioClip[] cachedResourceBgms = new AudioClip[2];
        int currentBgmTrackIndex;
        float bgmDuckMultiplier = 1f;
        float bgmFadeMultiplier = 1f;
        Coroutine bgmFadeRoutine;
        bool isUrgentBgmPitch;
        bool bgmPausedByOverlay;

        public int CurrentBgmTrackIndex => currentBgmTrackIndex;

        public float MusicVolume
        {
            get => musicVolumeScale;
            set
            {
                musicVolumeScale = Mathf.Clamp01(value);
                UpdateBgmVolume();
            }
        }

        public float SfxVolume
        {
            get => sfxVolumeScale;
            set => sfxVolumeScale = Mathf.Clamp01(value);
        }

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

        static bool sceneHookRegistered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            sceneHookRegistered = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void RegisterSceneHook()
        {
            if (sceneHookRegistered) return;
            sceneHookRegistered = true;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            EnsureOnMapSelect(SceneManager.GetActiveScene());
        }

        static void HandleSceneLoaded(Scene scene, LoadSceneMode _)
        {
            EnsureOnMapSelect(scene);
        }

        static void EnsureOnMapSelect(Scene scene)
        {
            if (!string.Equals(scene.name, "MapSelect", StringComparison.OrdinalIgnoreCase))
                return;

            if (Instance == null)
            {
                var go = new GameObject("AudioManager_Persistent");
                go.AddComponent<AudioManager>();
            }

            if (Instance != null)
            {
                Instance.bgmDuckMultiplier = 1f;
                Instance.SetBgmTension(false);
                Instance.StartBgm(fadeInSeconds: 1.4f);
            }
        }

        bool HasSiblingManagers() =>
            GetComponent<GameManager>() != null
            || GetComponent<EconomyManager>() != null
            || GetComponent<HygieneManager>() != null;

        void CopyConfigFrom(AudioManager other)
        {
            if (other == null) return;
            bgmClip = other.bgmClip;
            bgmTracks = other.bgmTracks;
            bgmVolume = other.bgmVolume;
            playBgmOnStart = other.playBgmOnStart;
            clips = other.clips;
            RebuildClipMap();
            UpdateBgmVolume();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if ((Instance.clips == null || Instance.clips.Length == 0) && clips != null && clips.Length > 0)
                    Instance.CopyConfigFrom(this);

                if (HasSiblingManagers())
                    Destroy(this);
                else
                    Destroy(gameObject);
                return;
            }

            if (HasSiblingManagers())
            {
                var host = new GameObject("AudioManager_Persistent");
                var persistent = host.AddComponent<AudioManager>();
                persistent.CopyConfigFrom(this);
                Destroy(this);
                return;
            }

            Instance = this;
            if (transform.parent != null)
                transform.SetParent(null, true);
            DontDestroyOnLoad(gameObject);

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
            musicVolumeScale = GameSettings.MusicVolume;
            sfxVolumeScale = GameSettings.SfxVolume;
            currentBgmTrackIndex = GameSettings.BgmTrackIndex;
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

        public void SetBgmTrack(int trackIndex)
        {
            int clamped = Mathf.Clamp(trackIndex, 0, BgmTrackCount - 1);
            currentBgmTrackIndex = clamped;
            if (bgmSource == null) return;

            AudioClip clipToPlay = ResolveBgmClip(clamped);
            if (clipToPlay == null) return;

            if (bgmSource.clip != clipToPlay)
            {
                bgmSource.clip = clipToPlay;
                bgmSource.time = 0f;
            }
            bgmSource.loop = true;
            UpdateBgmVolume();
            if (overlayBgmSuppressors.Count > 0)
                bgmPausedByOverlay = true;
            else if (!bgmSource.isPlaying)
                bgmSource.Play();
        }

        AudioClip ResolveBgmClip(int index)
        {
            int clamped = Mathf.Clamp(index, 0, BgmTrackCount - 1);
            if (bgmTracks != null && clamped < bgmTracks.Length && bgmTracks[clamped] != null)
                return bgmTracks[clamped];

            if (clamped < BgmResourcePaths.Length)
            {
                if (cachedResourceBgms[clamped] == null)
                    cachedResourceBgms[clamped] = Resources.Load<AudioClip>(BgmResourcePaths[clamped]);
                if (cachedResourceBgms[clamped] != null)
                    return cachedResourceBgms[clamped];
            }

            if (clamped == 0 && bgmClip != null)
                return bgmClip;
            return GetOrCreateProceduralBgm(clamped);
        }

        public void StartBgm(float fadeInSeconds = 0f)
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
            AudioClip clipToPlay = ResolveBgmClip(currentBgmTrackIndex);
            if (clipToPlay == null) return;

            if (bgmSource.clip != clipToPlay)
                bgmSource.clip = clipToPlay;

            bgmSource.loop = true;
            if (overlayBgmSuppressors.Count > 0)
            {
                bgmPausedByOverlay = true;
                UpdateBgmVolume();
                return;
            }

            if (fadeInSeconds > 0.01f)
            {
                bgmFadeMultiplier = 0f;
                UpdateBgmVolume();
                if (!bgmSource.isPlaying) bgmSource.Play();
                BeginBgmFade(0f, 1f, fadeInSeconds);
            }
            else
            {
                bgmFadeMultiplier = 1f;
                UpdateBgmVolume();
                if (!bgmSource.isPlaying) bgmSource.Play();
            }
        }

        public void SetOverlayBgmSuppressed(string key, bool suppressed, float fadeInSeconds = 1.2f)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (suppressed)
                overlayBgmSuppressors.Add(key);
            else
                overlayBgmSuppressors.Remove(key);

            bool shouldPause = overlayBgmSuppressors.Count > 0;
            if (bgmSource != null)
            {
                if (shouldPause && !bgmPausedByOverlay)
                {
                    bgmPausedByOverlay = true;
                    if (bgmFadeRoutine != null) { StopCoroutine(bgmFadeRoutine); bgmFadeRoutine = null; }
                    if (bgmSource.isPlaying)
                        bgmSource.Pause();
                }
                else if (!shouldPause && bgmPausedByOverlay)
                {
                    bgmPausedByOverlay = false;
                    bgmFadeMultiplier = fadeInSeconds > 0.01f ? 0f : 1f;
                    UpdateBgmVolume();
                    bgmSource.UnPause();
                    if (playBgmOnStart && bgmSource.clip != null && !bgmSource.isPlaying)
                        bgmSource.Play();
                    if (fadeInSeconds > 0.01f)
                        BeginBgmFade(0f, 1f, fadeInSeconds);
                    return;
                }
            }
            UpdateBgmVolume();
        }

        void BeginBgmFade(float from, float to, float duration)
        {
            if (bgmFadeRoutine != null) StopCoroutine(bgmFadeRoutine);
            bgmFadeRoutine = StartCoroutine(BgmFadeRoutine(from, to, duration));
        }

        System.Collections.IEnumerator BgmFadeRoutine(float from, float to, float duration)
        {
            float t = 0f;
            bgmFadeMultiplier = from;
            UpdateBgmVolume();
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                bgmFadeMultiplier = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration)));
                UpdateBgmVolume();
                yield return null;
            }
            bgmFadeMultiplier = to;
            UpdateBgmVolume();
            bgmFadeRoutine = null;
        }

        void UpdateBgmVolume()
        {
            if (bgmSource != null)
            {
                float overlayScale = overlayBgmSuppressors.Count > 0 ? 0f : 1f;
                bgmSource.volume = bgmVolume * musicVolumeScale * bgmDuckMultiplier * bgmFadeMultiplier * overlayScale;
            }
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
                float vol = (entry.volume > 0f ? entry.volume : 1f) * sfxVolumeScale;
                // AudioListener.volume already applies masterVolume; avoid quadratic double-attenuation
                targetSource.PlayOneShot(entry.clip, vol);
                return;
            }

            var fallback = GetOrCreateProceduralClip(sfxId);
            if (fallback != null)
                targetSource.PlayOneShot(fallback, 0.35f * sfxVolumeScale);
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
                "unpack"  => BuildNoiseBurst("unpack", 0.22f, decay: 8f, toneFreq: 190f, toneMix: 0.28f),
                "fry" or "sizzle" => BuildNoiseBurst("fry", 0.30f, decay: 5f, toneFreq: 0f, toneMix: 0f),
                "wash" or "water" or "sink" => BuildNoiseBurst("wash", 0.26f, decay: 6f, toneFreq: 320f, toneMix: 0.15f),
                "pack" or "seal" => BuildTwoTone(340f, 510f, 0.14f),
                "fridge" or "door" => BuildTwoTone(210f, 150f, 0.12f),
                "stove" or "ignite" => BuildNoiseBurst("stove", 0.14f, decay: 14f, toneFreq: 260f, toneMix: 0.30f),
                "burn"    => BuildNoiseBurst("burn", 0.24f, decay: 7f, toneFreq: 135f, toneMix: 0.45f),
                "streak"  => BuildTwoTone(784f, 1175f, 0.24f),
                _         => BuildTone(520f, 0.08f, decay: 12f),
            };

            proceduralCache[key] = clip;
            return clip;
        }

        static AudioClip GetOrCreateProceduralBgm(int trackIndex)
        {
            int idx = Mathf.Clamp(trackIndex, 0, cachedProceduralBgms.Length - 1);
            if (cachedProceduralBgms[idx] != null) return cachedProceduralBgms[idx];

            AudioClip clip = idx switch
            {
                1 => BuildSeoulStreetRushBgm(),
                2 => BuildNightMarketLoFiBgm(),
                3 => BuildNusantaraGrooveBgm(),
                _ => BuildCozyKitchenBgm(),
            };
            cachedProceduralBgms[idx] = clip;
            return clip;
        }

        static AudioClip BuildCozyKitchenBgm()
        {
            // Track 0: Cozy 16-beat (8-second) cafe/food-truck loop at 120 BPM (Cmaj7 -> Am7 -> Fmaj7 -> G7)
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

            var clip = AudioClip.Create("BGM_FoodTruckCozy", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildSeoulStreetRushBgm()
        {
            // Track 1: Upbeat 128 BPM K-Pop / Street Rush synth groove in G Major (G -> Em -> C -> D)
            const int sampleRate = 22050;
            const float beatDur = 0.46875f; // 128 BPM
            const int totalBeats = 16;
            int totalSamples = Mathf.RoundToInt(sampleRate * beatDur * totalBeats);
            float[] data = new float[totalSamples];

            float[] bassRoots = { 98.00f, 82.41f, 130.81f, 146.83f }; // G2, E2, C3, D3
            float[] lead =
            {
                392.00f, 440.00f, 493.88f, 587.33f,
                659.25f, 587.33f, 493.88f, 440.00f,
                523.25f, 587.33f, 659.25f, 783.99f,
                739.99f, 659.25f, 587.33f, 493.88f
            };
            float[][] chords =
            {
                new[] { 196.00f, 246.94f, 293.66f },
                new[] { 164.81f, 196.00f, 246.94f },
                new[] { 261.63f, 329.63f, 392.00f },
                new[] { 293.66f, 369.99f, 440.00f },
            };

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                int beatIdx = Mathf.Clamp(Mathf.FloorToInt(t / beatDur), 0, totalBeats - 1);
                int barIdx = beatIdx / 4;
                float beatT = t - beatIdx * beatDur;
                float eighthT = beatT % (beatDur * 0.5f);

                // Punchy octave bass on 8th notes
                float bassFreq = (beatT < beatDur * 0.5f) ? bassRoots[barIdx] : bassRoots[barIdx] * 2f;
                float bassEnv = Mathf.Exp(-7.5f * eighthT);
                float bass = Mathf.Sin(2f * Mathf.PI * bassFreq * t) * bassEnv * 0.24f;

                // Bright staccato synth chord stab on off-beats
                float stabEnv = Mathf.Exp(-9.0f * beatT);
                float chord = 0f;
                var cn = chords[barIdx];
                for (int n = 0; n < cn.Length; n++)
                    chord += Mathf.Sin(2f * Mathf.PI * cn[n] * t);
                chord = (chord / cn.Length) * stabEnv * 0.14f;

                // Bright square-ish pop lead
                float melEnv = Mathf.Clamp01(beatT / 0.01f) * Mathf.Exp(-4.2f * beatT);
                float f = lead[beatIdx];
                float mel = (Mathf.Sin(2f * Mathf.PI * f * t)
                    + 0.30f * Mathf.Sin(6f * Mathf.PI * f * t)
                    + 0.12f * Mathf.Sin(10f * Mathf.PI * f * t)) * melEnv * 0.16f;

                // Soft hi-hat tick via high-frequency metallic sum
                float hatEnv = Mathf.Exp(-45f * eighthT);
                float hat = (Mathf.Sin(2f * Mathf.PI * 5320f * t) + Mathf.Sin(2f * Mathf.PI * 7190f * t)) * hatEnv * 0.03f;

                data[i] = Mathf.Clamp(bass + chord + mel + hat, -0.75f, 0.75f);
            }

            ApplyLoopCrossfade(data);
            var clip = AudioClip.Create("BGM_SeoulStreetRush", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildNightMarketLoFiBgm()
        {
            // Track 2: Chill 84 BPM Night Market Lo-Fi in D minor 7 (Dm7 -> Gm7 -> C9 -> Fmaj7)
            const int sampleRate = 22050;
            const float beatDur = 0.71428f; // 84 BPM
            const int totalBeats = 16;
            int totalSamples = Mathf.RoundToInt(sampleRate * beatDur * totalBeats);
            float[] data = new float[totalSamples];

            float[] bassRoots = { 73.42f, 98.00f, 65.41f, 87.31f }; // D2, G2, C2, F2
            float[][] chords =
            {
                new[] { 293.66f, 349.23f, 440.00f, 523.25f }, // Dm7
                new[] { 196.00f, 233.08f, 293.66f, 349.23f }, // Gm7
                new[] { 261.63f, 329.63f, 392.00f, 466.16f }, // C7
                new[] { 174.61f, 220.00f, 261.63f, 329.63f }, // Fmaj7
            };
            float[] melody =
            {
                587.33f, 523.25f, 440.00f, 523.25f,
                466.16f, 440.00f, 349.23f, 392.00f,
                440.00f, 523.25f, 466.16f, 392.00f,
                349.23f, 440.00f, 523.25f, 440.00f
            };

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                int beatIdx = Mathf.Clamp(Mathf.FloorToInt(t / beatDur), 0, totalBeats - 1);
                int barIdx = beatIdx / 4;
                float beatT = t - beatIdx * beatDur;
                float barT = t - barIdx * (beatDur * 4f);

                // Warm sub bass
                float bassEnv = Mathf.Exp(-2.0f * (barT % (beatDur * 2f)));
                float bass = Mathf.Sin(2f * Mathf.PI * bassRoots[barIdx] * t) * bassEnv * 0.26f;

                // Gentle Rhodes electric piano with subtle tremolo
                float trem = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 3.8f * t);
                float padEnv = Mathf.Exp(-0.85f * barT) * 0.75f + 0.25f;
                float pad = 0f;
                var cn = chords[barIdx];
                for (int n = 0; n < cn.Length; n++)
                    pad += Mathf.Sin(2f * Mathf.PI * cn[n] * t) + 0.15f * Mathf.Sin(4f * Mathf.PI * cn[n] * t);
                pad = (pad / cn.Length) * padEnv * trem * 0.17f;

                // Mellow bell-like lo-fi melody on every other beat
                float mel = 0f;
                if (beatIdx % 2 == 0)
                {
                    float melEnv = Mathf.Clamp01(beatT / 0.025f) * Mathf.Exp(-3.0f * beatT);
                    mel = Mathf.Sin(2f * Mathf.PI * melody[beatIdx] * t) * melEnv * 0.16f;
                }

                data[i] = Mathf.Clamp(bass + pad + mel, -0.75f, 0.75f);
            }

            ApplyLoopCrossfade(data);
            var clip = AudioClip.Create("BGM_NightMarketLoFi", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildNusantaraGrooveBgm()
        {
            // Track 3: Bright Indonesian Nusantara Street Groove (Slendro-inspired pentatonic 112 BPM)
            const int sampleRate = 22050;
            const float beatDur = 0.53571f; // 112 BPM
            const int totalBeats = 16;
            int totalSamples = Mathf.RoundToInt(sampleRate * beatDur * totalBeats);
            float[] data = new float[totalSamples];

            // Pentatonic scale (C, D, E, G, A) for warm Javanese/Nusantara street-food vibe
            float[] gongRoots = { 130.81f, 146.83f, 164.81f, 196.00f }; // C3, D3, E3, G3
            float[] saronA =
            {
                523.25f, 587.33f, 659.25f, 783.99f,
                880.00f, 783.99f, 659.25f, 587.33f,
                523.25f, 659.25f, 783.99f, 659.25f,
                587.33f, 659.25f, 523.25f, 392.00f
            };
            float[] saronB =
            {
                261.63f, 392.00f, 329.63f, 440.00f,
                392.00f, 523.25f, 440.00f, 392.00f,
                329.63f, 392.00f, 440.00f, 523.25f,
                392.00f, 329.63f, 293.66f, 261.63f
            };

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                int beatIdx = Mathf.Clamp(Mathf.FloorToInt(t / beatDur), 0, totalBeats - 1);
                int barIdx = beatIdx / 4;
                float beatT = t - beatIdx * beatDur;
                float halfBeatT = beatT % (beatDur * 0.5f);
                float barT = t - barIdx * (beatDur * 4f);

                // Resonant low gong pulse on bar downbeat
                float gongEnv = Mathf.Exp(-1.6f * barT);
                float gong = (Mathf.Sin(2f * Mathf.PI * gongRoots[barIdx] * t)
                    + 0.35f * Mathf.Sin(2f * Mathf.PI * gongRoots[barIdx] * 1.5f * t)) * gongEnv * 0.22f;

                // Interlocking metallic saron/gamelan shimmer (fundamental + inharmonic overtone)
                float melEnv = Mathf.Clamp01(beatT / 0.008f) * Mathf.Exp(-4.8f * beatT);
                float f1 = saronA[beatIdx];
                float chime1 = (Mathf.Sin(2f * Mathf.PI * f1 * t)
                    + 0.28f * Mathf.Sin(2f * Mathf.PI * (f1 * 2.02f) * t)) * melEnv * 0.16f;

                // Counter-pattern on half-beats
                float mel2Env = Mathf.Clamp01(halfBeatT / 0.008f) * Mathf.Exp(-6.5f * halfBeatT);
                float f2 = saronB[beatIdx];
                float chime2 = Mathf.Sin(2f * Mathf.PI * f2 * t) * mel2Env * 0.14f;

                data[i] = Mathf.Clamp(gong + chime1 + chime2, -0.75f, 0.75f);
            }

            ApplyLoopCrossfade(data);
            var clip = AudioClip.Create("BGM_NusantaraGroove", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void ApplyLoopCrossfade(float[] data)
        {
            int fadeSamples = Mathf.Min(441, data.Length / 10);
            for (int i = 0; i < fadeSamples; i++)
            {
                float k = (float)i / fadeSamples;
                data[i] *= k;
                data[data.Length - 1 - i] *= k;
            }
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

        static AudioClip BuildNoiseBurst(string label, float duration, float decay, float toneFreq, float toneMix)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            var rng = new System.Random(label != null ? label.GetHashCode() : 1337);
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float attack = Mathf.Clamp01(t / 0.012f);
                float env = attack * Mathf.Exp(-decay * t);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Mild one-pole smoothing for crisp tape/sizzle/water texture without harsh aliasing
                float noise = Mathf.Lerp(prev, white, 0.45f);
                prev = noise;
                float tone = toneFreq > 0f ? Mathf.Sin(2f * Mathf.PI * toneFreq * t) : 0f;
                data[i] = Mathf.Clamp((noise * (1f - toneMix) + tone * toneMix) * env * 0.48f, -0.75f, 0.75f);
            }
            var clip = AudioClip.Create($"SFX_{label}", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
