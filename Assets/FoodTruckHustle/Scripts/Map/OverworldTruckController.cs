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
            RefreshCityUI(force: true);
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
                worldBubbleRoot.gameObject.SetActive(bestDist <= citySnapRadius * 2.2f);
                worldBubbleRoot.position = cityNodeTransforms[activeCityIndex].position + bubbleOffset;
            }
        }

        void RefreshCityUI(bool force = false)
        {
            if (districts == null || activeCityIndex < 0 || activeCityIndex >= districts.Length) return;
            var d = districts[activeCityIndex];
            string rent = d.rentCost > 0 ? $"Sewa ${d.rentCost}" : "GRATIS";

            if (bubbleTitleText != null)
                bubbleTitleText.text = $"{d.displayName.ToUpperInvariant()}  ({rent})";

            if (bubbleDetailText != null)
                bubbleDetailText.text = $"Populer: {d.popularMenuLabel}\n{d.ingredientTip}\n[E / Enter] Mangkal di sini";

            if (hudStatusText != null)
            {
                int bal = EconomyManager.Instance != null ? EconomyManager.Instance.Balance : GameManager.PendingDisplayBalance;
                int nextDay = GameManager.Instance != null ? GameManager.Instance.CurrentDay + 1 : GameManager.PendingDisplayDay;
                hudStatusText.text = $"Hari ke-{nextDay}  •  Saldo: ${bal}  •  Wilayah: {d.displayName} ({d.popularMenuLabel})  •  WASD / Klik Peta";
            }
        }

        void BillboardBubbleToCamera()
        {
            if (worldBubbleRoot == null || Camera.main == null) return;
            worldBubbleRoot.rotation = Camera.main.transform.rotation;
        }

        public void ConfirmSelectedCity()
        {
            if (districts == null || activeCityIndex < 0 || activeCityIndex >= districts.Length) return;
            var d = districts[activeCityIndex];
            int bal = EconomyManager.Instance != null ? EconomyManager.Instance.Balance : GameManager.PendingDisplayBalance;
            if (d.rentCost > 0 && bal < d.rentCost)
            {
                GameEvents.RaisePlaySfx("error");
                if (hudStatusText != null)
                    hudStatusText.text = $"Saldo kurang untuk {d.displayName} (Sewa ${d.rentCost}, Saldo ${bal}) — pilih Yogyakarta (GRATIS)!";
                return;
            }

            GameEvents.RaisePlaySfx("open");
            if (GameManager.Instance != null)
                GameManager.Instance.SelectDistrictAndStartNextDay(d);
            else
                GameManager.ReturnFromMapSelect(d);
        }
    }
}
