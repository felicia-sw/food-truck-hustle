using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Overcooked-style 3D Food Truck controller for the Java + Madura tabletop Overworld Map.
    /// Supports WASD/Arrow driving and click-to-drive to city nodes, switches Anim_Idle / Anim_Drive via ClipPlayer,
    /// drives exhaust dust particles, and updates the floating World-Space city bubble card.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class OverworldTruckController : MonoBehaviour
    {
        [Header("Movement & Bounds (18m x 9m Board)")]
        [SerializeField] float driveSpeed = 3.4f;
        [SerializeField] float turnSpeed = 10f;
        [SerializeField] Vector2 xBounds = new Vector2(-8.0f, 8.0f);
        [SerializeField] Vector2 zBounds = new Vector2(-3.6f, 3.6f);
        [SerializeField] float roadHeightY = 0.458f;
        [SerializeField] bool modelFacesNegativeZ = false;

        [Header("Animation & FX")]
        [SerializeField] ClipPlayer clipPlayer;
        [SerializeField] AnimationClip idleClip;
        [SerializeField] AnimationClip driveClip;
        [SerializeField] ParticleSystem exhaustParticles;

        [Header("City Nodes & Floating Bubble UI")]
        [SerializeField] Transform[] cityNodeTransforms;
        [SerializeField] float citySnapRadius = 1.6f;
        [SerializeField] Transform worldBubbleRoot;
        [SerializeField] Vector3 bubbleOffset = new Vector3(0f, 1.35f, 0f);
        [SerializeField] Text bubbleTitleText;
        [SerializeField] Text bubbleDetailText;
        [SerializeField] Text hudStatusText;
        [SerializeField] Button confirmCityButton;

        DistrictOption[] districts;
        int activeCityIndex;
        bool isDriving;
        bool autoDriving;
        Vector3 autoTarget;
        Vector3 currentPos;
        Quaternion baseModelRotation = Quaternion.identity;
        Quaternion currentYaw = Quaternion.identity;
        Camera cachedMainCamera;
        bool cityConfirmed;

        // Hover City History pop-up (Screen-Space Overlay so it stays crisp and never clips off-screen)
        GameObject hoverPopupRoot;
        RectTransform hoverPopupRect;
        Image hoverHeaderBg;
        Text hoverTitleText;
        Text hoverBodyText;
        int hoveredCityIndex = -1;
        int forcedHoverCityIndex = -1;
        const float HoverRadius = 1.75f;

        public void Configure(
            ClipPlayer player, AnimationClip idle, AnimationClip drive, ParticleSystem exhaust,
            Transform[] nodes, Transform bubbleRoot, Text bubbleTitle, Text bubbleDetail, Text hudStatus, Button confirmBtn)
        {
            clipPlayer = player;
            idleClip = idle;
            driveClip = drive;
            exhaustParticles = exhaust;
            cityNodeTransforms = nodes;
            worldBubbleRoot = bubbleRoot;
            bubbleTitleText = bubbleTitle;
            bubbleDetailText = bubbleDetail;
            hudStatusText = hudStatus;
            confirmCityButton = confirmBtn;
        }

        void Awake()
        {
            districts = DistrictOption.DefaultDistricts;
            if (clipPlayer == null) clipPlayer = GetComponentInChildren<ClipPlayer>();
            if (confirmCityButton != null) confirmCityButton.onClick.AddListener(ConfirmSelectedCity);
        }

        void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            cachedMainCamera = Camera.main;

            activeCityIndex = 0;
            string lastId = GameManager.PendingLastDistrictId;
            if (!string.IsNullOrEmpty(lastId) && districts != null)
            {
                for (int i = 0; i < districts.Length; i++)
                {
                    if (districts[i].districtId == lastId)
                    {
                        activeCityIndex = i;
                        break;
                    }
                }
            }

            if (cityNodeTransforms != null && activeCityIndex < cityNodeTransforms.Length && cityNodeTransforms[activeCityIndex] != null)
            {
                Vector3 p = cityNodeTransforms[activeCityIndex].position;
                currentPos = new Vector3(p.x, roadHeightY, p.z);
            }
            else
            {
                currentPos = new Vector3(transform.position.x, roadHeightY, transform.position.z);
            }
            baseModelRotation = transform.rotation;
            currentYaw = Quaternion.Euler(0f, 115f, 0f);
            transform.position = currentPos;
            transform.rotation = currentYaw * baseModelRotation;

            PlayAnim(false);
            BuildHoverHistoryPopup();
            RefreshCityUI(force: true);

            if (GameManager.PendingIsNewGame)
                StorySubtitleController.EnsureInstance().TriggerMapSelectIntro();
        }

        void Update()
        {
            HandleMouseClickToDrive();

            Vector3 moveDir = ReadMoveDirection();
            bool movingNow = false;

            if (moveDir.sqrMagnitude > 0.01f)
            {
                autoDriving = false;
                MoveTruck(moveDir.normalized * (driveSpeed * Time.unscaledDeltaTime));
                movingNow = true;
            }
            else if (autoDriving)
            {
                Vector3 diff = autoTarget - currentPos;
                diff.y = 0f;
                float step = driveSpeed * 1.25f * Time.unscaledDeltaTime;
                if (diff.magnitude <= step)
                {
                    currentPos = new Vector3(autoTarget.x, roadHeightY, autoTarget.z);
                    transform.position = currentPos;
                    autoDriving = false;
                }
                else
                {
                    MoveTruck(diff.normalized * step);
                    movingNow = true;
                }
            }

            if (movingNow != isDriving)
                PlayAnim(movingNow);

            UpdateNearestCity();
            BillboardBubbleToCamera();
            UpdateHoverCityHistory();

            var kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                ConfirmSelectedCity();
        }

        void LateUpdate()
        {
            // Re-apply authoritative pose after Animator/ClipPlayer evaluates root curves in Anim_Idle/Anim_Drive
            transform.position = currentPos;
            transform.rotation = currentYaw * baseModelRotation;
        }

        Vector3 ReadMoveDirection()
        {
            var kb = Keyboard.current;
            if (kb == null) return Vector3.zero;
            float x = 0f, z = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) z += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) z -= 1f;
            if (Mathf.Approximately(x, 0f) && Mathf.Approximately(z, 0f)) return Vector3.zero;

            // Camera-relative planar movement so D always moves right & W always moves up on screen
            if (cachedMainCamera == null) cachedMainCamera = Camera.main;
            if (cachedMainCamera != null)
            {
                Vector3 fwd = cachedMainCamera.transform.forward;
                fwd.y = 0f;
                fwd = fwd.sqrMagnitude > 0.001f ? fwd.normalized : Vector3.forward;
                Vector3 right = cachedMainCamera.transform.right;
                right.y = 0f;
                right = right.sqrMagnitude > 0.001f ? right.normalized : Vector3.right;
                return right * x + fwd * z;
            }
            return new Vector3(x, 0f, z);
        }

        void HandleMouseClickToDrive()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            var cam = Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            Vector3 hitPoint;
            if (Physics.Raycast(ray, out RaycastHit hit, 60f))
            {
                hitPoint = hit.point;
            }
            else
            {
                var boardPlane = new Plane(Vector3.up, new Vector3(0f, roadHeightY, 0f));
                if (!boardPlane.Raycast(ray, out float enter)) return;
                hitPoint = ray.GetPoint(enter);
            }

            autoTarget = new Vector3(
                Mathf.Clamp(hitPoint.x, xBounds.x, xBounds.y),
                roadHeightY,
                Mathf.Clamp(hitPoint.z, zBounds.x, zBounds.y));
            autoDriving = true;
        }

        void MoveTruck(Vector3 delta)
        {
            currentPos += delta;
            currentPos.x = Mathf.Clamp(currentPos.x, xBounds.x, xBounds.y);
            currentPos.z = Mathf.Clamp(currentPos.z, zBounds.x, zBounds.y);
            currentPos.y = roadHeightY;
            transform.position = currentPos;

            Vector3 lookDir = modelFacesNegativeZ ? -delta : delta;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.00001f)
            {
                Quaternion targetYaw = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                currentYaw = Quaternion.Slerp(currentYaw, targetYaw, turnSpeed * Time.unscaledDeltaTime);
                transform.rotation = currentYaw * baseModelRotation;
            }
        }

        void PlayAnim(bool driving)
        {
            isDriving = driving;
            if (clipPlayer != null)
            {
                AnimationClip clip = driving ? driveClip : idleClip;
                if (clip != null) clipPlayer.Play(clip);
            }

            if (exhaustParticles != null)
            {
                var em = exhaustParticles.emission;
                em.enabled = driving;
            }
        }

        void UpdateNearestCity()
        {
            if (cityNodeTransforms == null || cityNodeTransforms.Length == 0) return;

            int best = activeCityIndex;
            float bestDist = float.MaxValue;
            for (int i = 0; i < cityNodeTransforms.Length && i < districts.Length; i++)
            {
                if (cityNodeTransforms[i] == null) continue;
                float d = Vector3.Distance(currentPos, cityNodeTransforms[i].position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }

            if (best != activeCityIndex)
            {
                activeCityIndex = best;
                RefreshCityUI(force: true);
            }

            if (worldBubbleRoot != null && activeCityIndex < cityNodeTransforms.Length && cityNodeTransforms[activeCityIndex] != null)
            {
                bool hoveredSameCity = hoveredCityIndex == activeCityIndex && hoverPopupRoot != null && hoverPopupRoot.activeSelf;
                worldBubbleRoot.gameObject.SetActive(!hoveredSameCity && bestDist <= citySnapRadius * 2.2f);
                worldBubbleRoot.position = cityNodeTransforms[activeCityIndex].position + bubbleOffset;
            }
        }

        void RefreshCityUI(bool force = false)
        {
            if (districts == null || activeCityIndex < 0 || activeCityIndex >= districts.Length) return;
            var d = districts[activeCityIndex];
            string rent = d.rentCost > 0 ? $"Sewa {CurrencyFormatter.FormatCompact(d.rentCost)}" : "GRATIS";

            bool visited = GameManager.TryGetCityHistory(d.districtId, out var hist);
            string historyLine = visited
                ? $"Riwayat ({hist.visits}x): Laba terakhir {CurrencyFormatter.FormatSignedCompact(hist.lastProfit)}"
                : "Belum pernah dikunjungi";

            if (bubbleTitleText != null)
                bubbleTitleText.text = $"{d.displayName.ToUpperInvariant()}  ({rent})";

            if (bubbleDetailText != null)
                bubbleDetailText.text = $"{historyLine}\n[E / Enter] Mangkal di sini\nArahkan kursor ke kota untuk riwayat";

            if (hudStatusText != null)
            {
                int bal = EconomyManager.Instance != null ? EconomyManager.Instance.Balance : GameManager.PendingDisplayBalance;
                int nextDay = GameManager.Instance != null ? GameManager.Instance.CurrentDay + 1 : GameManager.PendingDisplayDay;
                int daysLeft = Mathf.Max(0, GameManager.MaxChallengeDays - nextDay);
                hudStatusText.text =
                    $"Hari ke-{nextDay}/{GameManager.MaxChallengeDays} (Sisa {daysLeft} Hari)  |  " +
                    $"{CurrencyFormatter.FormatFull(bal)} / Rp1.500.000  |  {d.displayName}  |  Hover Kota: Riwayat";

                if (nextDay == GameManager.MaxChallengeDays - 1)
                    hudStatusText.color = new Color(1f, 0.78f, 0.25f, 1f);
                else if (nextDay >= GameManager.MaxChallengeDays)
                    hudStatusText.color = new Color(1f, 0.36f, 0.30f, 1f);
                else
                    hudStatusText.color = new Color(1f, 0.96f, 0.89f, 1f);
            }
        }

        public void SetHoveredCityOverride(int cityIndex)
        {
            forcedHoverCityIndex = cityIndex;
            UpdateHoverCityHistory();
        }

        void UpdateHoverCityHistory()
        {
            if (hoverPopupRoot == null || cityNodeTransforms == null || districts == null) return;
            if (cachedMainCamera == null) cachedMainCamera = Camera.main;
            if (cachedMainCamera == null) return;

            int found = -1;
            if (forcedHoverCityIndex >= 0 && forcedHoverCityIndex < districts.Length && forcedHoverCityIndex < cityNodeTransforms.Length)
            {
                found = forcedHoverCityIndex;
            }
            else if (Mouse.current != null && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                Vector2 mPos = Mouse.current.position.ReadValue();
                Ray ray = cachedMainCamera.ScreenPointToRay(mPos);
                var boardPlane = new Plane(Vector3.up, new Vector3(0f, roadHeightY, 0f));
                if (boardPlane.Raycast(ray, out float enter))
                {
                    Vector3 hitPt = ray.GetPoint(enter);
                    float bestDist = HoverRadius;
                    for (int i = 0; i < cityNodeTransforms.Length && i < districts.Length; i++)
                    {
                        if (cityNodeTransforms[i] == null) continue;
                        Vector3 np = cityNodeTransforms[i].position;
                        float dist = Vector2.Distance(new Vector2(hitPt.x, hitPt.z), new Vector2(np.x, np.z));
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            found = i;
                        }
                    }
                }
            }

            if (found < 0)
            {
                hoveredCityIndex = -1;
                if (hoverPopupRoot.activeSelf) hoverPopupRoot.SetActive(false);
                return;
            }

            if (!hoverPopupRoot.activeSelf) hoverPopupRoot.SetActive(true);
            if (found != hoveredCityIndex)
            {
                hoveredCityIndex = found;
                PopulateHoverHistoryCard(districts[found]);
            }

            // Position cleanly above the hovered city's projected screen point (clamped inside viewport)
            Vector3 sp = cachedMainCamera.WorldToScreenPoint(cityNodeTransforms[found].position + new Vector3(0f, 0.85f, 0f));
            var parentRt = hoverPopupRect.parent as RectTransform;
            if (parentRt != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, sp, null, out Vector2 localPt))
            {
                Vector2 halfParent = parentRt.rect.size * 0.5f;
                Vector2 halfCard = hoverPopupRect.sizeDelta * 0.5f;
                float clampedX = Mathf.Clamp(localPt.x, -halfParent.x + halfCard.x + 20f, halfParent.x - halfCard.x - 20f);
                float clampedY = Mathf.Clamp(localPt.y + halfCard.y + 18f, -halfParent.y + halfCard.y + 96f, halfParent.y - halfCard.y - 20f);
                hoverPopupRect.anchoredPosition = new Vector2(clampedX, clampedY);
            }
        }

        void PopulateHoverHistoryCard(DistrictOption d)
        {
            string rent = d.rentCost > 0 ? $"Sewa {CurrencyFormatter.FormatFull(d.rentCost)}" : "Sewa Gratis";
            bool visited = GameManager.TryGetCityHistory(d.districtId, out var h);

            if (hoverHeaderBg != null)
                hoverHeaderBg.color = visited
                    ? new Color(0.85f, 0.22f, 0.12f, 1f)
                    : new Color(0.24f, 0.14f, 0.09f, 1f);

            if (hoverTitleText != null)
                hoverTitleText.text = $"RIWAYAT: {d.displayName.ToUpperInvariant()}  ({rent})";

            if (hoverBodyText != null)
            {
                if (!visited)
                {
                    hoverBodyText.text =
                        "Belum ada catatan jualan di kota ini.\n\n" +
                        "Coba mangkal di sini untuk tes ombak serta mencatat omzet dan laba bersihmu.";
                }
                else
                {
                    string topMenuLine = !string.IsNullOrEmpty(h.topOrderedMenu)
                        ? $"\nSering dipesan : {h.topOrderedMenu}"
                        : string.Empty;

                    hoverBodyText.text =
                        $"Hari dikunjungi : {h.visits} hari\n" +
                        $"Pembeli dilayani : {h.totalServed} orang\n" +
                        $"Omzet terakhir : {CurrencyFormatter.FormatFull(h.lastRevenue)}\n" +
                        $"Laba terakhir : {CurrencyFormatter.FormatSignedFull(h.lastProfit)}\n" +
                        $"Rekor laba : {CurrencyFormatter.FormatSignedFull(h.bestProfit)}" +
                        topMenuLine;
                }
            }
        }

        void BuildHoverHistoryPopup()
        {
            if (hoverPopupRoot != null) return;

            var canvasGo = new GameObject("CityHistoryHoverCanvas", typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Font displayFont = bubbleTitleText != null && bubbleTitleText.font != null
                ? bubbleTitleText.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font bodyFont = bubbleDetailText != null && bubbleDetailText.font != null
                ? bubbleDetailText.font
                : displayFont;

            Color ink = new Color(0.13f, 0.07f, 0.05f, 1f);
            Color paper = new Color(1f, 0.96f, 0.87f, 0.98f);

            hoverPopupRoot = new GameObject("CityHistoryPopup", typeof(RectTransform), typeof(Image));
            hoverPopupRoot.transform.SetParent(canvasGo.transform, false);
            hoverPopupRect = hoverPopupRoot.GetComponent<RectTransform>();
            hoverPopupRect.anchorMin = hoverPopupRect.anchorMax = hoverPopupRect.pivot = new Vector2(0.5f, 0.5f);
            hoverPopupRect.sizeDelta = new Vector2(440f, 250f);

            var bg = hoverPopupRoot.GetComponent<Image>();
            bg.color = paper;
            bg.raycastTarget = false;
            var outline = hoverPopupRoot.AddComponent<Outline>();
            outline.effectColor = ink;
            outline.effectDistance = new Vector2(3f, -3f);
            var shadow = hoverPopupRoot.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(0f, -6f);

            // Header bar
            var headerGo = new GameObject("Header", typeof(RectTransform), typeof(Image));
            headerGo.transform.SetParent(hoverPopupRoot.transform, false);
            hoverHeaderBg = headerGo.GetComponent<Image>();
            hoverHeaderBg.color = new Color(0.24f, 0.14f, 0.09f, 1f);
            hoverHeaderBg.raycastTarget = false;
            var hrt = headerGo.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.anchoredPosition = Vector2.zero;
            hrt.sizeDelta = new Vector2(0f, 48f);

            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(headerGo.transform, false);
            hoverTitleText = titleGo.GetComponent<Text>();
            hoverTitleText.font = displayFont;
            hoverTitleText.fontSize = 19;
            hoverTitleText.alignment = TextAnchor.MiddleLeft;
            hoverTitleText.color = paper;
            hoverTitleText.raycastTarget = false;
            var trt = hoverTitleText.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(16f, 0f);
            trt.offsetMax = new Vector2(-12f, 0f);

            // Body
            var bodyGo = new GameObject("Body", typeof(RectTransform), typeof(Text));
            bodyGo.transform.SetParent(hoverPopupRoot.transform, false);
            hoverBodyText = bodyGo.GetComponent<Text>();
            hoverBodyText.font = bodyFont;
            hoverBodyText.fontSize = 18;
            hoverBodyText.lineSpacing = 1.24f;
            hoverBodyText.alignment = TextAnchor.UpperLeft;
            hoverBodyText.color = ink;
            hoverBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            hoverBodyText.verticalOverflow = VerticalWrapMode.Overflow;
            hoverBodyText.raycastTarget = false;
            var brt = hoverBodyText.rectTransform;
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(18f, 14f);
            brt.offsetMax = new Vector2(-18f, -58f);

            hoverPopupRoot.SetActive(false);
        }

        void BillboardBubbleToCamera()
        {
            if (cachedMainCamera == null) cachedMainCamera = Camera.main;
            if (worldBubbleRoot == null || cachedMainCamera == null) return;
            worldBubbleRoot.rotation = cachedMainCamera.transform.rotation;
        }

        public void ConfirmSelectedCity()
        {
            if (cityConfirmed) return;
            if (districts == null || activeCityIndex < 0 || activeCityIndex >= districts.Length) return;
            var d = districts[activeCityIndex];
            int bal = EconomyManager.Instance != null ? EconomyManager.Instance.Balance : GameManager.PendingDisplayBalance;
            if (d.rentCost > 0 && bal < d.rentCost)
            {
                GameEvents.RaisePlaySfx("error");
                if (hudStatusText != null)
                    hudStatusText.text = $"Saldo kurang untuk {d.displayName} (Sewa {CurrencyFormatter.FormatFull(d.rentCost)}, Saldo {CurrencyFormatter.FormatFull(bal)}), pilih Yogyakarta (GRATIS)!";
                return;
            }

            cityConfirmed = true;
            GameEvents.RaisePlaySfx("open");
            if (GameManager.Instance != null)
                GameManager.Instance.SelectDistrictAndStartNextDay(d);
            else
                GameManager.ReturnFromMapSelect(d);
        }
    }
}
