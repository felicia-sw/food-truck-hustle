using System;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Manages the exterior panoramic PNG backdrop:
    /// 1. Automatically swaps the backdrop PNG based on the active city/district (Jakarta Monas,
    ///    Surabaya Sura &amp; Baya, Bandung Gedung Sate, Yogyakarta Tugu Jogja) and supports
    ///    multiple random variants per city.
    /// 2. Smoothly tints the backdrop from bright noon to golden sunset in sync with DayNightCycle.
    /// </summary>
    public class ExteriorBackdropTint : MonoBehaviour
    {
        [Serializable]
        public struct CityBackdropSet
        {
            public string districtId;        // e.g. "jakarta", "surabaya", "bandung", "yogyakarta"
            public Texture2D[] variants;     // 1 or more PNG variants for this city
        }

        [SerializeField] Renderer[] backdropRenderers;
        [SerializeField] Texture2D defaultBackdrop;
        [SerializeField] CityBackdropSet[] cityBackdrops;

        [Header("Day -> Evening Tint")]
        [SerializeField] Color noonTint = Color.white;
        [SerializeField] Color afternoonTint = new Color(1f, 0.88f, 0.72f, 1f);
        [SerializeField] Color eveningTint = new Color(0.86f, 0.58f, 0.45f, 1f);

        static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
        static readonly int ColorProp = Shader.PropertyToID("_Color");
        static readonly int BaseMapProp = Shader.PropertyToID("_BaseMap");
        static readonly int MainTexProp = Shader.PropertyToID("_MainTex");

        MaterialPropertyBlock mpb;
        string appliedDistrictId = string.Empty;

        public void Configure(Renderer[] renderers, Texture2D fallback, CityBackdropSet[] sets)
        {
            backdropRenderers = renderers;
            defaultBackdrop = fallback;
            cityBackdrops = sets;
        }

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            if (backdropRenderers == null || backdropRenderers.Length == 0)
                backdropRenderers = GetComponentsInChildren<Renderer>();
        }

        void OnEnable()
        {
            GameEvents.OnTimeOfDayChanged += HandleTimeOfDayChanged;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        void OnDisable()
        {
            GameEvents.OnTimeOfDayChanged -= HandleTimeOfDayChanged;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        void Start()
        {
            ApplyCityBackdrop(GetActiveDistrictId(), force: true);
            ApplyTint(0f);
        }

        void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.Prep || state == GameState.Open)
                ApplyCityBackdrop(GetActiveDistrictId(), force: state == GameState.Prep);
        }

        void HandleTimeOfDayChanged(float t01, string _)
        {
            ApplyTint(t01);
        }

        string GetActiveDistrictId()
        {
            return GameManager.Instance != null ? GameManager.Instance.ActiveDistrict.districtId : "yogyakarta";
        }

        public void ApplyCityBackdrop(string districtId, bool force = false)
        {
            if (!force && string.Equals(appliedDistrictId, districtId, StringComparison.OrdinalIgnoreCase))
                return;

            appliedDistrictId = districtId ?? string.Empty;
            Texture2D chosen = PickTextureForCity(appliedDistrictId);
            if (chosen == null || backdropRenderers == null) return;

            foreach (var r in backdropRenderers)
            {
                if (r == null) continue;
                if (mpb == null) mpb = new MaterialPropertyBlock();
                r.GetPropertyBlock(mpb);
                mpb.SetTexture(BaseMapProp, chosen);
                mpb.SetTexture(MainTexProp, chosen);
                r.SetPropertyBlock(mpb);
            }
        }

        Texture2D PickTextureForCity(string districtId)
        {
            if (cityBackdrops != null)
            {
                foreach (var set in cityBackdrops)
                {
                    if (!string.Equals(set.districtId, districtId, StringComparison.OrdinalIgnoreCase)) continue;
                    if (set.variants == null) continue;
                    // The generic street is listed as a variant of every city; it only stands in when a city has
                    // no picture of its own, so each city always shows its landmark.
                    var own = Array.FindAll(set.variants, v => v != null && v != defaultBackdrop);
                    if (own.Length > 0) return own[UnityEngine.Random.Range(0, own.Length)];
                }
            }
            return defaultBackdrop;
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
                if (mpb == null) mpb = new MaterialPropertyBlock();
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorProp, c);
                mpb.SetColor(ColorProp, c);
                r.SetPropertyBlock(mpb);
            }
        }
    }
}
