using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Smoothly tints the exterior panoramic PNG backdrop in sync with DayNightCycle
    /// (bright noon -> warm golden afternoon -> sunset evening) so the 2D backdrop blends naturally with 3D lighting.
    /// </summary>
    public class ExteriorBackdropTint : MonoBehaviour
    {
        [SerializeField] Renderer[] backdropRenderers;
        [SerializeField] Color noonTint = Color.white;
        [SerializeField] Color afternoonTint = new Color(1f, 0.88f, 0.72f, 1f);
        [SerializeField] Color eveningTint = new Color(0.86f, 0.58f, 0.45f, 1f);

        static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
        static readonly int ColorProp = Shader.PropertyToID("_Color");
        MaterialPropertyBlock mpb;

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            if (backdropRenderers == null || backdropRenderers.Length == 0)
                backdropRenderers = GetComponentsInChildren<Renderer>();
        }

        void OnEnable()
        {
            GameEvents.OnTimeOfDayChanged += HandleTimeOfDayChanged;
        }

        void OnDisable()
        {
            GameEvents.OnTimeOfDayChanged -= HandleTimeOfDayChanged;
        }

        void Start()
        {
            ApplyTint(0f);
        }

        void HandleTimeOfDayChanged(float t01, string _)
        {
            ApplyTint(t01);
        }

        public void ApplyTint(float t01)
        {
            if (backdropRenderers == null) return;
            float k = Mathf.Clamp01(t01);
            Color c = k < 0.55f
                ? Color.Lerp(noonTint, afternoonTint, k / 0.55f)
                : Color.Lerp(afternoonTint, eveningTint, (k - 0.55f) / 0.45f);

            foreach (var r in backdropRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorProp, c);
                mpb.SetColor(ColorProp, c);
                r.SetPropertyBlock(mpb);
            }
        }
    }
}
