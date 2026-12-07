using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace FoodTruckHustle
{
    /// <summary>
    /// Full-screen widescreen cinematic prologue played when starting a New Game from MainMenuUI.
    /// Plays 5 3D cutscene MP4s from StreamingAssets/Cutscenes/ with cinema letterbox bars,
    /// subtle camera push-in, smooth film transitions, movie-style subtitles, an original
    /// procedural cinematic music score, and bespoke scene sound effects.
    /// </summary>
    public class StoryIntroOverlayUI : MonoBehaviour
    {
        enum SceneCue
        {
            LateNightCraving,
            AhaSpark,
            MamaKeysChallenge,
            ShutterAwaken,
            JavaRoadTrip
        }

        struct IntroSlide
        {
            public string body;
            public SceneCue cue;
            public float autoHoldSeconds;
            public string videoFileName;
            public bool loopVideo;

            public IntroSlide(
                string body,
                SceneCue cue,
                float autoHoldSeconds,
                string videoFileName,
                bool loopVideo = false)
            {
                this.body = body;
                this.cue = cue;
                this.autoHoldSeconds = autoHoldSeconds;
                this.videoFileName = videoFileName;
                this.loopVideo = loopVideo;
            }
        }

        static readonly IntroSlide[] Slides =
        {
            new IntroSlide(
                "Althaf saking sukanya makan <b>Korean Fried Chicken</b> hampir tiap hari…\nsampai suatu malam…",
                SceneCue.LateNightCraving,
                5.5f,
                "beat1_eating_kfc.mp4",
                loopVideo: false),
            new IntroSlide(
                "<b>AHA!</b> Ketemu resep ayam goreng Korea paling gacor se-Pulau Jawa!",
                SceneCue.AhaSpark,
                5.5f,
                "beat2_aha_idea.mp4",
                loopVideo: false),
            new IntroSlide(
                "Mama: <i>\"Nih modal <b>Rp600.000</b> dan kunci truk lama. Buktikan dalam <b>5 hari</b> saldo tembus <b>Rp1.500.000</b>, kalau gagal truknya Mama jual!\"</i>",
                SceneCue.MamaKeysChallenge,
                8.5f,
                "beat3_mama_key.mp4",
                loopVideo: false),
            new IntroSlide(
                "Shutter truk tua perlahan naik. Dapur siap nyala, waktunya mulai merintis!",
                SceneCue.ShutterAwaken,
                3.4f,
                "beat4_shutter_open.mp4",
                loopVideo: false),
            new IntroSlide(
                "Karena gampang bosan di satu tempat, Althaf keliling 4 kota Pulau Jawa buat tes ombak.\nWaktunya jadi <b>Jutawan Ayam Korea</b>!",
                SceneCue.JavaRoadTrip,
                4.8f,
                "beat5_java_map_tour.mp4",
                loopVideo: true)
        };

        static StoryIntroOverlayUI active;
        public static bool IsPlaying => active != null && active.gameObject.activeInHierarchy;
        public static StoryIntroOverlayUI ActiveInstance => active;

        public bool IsVideoPlaying => videoPlayer != null && videoPlayer.isPlaying;
        public int CurrentSlideIndex { get; private set; }
        public string CurrentVideoUrl => videoPlayer != null ? videoPlayer.url : string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active = null;

        CanvasGroup rootGroup;
        CanvasGroup videoGroup;
        CanvasGroup textGroup;
        GameObject videoFrame;
        RectTransform videoDisplayRt;
        RawImage videoDisplay;
        VideoPlayer videoPlayer;
        RenderTexture videoRT;
        Text bodyText;
        Text hintText;
        Button skipButton;

        // Cinematic audio
        AudioSource musicSource;
        AudioSource sfxSource;
        AudioClip cinematicScoreClip;
        AudioClip[] sceneSfxClips;
        Coroutine musicFadeRoutine;
        Coroutine kenBurnsRoutine;

        Action onCompleted;
        bool advanceRequested;
        bool skipRequested;
        bool finishing;

        public static void Play(Action onComplete)
        {
            if (IsPlaying) return;

            if (active == null)
                active = BuildOverlay();

            active.onCompleted = onComplete;
            active.advanceRequested = false;
            active.skipRequested = false;
            active.finishing = false;
            active.CurrentSlideIndex = 0;
            AudioManager.Instance?.SetOverlayBgmSuppressed("StoryIntroOverlay", true);
            active.gameObject.SetActive(true);
            active.transform.SetAsLastSibling();
            active.StopAllCoroutines();
            active.StartCoroutine(active.PlaySequenceRoutine());
        }

        public void RequestAdvance() => advanceRequested = true;
        public void RequestSkip() => skipRequested = true;

        void Update()
        {
            if (finishing) return;

            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                skipRequested = true;
                return;
            }

            bool clickAdvance =
                (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) ||
                (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !IsPointerOverSkipButton());

            if (clickAdvance)
                advanceRequested = true;
        }

        void OnDisable()
        {
            if (videoPlayer != null && videoPlayer.isPlaying)
                videoPlayer.Stop();
            StopCinematicAudioImmediate();
            AudioManager.Instance?.SetOverlayBgmSuppressed("StoryIntroOverlay", false);
        }

        void OnDestroy()
        {
            StopCinematicAudioImmediate();
            AudioManager.Instance?.SetOverlayBgmSuppressed("StoryIntroOverlay", false);
            if (active == this) active = null;
            if (videoPlayer != null)
            {
                videoPlayer.Stop();
                videoPlayer.targetTexture = null;
            }
            if (videoRT != null)
            {
                videoRT.Release();
                Destroy(videoRT);
                videoRT = null;
            }
            if (cinematicScoreClip != null) Destroy(cinematicScoreClip);
            if (sceneSfxClips != null)
            {
                for (int i = 0; i < sceneSfxClips.Length; i++)
                    if (sceneSfxClips[i] != null) Destroy(sceneSfxClips[i]);
            }
        }

        void EnsureAudioReady()
        {
            if (cinematicScoreClip == null)
                cinematicScoreClip = BuildCinematicScoreClip();

            if (sceneSfxClips == null)
            {
                sceneSfxClips = new AudioClip[5];
                sceneSfxClips[(int)SceneCue.LateNightCraving] = BuildNightAmbienceSwellClip();
                sceneSfxClips[(int)SceneCue.AhaSpark] = BuildAhaSparkleClip();
                sceneSfxClips[(int)SceneCue.MamaKeysChallenge] = BuildKeysAndDramaChordClip();
                sceneSfxClips[(int)SceneCue.ShutterAwaken] = BuildShutterAndSizzleClip();
                sceneSfxClips[(int)SceneCue.JavaRoadTrip] = BuildRoadTripRiseClip();
            }
        }

        void StartCinematicScore()
        {
            EnsureAudioReady();
            if (musicSource == null || cinematicScoreClip == null) return;
            musicSource.clip = cinematicScoreClip;
            musicSource.loop = true;
            musicSource.volume = 0f;
            musicSource.Play();

            float targetVol = Mathf.Clamp01(GameSettings.MusicVolume * 0.62f);
            if (musicFadeRoutine != null) StopCoroutine(musicFadeRoutine);
            musicFadeRoutine = StartCoroutine(FadeAudioVolume(musicSource, 0f, targetVol, 1.35f));
        }

        void PlaySceneCueSfx(SceneCue cue)
        {
            EnsureAudioReady();
            if (sfxSource == null || sceneSfxClips == null) return;
            int idx = (int)cue;
            if (idx < 0 || idx >= sceneSfxClips.Length || sceneSfxClips[idx] == null) return;
            float vol = Mathf.Clamp01(GameSettings.SfxVolume * 0.72f);
            sfxSource.PlayOneShot(sceneSfxClips[idx], vol);
        }

        void StopCinematicAudioImmediate()
        {
            if (musicFadeRoutine != null) { StopCoroutine(musicFadeRoutine); musicFadeRoutine = null; }
            if (musicSource != null && musicSource.isPlaying) musicSource.Stop();
            if (sfxSource != null && sfxSource.isPlaying) sfxSource.Stop();
        }

        bool IsPointerOverSkipButton()
        {
            if (skipButton == null || EventSystem.current == null) return false;
            var selected = EventSystem.current.currentSelectedGameObject;
            return selected == skipButton.gameObject && Mouse.current != null &&
                   RectTransformUtility.RectangleContainsScreenPoint(
                       skipButton.GetComponent<RectTransform>(),
                       Mouse.current.position.ReadValue());
        }

        IEnumerator PlaySequenceRoutine()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // 1. Smooth cinema fade to black & warm score swell
            textGroup.alpha = 0f;
            if (videoGroup != null) videoGroup.alpha = 0f;
            StartCinematicScore();
            yield return FadeGroup(rootGroup, 0f, 1f, 0.55f);
            yield return WaitUnscaledInterruptible(0.25f);

            // 2. Play each cinematic shot with subtle push-in, bespoke SFX, and clean movie subtitles
            for (int i = 0; i < Slides.Length && !skipRequested; i++)
            {
                CurrentSlideIndex = i;
                var slide = Slides[i];
                bodyText.text = slide.body;
                hintText.text = string.Empty;
                advanceRequested = false;

                if (videoDisplayRt != null)
                    videoDisplayRt.localScale = Vector3.one;

                yield return PrepareAndPlayVideo(slide.videoFileName, slide.loopVideo);
                if (skipRequested) break;

                PlaySceneCueSfx(slide.cue);

                // Start slow cinema push-in (Ken Burns) over the shot
                if (kenBurnsRoutine != null) StopCoroutine(kenBurnsRoutine);
                kenBurnsRoutine = StartCoroutine(KenBurnsPushRoutine(Mathf.Max(slide.autoHoldSeconds + 1.5f, 5f)));

                // Fade video in first, then gently fade in movie subtitle for filmic pacing
                yield return FadeGroup(videoGroup, 0f, 1f, 0.48f);
                if (skipRequested) break;

                yield return FadeGroup(textGroup, 0f, 1f, 0.42f);
                if (skipRequested) break;

                hintText.text = i == Slides.Length - 1
                    ? "Klik / Spasi untuk Mulai"
                    : "Klik / Spasi";

                // Hold for dramatic pacing, auto-advancing once hold time & non-looping clip finish
                advanceRequested = false;
                float elapsed = 0f;
                float maxWait = Mathf.Max(slide.autoHoldSeconds, 12f);
                while (!advanceRequested && !skipRequested && elapsed < maxWait)
                {
                    bool videoDone = slide.loopVideo || videoPlayer == null || !videoPlayer.isPlaying;
                    if (elapsed >= slide.autoHoldSeconds && videoDone)
                        break;
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (i < Slides.Length - 1 && !skipRequested)
                {
                    yield return FadeGroups(videoGroup, textGroup, 1f, 0f, 0.38f);
                    yield return WaitUnscaledInterruptible(0.14f);
                }
            }

            finishing = true;
            skipRequested = false; // allow final fade-to-black to animate smoothly even when skipped
            GameManager.HasSeenPrologue = true;

            if (musicSource != null && musicSource.isPlaying)
            {
                if (musicFadeRoutine != null) StopCoroutine(musicFadeRoutine);
                musicFadeRoutine = StartCoroutine(FadeAudioVolume(musicSource, musicSource.volume, 0f, 0.55f));
            }

            // Fade visuals & subtitles cleanly to pure black (keep BlackBackdrop at alpha 1 so Title Screen never flashes!)
            yield return FadeGroups(videoGroup, textGroup, textGroup.alpha, 0f, 0.45f);
            if (hintText != null) hintText.text = string.Empty;
            if (skipButton != null) skipButton.gameObject.SetActive(false);
            yield return WaitUnscaledUninterruptible(0.20f);

            if (kenBurnsRoutine != null) { StopCoroutine(kenBurnsRoutine); kenBurnsRoutine = null; }
            if (videoPlayer != null && videoPlayer.isPlaying)
                videoPlayer.Stop();
            StopCinematicAudioImmediate();

            // Persist this pure-black curtain across the scene transition into MapSelect, then smoothly fade from black
            bool willLoadMapSelect = UnityEngine.Application.CanStreamedLevelBeLoaded("MapSelect");
            var cb = onCompleted;
            onCompleted = null;

            if (willLoadMapSelect)
            {
                DontDestroyOnLoad(gameObject);
                bool nextSceneLoaded = false;
                UnityEngine.Events.UnityAction<UnityEngine.SceneManagement.Scene, UnityEngine.SceneManagement.LoadSceneMode> onLoaded =
                    (_, __) => nextSceneLoaded = true;
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += onLoaded;

                cb?.Invoke();

                float wait = 0f;
                while (!nextSceneLoaded && wait < 3.0f)
                {
                    wait += Time.unscaledDeltaTime;
                    yield return null;
                }
                UnityEngine.SceneManagement.SceneManager.sceneLoaded -= onLoaded;

                // Release BGM suppression with a smooth 1.4s fade-in now that MapSelect is live
                AudioManager.Instance?.SetOverlayBgmSuppressed("StoryIntroOverlay", false, fadeInSeconds: 1.4f);

                // Smooth fade-from-black into MapSelect
                yield return FadeGroupUninterruptible(rootGroup, 1f, 0f, 0.55f);
                Destroy(gameObject);
            }
            else
            {
                cb?.Invoke();
                AudioManager.Instance?.SetOverlayBgmSuppressed("StoryIntroOverlay", false, fadeInSeconds: 1.4f);
                yield return FadeGroupUninterruptible(rootGroup, 1f, 0f, 0.45f);
                if (skipButton != null) skipButton.gameObject.SetActive(true);
                gameObject.SetActive(false);
            }
        }

        IEnumerator KenBurnsPushRoutine(float duration)
        {
            if (videoDisplayRt == null) yield break;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / duration);
                float eased = p * p * (3f - 2f * p);
                float s = Mathf.Lerp(1.0f, 1.045f, eased);
                videoDisplayRt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
        }

        IEnumerator PrepareAndPlayVideo(string fileName, bool loop)
        {
            if (videoPlayer == null || videoFrame == null) yield break;

            if (videoPlayer.isPlaying)
                videoPlayer.Stop();

            ClearRenderTexture();

            string path = string.IsNullOrEmpty(fileName)
                ? string.Empty
                : Path.Combine(Application.streamingAssetsPath, "Cutscenes", fileName);

            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                videoFrame.SetActive(false);
                yield break;
            }

            videoFrame.SetActive(true);
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = path;
            videoPlayer.isLooping = loop;
            videoPlayer.Prepare();

            float wait = 0f;
            while (!videoPlayer.isPrepared && wait < 2.0f && !skipRequested)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }

            if (skipRequested) yield break;

            if (videoPlayer.isPrepared)
            {
                videoPlayer.Play();
            }
            else
            {
                Debug.LogWarning($"[StoryIntroOverlayUI] Video prepare timed out: {fileName}");
                videoFrame.SetActive(false);
            }
        }

        void ClearRenderTexture()
        {
            if (videoRT == null) return;
            var prev = RenderTexture.active;
            RenderTexture.active = videoRT;
            GL.Clear(true, true, Color.black);
            RenderTexture.active = prev;
        }

        IEnumerator FadeGroup(CanvasGroup group, float from, float to, float duration)
        {
            if (group == null) yield break;
            float t = 0f;
            group.alpha = from;
            while (t < duration && !skipRequested)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration)));
                yield return null;
            }
            group.alpha = to;
        }

        IEnumerator FadeGroupUninterruptible(CanvasGroup group, float from, float to, float duration)
        {
            if (group == null) yield break;
            float t = 0f;
            group.alpha = from;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration)));
                yield return null;
            }
            group.alpha = to;
        }

        IEnumerator FadeGroups(CanvasGroup gA, CanvasGroup gB, float from, float to, float duration)
        {
            float t = 0f;
            if (gA != null) gA.alpha = from;
            if (gB != null) gB.alpha = from;
            while (t < duration && !skipRequested)
            {
                t += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration)));
                if (gA != null) gA.alpha = a;
                if (gB != null) gB.alpha = a;
                yield return null;
            }
            if (gA != null) gA.alpha = to;
            if (gB != null) gB.alpha = to;
        }

        IEnumerator FadeAudioVolume(AudioSource src, float from, float to, float duration)
        {
            if (src == null) yield break;
            float t = 0f;
            src.volume = from;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                src.volume = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                yield return null;
            }
            src.volume = to;
        }

        IEnumerator WaitUnscaledInterruptible(float seconds)
        {
            float t = 0f;
            while (t < seconds && !advanceRequested && !skipRequested)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        IEnumerator WaitUnscaledUninterruptible(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // =========================================================================
        // Procedural Cinematic Score & Emotional Scene SFX
        // =========================================================================

        /// <summary>
        /// Warm, emotional 16-second cinema score loop (Am9 -> Fmaj7 -> Cmaj9 -> Gsus4/G):
        /// lush warm string pad + soft felt piano arpeggio + gentle deep sub-bass.
        /// </summary>
        static AudioClip BuildCinematicScoreClip()
        {
            const int sr = 24000;
            const float barDur = 4.0f; // slow 60 BPM cinema feel
            const int bars = 4;
            int totalSamples = Mathf.RoundToInt(sr * barDur * bars);
            float[] data = new float[totalSamples];

            // Warm emotional chord progression (Hz): Am9, Fmaj7, Cmaj9, Gadd9
            float[][] pads =
            {
                new[] { 220.00f, 261.63f, 329.63f, 392.00f, 493.88f }, // Am9
                new[] { 174.61f, 220.00f, 261.63f, 329.63f, 392.00f }, // Fmaj9
                new[] { 196.00f, 261.63f, 329.63f, 392.00f, 587.33f }, // Cmaj9/G
                new[] { 196.00f, 246.94f, 293.66f, 392.00f, 440.00f }, // Gadd9
            };
            float[] bass = { 110.00f, 87.31f, 130.81f, 98.00f }; // A2, F2, C3, G2

            // Gentle felt-piano arpeggio notes (8 notes per bar = 32 notes)
            float[] arp =
            {
                440.00f, 523.25f, 659.25f, 493.88f, 523.25f, 659.25f, 783.99f, 659.25f,
                349.23f, 440.00f, 523.25f, 659.25f, 523.25f, 659.25f, 783.99f, 659.25f,
                523.25f, 659.25f, 783.99f, 587.33f, 659.25f, 783.99f, 987.77f, 783.99f,
                392.00f, 493.88f, 587.33f, 659.25f, 587.33f, 493.88f, 440.00f, 392.00f
            };

            const float noteDur = 0.5f;
            float lpState = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sr;
                int bar = Mathf.Clamp((int)(t / barDur), 0, bars - 1);
                float barT = t - bar * barDur;
                int noteIdx = Mathf.Clamp((int)(t / noteDur), 0, arp.Length - 1);
                float noteT = t - noteIdx * noteDur;

                // Soft breathing string pad envelope (crossfades smoothly at bar boundaries)
                float padEnv = Mathf.Sin(Mathf.Clamp01(barT / barDur) * Mathf.PI);
                padEnv = 0.25f + 0.75f * Mathf.Pow(padEnv, 0.55f);

                float pad = 0f;
                var ch = pads[bar];
                for (int c = 0; c < ch.Length; c++)
                {
                    // Slight chorus detune for warm orchestral feel
                    float f = ch[c];
                    pad += Mathf.Sin(2f * Mathf.PI * f * t) * 0.65f;
                    pad += Mathf.Sin(2f * Mathf.PI * (f * 1.003f) * t + c * 0.7f) * 0.35f;
                }
                pad = (pad / ch.Length) * padEnv * 0.26f;

                // Warm deep sub-bass swell
                float bassEnv = Mathf.Clamp01(barT / 0.25f) * Mathf.Exp(-0.45f * barT);
                float sub = (Mathf.Sin(2f * Mathf.PI * bass[bar] * t) +
                             0.25f * Mathf.Sin(4f * Mathf.PI * bass[bar] * t)) * bassEnv * 0.24f;

                // Soft felt-piano pluck (muted harmonics, gentle decay)
                float pianoEnv = Mathf.Clamp01(noteT / 0.018f) * Mathf.Exp(-3.1f * noteT);
                float pf = arp[noteIdx];
                float piano = (Mathf.Sin(2f * Mathf.PI * pf * t) +
                               0.22f * Mathf.Sin(4f * Mathf.PI * pf * t) * Mathf.Exp(-6f * noteT)) * pianoEnv * 0.16f;

                // Gentle low-pass smoothing for warm cinema tone
                float raw = pad + sub + piano;
                lpState += 0.22f * (raw - lpState);
                data[i] = Mathf.Clamp(lpState * 1.15f, -0.92f, 0.92f);
            }

            var clip = AudioClip.Create("Cinematic_Prologue_Score", totalSamples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Scene 1: Cozy night cricket-like shimmer + warm nostalgic chord swell.</summary>
        static AudioClip BuildNightAmbienceSwellClip()
        {
            const int sr = 24000;
            const float dur = 2.6f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI);
                float swell = (Mathf.Sin(2f * Mathf.PI * 220f * t) +
                               0.7f * Mathf.Sin(2f * Mathf.PI * 329.63f * t) +
                               0.5f * Mathf.Sin(2f * Mathf.PI * 493.88f * t)) * 0.12f * env;
                // Subtle warm crispy crunch impulse at t ~ 1.1s
                float ct = t - 1.1f;
                float crunch = (ct > 0f && ct < 0.22f)
                    ? (Mathf.PerlinNoise(t * 950f, 1.3f) * 2f - 1f) * Mathf.Exp(-14f * ct) * 0.18f
                    : 0f;
                data[i] = Mathf.Clamp(swell + crunch, -0.9f, 0.9f);
            }
            var clip = AudioClip.Create("Cinema_SFX_Night", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Scene 2: Shimmering inspirational "Aha!" chime arpeggio.</summary>
        static AudioClip BuildAhaSparkleClip()
        {
            const int sr = 24000;
            const float dur = 2.2f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float s = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float start = 0.08f + k * 0.09f;
                    if (t < start) continue;
                    float dt = t - start;
                    float env = Mathf.Clamp01(dt / 0.008f) * Mathf.Exp(-3.2f * dt);
                    s += (Mathf.Sin(2f * Mathf.PI * notes[k] * dt) +
                          0.3f * Mathf.Sin(4f * Mathf.PI * notes[k] * dt)) * env * 0.16f;
                }
                data[i] = Mathf.Clamp(s, -0.9f, 0.9f);
            }
            var clip = AudioClip.Create("Cinema_SFX_Aha", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Scene 3: Metallic truck keys jingle + warm dramatic low chord.</summary>
        static AudioClip BuildKeysAndDramaChordClip()
        {
            const int sr = 24000;
            const float dur = 2.6f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            float[] jingleFreqs = { 2480f, 3120f, 4180f, 2890f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                // Dramatic warm cello/piano low fifth (A2 + E3)
                float chordEnv = Mathf.Clamp01(t / 0.35f) * Mathf.Exp(-0.85f * t);
                float chord = (Mathf.Sin(2f * Mathf.PI * 110f * t) +
                               0.65f * Mathf.Sin(2f * Mathf.PI * 164.81f * t) +
                               0.4f * Mathf.Sin(2f * Mathf.PI * 220f * t)) * chordEnv * 0.22f;

                // Subtle metallic key jingle bursts at 0.35s & 0.55s
                float jingle = 0f;
                for (int b = 0; b < 2; b++)
                {
                    float start = 0.35f + b * 0.20f;
                    if (t < start) continue;
                    float dt = t - start;
                    float jEnv = Mathf.Exp(-18f * dt);
                    for (int k = 0; k < jingleFreqs.Length; k++)
                        jingle += Mathf.Sin(2f * Mathf.PI * jingleFreqs[k] * dt) * jEnv * 0.045f;
                }
                data[i] = Mathf.Clamp(chord + jingle, -0.9f, 0.9f);
            }
            var clip = AudioClip.Create("Cinema_SFX_MamaKeys", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Scene 4: Metallic rolling shutter rattle + warm kitchen sizzle awakening.</summary>
        static AudioClip BuildShutterAndSizzleClip()
        {
            const int sr = 24000;
            const float dur = 2.6f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                // Rolling shutter rumble (0.0s .. 1.4s) with rhythmic metallic clatter
                float shutter = 0f;
                if (t < 1.45f)
                {
                    float env = Mathf.Sin(Mathf.Clamp01(t / 1.45f) * Mathf.PI);
                    float rattle = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 26f * t);
                    float noise = Mathf.PerlinNoise(t * 420f, 3.7f) * 2f - 1f;
                    float low = Mathf.Sin(2f * Mathf.PI * (85f + t * 28f) * t);
                    shutter = (noise * 0.45f + low * 0.35f) * rattle * env * 0.28f;
                }

                // Warm fryer sizzle rising at 1.1s .. 2.5s
                float sizzle = 0f;
                if (t > 1.0f)
                {
                    float st = t - 1.0f;
                    float sEnv = Mathf.Sin(Mathf.Clamp01(st / 1.5f) * Mathf.PI);
                    float hiss = (Mathf.PerlinNoise(t * 2800f, 7.1f) * 2f - 1f);
                    sizzle = hiss * sEnv * 0.12f;
                }

                lp += 0.35f * ((shutter + sizzle) - lp);
                data[i] = Mathf.Clamp(lp * 1.2f, -0.9f, 0.9f);
            }
            var clip = AudioClip.Create("Cinema_SFX_Shutter", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Scene 5: Uplifting triumphant brass/chord rise for the 4-city Java journey.</summary>
        static AudioClip BuildRoadTripRiseClip()
        {
            const int sr = 24000;
            const float dur = 2.8f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            float[] chord = { 261.63f, 329.63f, 392.00f, 523.25f, 659.25f }; // bright C major
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Clamp01(t / 0.45f) * Mathf.Exp(-0.65f * Mathf.Max(0f, t - 0.35f));
                float s = 0f;
                for (int k = 0; k < chord.Length; k++)
                    s += Mathf.Sin(2f * Mathf.PI * chord[k] * t) * 0.085f;
                // Gentle wind/road whoosh swell
                float whoosh = (Mathf.PerlinNoise(t * 320f, 9.2f) * 2f - 1f) * Mathf.Sin(Mathf.Clamp01(t / 1.2f) * Mathf.PI) * 0.07f;
                data[i] = Mathf.Clamp((s * env) + whoosh, -0.9f, 0.9f);
            }
            var clip = AudioClip.Create("Cinema_SFX_RoadTrip", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        // =========================================================================
        // Widescreen Cinema UI Construction (No beat labels, no clutter)
        // =========================================================================

        static StoryIntroOverlayUI BuildOverlay()
        {
            Font bodyFont = FindFont("Nunito");
            Font displayFont = FindFont("Fredoka");
            Color cream = new Color(0.98f, 0.96f, 0.91f, 1f);
            Color subtle = new Color(0.82f, 0.78f, 0.72f, 0.45f);

            var canvasGo = new GameObject("StoryIntro_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var overlay = canvasGo.AddComponent<StoryIntroOverlayUI>();
            overlay.rootGroup = canvasGo.AddComponent<CanvasGroup>();

            // Dedicated audio sources for cinematic score & scene SFX
            overlay.musicSource = canvasGo.AddComponent<AudioSource>();
            overlay.musicSource.playOnAwake = false;
            overlay.musicSource.loop = true;
            overlay.musicSource.spatialBlend = 0f;

            overlay.sfxSource = canvasGo.AddComponent<AudioSource>();
            overlay.sfxSource.playOnAwake = false;
            overlay.sfxSource.loop = false;
            overlay.sfxSource.spatialBlend = 0f;

            // Pure black full-screen theater backdrop
            var bg = new GameObject("BlackBackdrop", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(canvasGo.transform, false);
            Stretch(bg);
            bg.GetComponent<Image>().color = Color.black;

            // Full-bleed widescreen video viewport (clipped by cinema letterbox bars)
            overlay.videoFrame = new GameObject("VideoFrame", typeof(RectTransform), typeof(RectMask2D), typeof(CanvasGroup));
            overlay.videoFrame.transform.SetParent(bg.transform, false);
            Stretch(overlay.videoFrame);
            overlay.videoGroup = overlay.videoFrame.GetComponent<CanvasGroup>();

            var displayGo = new GameObject("VideoDisplay", typeof(RectTransform), typeof(RawImage));
            displayGo.transform.SetParent(overlay.videoFrame.transform, false);
            Stretch(displayGo);
            overlay.videoDisplayRt = displayGo.GetComponent<RectTransform>();
            overlay.videoDisplay = displayGo.GetComponent<RawImage>();
            overlay.videoDisplay.color = Color.white;
            overlay.videoDisplay.raycastTarget = false;

            overlay.videoRT = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
            overlay.videoRT.Create();
            overlay.videoDisplay.texture = overlay.videoRT;

            overlay.videoPlayer = canvasGo.AddComponent<VideoPlayer>();
            overlay.videoPlayer.playOnAwake = false;
            overlay.videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            overlay.videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            overlay.videoPlayer.targetTexture = overlay.videoRT;
            overlay.videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            overlay.videoPlayer.aspectRatio = VideoAspectRatio.FitOutside;

            // Classic cinema 2.39:1 top & bottom black letterbox bars
            var topBar = new GameObject("LetterboxTop", typeof(RectTransform), typeof(Image));
            topBar.transform.SetParent(bg.transform, false);
            AnchorRect(topBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 108f));
            var topImg = topBar.GetComponent<Image>();
            topImg.color = Color.black;
            topImg.raycastTarget = false;

            var bottomBar = new GameObject("LetterboxBottom", typeof(RectTransform), typeof(Image));
            bottomBar.transform.SetParent(bg.transform, false);
            AnchorRect(bottomBar, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 195f));
            var botImg = bottomBar.GetComponent<Image>();
            botImg.color = new Color(0f, 0f, 0f, 0.94f);
            botImg.raycastTarget = false;

            // Clean film subtitle container inside the lower cinema letterbox
            var textContainer = new GameObject("StoryTextContainer", typeof(RectTransform), typeof(CanvasGroup));
            textContainer.transform.SetParent(bottomBar.transform, false);
            AnchorRect(textContainer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(1420f, 130f));
            overlay.textGroup = textContainer.GetComponent<CanvasGroup>();

            overlay.bodyText = CreateText(textContainer.transform, "Body", "", bodyFont, 32, TextAnchor.MiddleCenter, cream, FontStyle.Normal);
            overlay.bodyText.supportRichText = true;
            overlay.bodyText.lineSpacing = 1.32f;
            Stretch(overlay.bodyText.gameObject);
            var subShadow = overlay.bodyText.gameObject.AddComponent<Shadow>();
            subShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            subShadow.effectDistance = new Vector2(0f, -2f);

            // Minimal bottom-center advance hint (very subtle)
            overlay.hintText = CreateText(bottomBar.transform, "Hint", "", bodyFont, 15, TextAnchor.MiddleCenter, subtle, FontStyle.Normal);
            AnchorRect(overlay.hintText.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(420f, 24f));

            // Minimal top-right Skip button inside the top letterbox bar
            var skipGo = new GameObject("SkipIntroButton", typeof(RectTransform), typeof(Image), typeof(Button));
            skipGo.transform.SetParent(topBar.transform, false);
            AnchorRect(skipGo, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-36f, 0f), new Vector2(170f, 38f));
            var skipImg = skipGo.GetComponent<Image>();
            skipImg.color = new Color(1f, 1f, 1f, 0.08f);
            var skipLbl = CreateText(skipGo.transform, "Label", "ESC  •  Lewati", displayFont, 15, TextAnchor.MiddleCenter, subtle, FontStyle.Normal);
            Stretch(skipLbl.gameObject);

            overlay.skipButton = skipGo.GetComponent<Button>();
            overlay.skipButton.targetGraphic = skipImg;
            overlay.skipButton.onClick.AddListener(() => overlay.skipRequested = true);

            return overlay;
        }

        static Font FindFont(string hint)
        {
            foreach (var t in FindObjectsByType<Text>())
                if (t != null && t.font != null && t.font.name.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0)
                    return t.font;
            foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
                if (f != null && f.name.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0)
                    return f;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static Text CreateText(Transform parent, string name, string content, Font font, int size, TextAnchor align, Color color, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.color = color;
            txt.text = content;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        static void Stretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void AnchorRect(GameObject go, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
