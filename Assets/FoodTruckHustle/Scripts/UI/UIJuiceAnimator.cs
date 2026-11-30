using System.Collections;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Reusable unscaled-time UI juice animations (spring pop-in, directional slide-in,
    /// punch scale, horizontal shake, and rubber-stamp slam) for MainMenu, Pause, HUD, and DailyRecap.
    /// Uses Time.unscaledDeltaTime so animations stay smooth even when Time.timeScale == 0 (Paused).
    /// </summary>
    public static class UIJuiceAnimator
    {
        public static IEnumerator SlideIn(RectTransform target, Vector2 offsetFrom, float duration = 0.32f, float delay = 0f)
        {
            if (target == null) yield break;
            Vector2 endPos = target.anchoredPosition;
            Vector2 startPos = endPos + offsetFrom;
            target.anchoredPosition = startPos;

            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = EaseOutBack(Mathf.Clamp01(t / duration));
                target.anchoredPosition = Vector2.LerpUnclamped(startPos, endPos, k);
                yield return null;
            }
            target.anchoredPosition = endPos;
        }

        public static IEnumerator PopScale(RectTransform target, float fromScale = 0.72f, float duration = 0.28f, float delay = 0f)
        {
            if (target == null) yield break;
            target.localScale = Vector3.one * fromScale;

            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = EaseOutBack(Mathf.Clamp01(t / duration));
                target.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, 1f, k);
                yield return null;
            }
            target.localScale = Vector3.one;
        }

        public static IEnumerator PunchScale(Transform target, float peakScale = 1.22f, float duration = 0.22f)
        {
            if (target == null) yield break;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                float s = 1f + Mathf.Sin(k * Mathf.PI) * (peakScale - 1f);
                target.localScale = Vector3.one * s;
                yield return null;
            }
            target.localScale = Vector3.one;
        }

        public static IEnumerator ShakeHorizontal(RectTransform target, float magnitude = 9f, float duration = 0.28f)
        {
            if (target == null) yield break;
            Vector2 origin = target.anchoredPosition;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float damp = 1f - Mathf.Clamp01(t / duration);
                float offsetX = Mathf.Sin(t * 55f) * magnitude * damp;
                target.anchoredPosition = origin + new Vector2(offsetX, 0f);
                yield return null;
            }
            target.anchoredPosition = origin;
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
