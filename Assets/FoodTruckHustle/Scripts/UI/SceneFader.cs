using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Smooth fade-to-black / fade-in overlay across scene transitions (MainMenu <-> MapSelect <-> Kitchen).
    /// Persists via DontDestroyOnLoad so scene cuts never feel abrupt.
    /// </summary>
    public class SceneFader : MonoBehaviour
    {
        static SceneFader instance;

        CanvasGroup group;
        bool transitioning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        public static SceneFader Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("SceneFader");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SceneFader>();
            return instance;
        }

        public static void FadeToScene(string sceneName, float fadeOutSeconds = 0.25f)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            Ensure().StartTransition(sceneName, fadeOutSeconds);
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            BuildOverlay();
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void OnSceneLoaded(Scene _, LoadSceneMode __)
        {
            if (group != null && group.alpha > 0.01f)
                StartCoroutine(FadeRoutine(group.alpha, 0f, 0.30f));
        }

        void StartTransition(string sceneName, float fadeOutSeconds)
        {
            if (transitioning) return;
            StartCoroutine(TransitionRoutine(sceneName, fadeOutSeconds));
        }

        IEnumerator TransitionRoutine(string sceneName, float fadeOutSeconds)
        {
            transitioning = true;
            yield return FadeRoutine(group != null ? group.alpha : 0f, 1f, fadeOutSeconds);
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
            transitioning = false;
        }

        IEnumerator FadeRoutine(float from, float to, float duration)
        {
            if (group == null) yield break;
            group.blocksRaycasts = to > 0.5f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                yield return null;
            }
            group.alpha = to;
            group.blocksRaycasts = to > 0.5f;
        }

        void BuildOverlay()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;

            var imgGo = new GameObject("FadeCurtain", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            imgGo.transform.SetParent(transform, false);
            var rt = imgGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            var img = imgGo.GetComponent<Image>();
            img.color = new Color(0.08f, 0.05f, 0.03f, 1f);
            img.raycastTarget = true;

            group = imgGo.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }
    }
}
