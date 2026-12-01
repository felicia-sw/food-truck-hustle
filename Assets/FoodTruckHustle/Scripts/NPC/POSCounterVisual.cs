using System.Collections;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Drives the 3D EQP-15_POS_Counter inside the food truck:
    /// - Toggles the emissive POS touchscreen texture between ON and OFF states
    /// - Slides the cash drawer out briefly whenever an order is completed (cha-ching!)
    /// </summary>
    public class POSCounterVisual : MonoBehaviour
    {
        [SerializeField] Renderer screenRenderer;
        [SerializeField] Texture2D screenOnTexture;
        [SerializeField] Texture2D screenOffTexture;
        [SerializeField] Transform cashDrawer;
        [SerializeField] Vector3 drawerOpenOffset = new Vector3(0f, 0f, 0.14f);
        [SerializeField] float drawerSlideDuration = 0.25f;
        [SerializeField] float drawerHoldOpenSeconds = 0.45f;

        Vector3 drawerClosedLocalPos;
        Coroutine drawerRoutine;

        static readonly int BaseMapProp = Shader.PropertyToID("_BaseMap");
        static readonly int EmissionMapProp = Shader.PropertyToID("_EmissionMap");
        static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            if (cashDrawer == null)
            {
                var t = transform.Find("EQP-15_Cash_Drawer");
                if (t != null) cashDrawer = t;
            }
            if (cashDrawer != null)
                drawerClosedLocalPos = cashDrawer.localPosition;

            if (screenRenderer == null)
            {
                var t = transform.Find("EQP-15_POS_Screen");
                if (t != null) screenRenderer = t.GetComponent<Renderer>();
            }
        }

        void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnOrderCompleted += HandleOrderCompleted;
        }

        void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnOrderCompleted -= HandleOrderCompleted;
        }

        void Start()
        {
            SetScreenPower(true);
        }

        void HandleGameStateChanged(GameState state)
        {
            SetScreenPower(state != GameState.MainMenu);
        }

        void HandleOrderCompleted(OrderEventData _)
        {
            if (cashDrawer == null) return;
            if (drawerRoutine != null) StopCoroutine(drawerRoutine);
            drawerRoutine = StartCoroutine(SlideDrawerRoutine());
        }

        public void SetScreenPower(bool on)
        {
            if (screenRenderer == null) return;
            var mat = screenRenderer.material;
            Texture2D tex = on ? screenOnTexture : screenOffTexture;
            if (tex != null)
            {
                if (mat.HasProperty(BaseMapProp)) mat.SetTexture(BaseMapProp, tex);
                else mat.mainTexture = tex;

                if (mat.HasProperty(EmissionMapProp)) mat.SetTexture(EmissionMapProp, on ? tex : null);
            }

            if (mat.HasProperty(EmissionColorProp))
            {
                if (on) mat.EnableKeyword("_EMISSION");
                else mat.DisableKeyword("_EMISSION");
                mat.SetColor(EmissionColorProp, on ? new Color(0.65f, 0.62f, 0.58f) : Color.black);
            }
        }

        IEnumerator SlideDrawerRoutine()
        {
            Vector3 openPos = drawerClosedLocalPos + drawerOpenOffset;
            float t = 0f;
            while (t < drawerSlideDuration)
            {
                t += Time.deltaTime;
                cashDrawer.localPosition = Vector3.Lerp(drawerClosedLocalPos, openPos, Mathf.SmoothStep(0f, 1f, t / drawerSlideDuration));
                yield return null;
            }
            yield return new WaitForSeconds(drawerHoldOpenSeconds);
            t = 0f;
            while (t < drawerSlideDuration)
            {
                t += Time.deltaTime;
                cashDrawer.localPosition = Vector3.Lerp(openPos, drawerClosedLocalPos, Mathf.SmoothStep(0f, 1f, t / drawerSlideDuration));
                yield return null;
            }
            cashDrawer.localPosition = drawerClosedLocalPos;
            drawerRoutine = null;
        }
    }
}
