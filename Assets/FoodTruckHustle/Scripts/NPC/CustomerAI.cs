using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace FoodTruckHustle
{
    public enum CustomerState
    {
        WalkingToQueue,
        WaitingInQueue,
        AtWindowWave,
        WaitingForOrder,
        LeavingHappy,
        LeavingAngry,
        LeavingDismissed
    }

    /// <summary>
    /// NavMesh-driven customer AI that wraps Person 2/Animation team's CustomerAnimator and CustomerOutfit.
    /// Walks to assigned queue slot, waves at the serving window, waits with hygiene-sensitive patience,
    /// and reacts Happy or Angry before walking to the exit.
    /// </summary>
    public class CustomerAI : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 2.2f;
        [SerializeField] float stoppingDistance = 0.18f;
        [SerializeField] float turnSpeed = 8f;
        [SerializeField] float maxLeaveSeconds = 15f;
        [Tooltip("Enable only if a custom character mesh faces -Z locally; PF_Customer faces +Z natively.")]
        [SerializeField] bool modelFacesNegativeZ = false;

        NavMeshAgent agent;
        CustomerAnimator anim;
        CustomerOutfit outfit;

        QueueManager queue;
        int slotIndex = -1;
        Vector3 targetPosition;
        bool useFallbackMove;
        bool walkingToExit;   // a served customer still stands in the queue slot while reacting
        float leaveTimer;
        Canvas reactionCanvas;
        UnityEngine.UI.Image reactionBg;
        UnityEngine.UI.Text reactionLabel;
        bool reactionLocked;

        public CustomerState State { get; private set; } = CustomerState.WalkingToQueue;
        public OrderData CurrentOrder { get; private set; }
        public bool IsWaitingForOrder => State == CustomerState.WaitingForOrder && CurrentOrder != null;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            anim = GetComponentInChildren<CustomerAnimator>();
            outfit = GetComponentInChildren<CustomerOutfit>();

            if (agent != null)
            {
                agent.speed = moveSpeed;
                agent.stoppingDistance = stoppingDistance;
                agent.angularSpeed = 360f;
                if (modelFacesNegativeZ)
                    agent.updateRotation = false;
            }
        }

        public void Initialize(QueueManager queueManager, int initialSlot, Vector3 slotPos)
        {
            queue = queueManager;
            if (outfit != null) outfit.Randomize();
            AssignQueueSlot(initialSlot, slotPos);
        }

        public void AssignQueueSlot(int newSlot, Vector3 slotPos)
        {
            if (State == CustomerState.LeavingHappy || State == CustomerState.LeavingAngry || State == CustomerState.LeavingDismissed)
                return;

            slotIndex = newSlot;
            targetPosition = slotPos;
            State = CustomerState.WalkingToQueue;
            StartMovingTo(targetPosition);
        }

        void Update()
        {
            if (useFallbackMove && (State == CustomerState.WalkingToQueue || IsLeaving()))
            {
                Vector3 toTarget = targetPosition - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > stoppingDistance * stoppingDistance)
                {
                    Vector3 step = toTarget.normalized * (moveSpeed * Time.deltaTime);
                    transform.position += step;
                    FaceDirection(toTarget);
                }
            }
            else if (modelFacesNegativeZ && agent != null && agent.isOnNavMesh && !agent.isStopped && (State == CustomerState.WalkingToQueue || IsLeaving()))
            {
                Vector3 vel = agent.desiredVelocity;
                vel.y = 0f;
                if (vel.sqrMagnitude > 0.04f)
                    FaceDirection(vel);
            }

            switch (State)
            {
                case CustomerState.WalkingToQueue:
                    if (HasArrived())
                        OnArrivedAtSlot();
                    break;

                case CustomerState.WaitingInQueue:
                    FaceWindow();
                    break;

                case CustomerState.AtWindowWave:
                    FaceWindow();
                    break;

                case CustomerState.WaitingForOrder:
                    FaceWindow();
                    TickPatience();
                    break;

                case CustomerState.LeavingHappy:
                case CustomerState.LeavingAngry:
                case CustomerState.LeavingDismissed:
                    if (walkingToExit)
                    {
                        leaveTimer += Time.deltaTime;
                        if (HasArrived() || leaveTimer >= maxLeaveSeconds)
                            Destroy(gameObject);
                    }
                    break;
            }
        }

        void StartMovingTo(Vector3 destination)
        {
            targetPosition = destination;
            anim?.Walk();

            if (agent != null && agent.isOnNavMesh)
            {
                useFallbackMove = false;
                agent.isStopped = false;
                agent.SetDestination(destination);
            }
            else
            {
                useFallbackMove = true;
            }
        }

        void StopMoving()
        {
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
            useFallbackMove = false;
        }

        bool HasArrived()
        {
            Vector3 diff = targetPosition - transform.position;
            diff.y = 0f;
            float threshold = stoppingDistance + 0.08f;

            if (!useFallbackMove && agent != null && agent.isOnNavMesh)
            {
                if (agent.pathPending) return false;
                // Guard against invalid/zero remainingDistance causing instant arrival far from destination
                if (diff.sqrMagnitude > (threshold + 0.4f) * (threshold + 0.4f)) return false;
                return agent.remainingDistance <= threshold;
            }

            return diff.sqrMagnitude <= threshold * threshold;
        }

        void OnArrivedAtSlot()
        {
            StopMoving();
            if (slotIndex == 0)
            {
                StartCoroutine(WaveAndPlaceOrderRoutine());
            }
            else
            {
                State = CustomerState.WaitingInQueue;
                anim?.IdleWait();
            }
        }

        IEnumerator WaveAndPlaceOrderRoutine()
        {
            State = CustomerState.AtWindowWave;
            float waveTime = anim != null ? anim.Wave() : 0.8f;
            yield return new WaitForSeconds(Mathf.Clamp(waveTime, 0.3f, 2f));

            if (State != CustomerState.AtWindowWave) yield break;

            CurrentOrder = OrderManager.Instance != null ? OrderManager.Instance.CreateOrderForCustomer(this) : null;
            State = CustomerState.WaitingForOrder;
            anim?.IdleWait();
        }

        void TickPatience()
        {
            if (CurrentOrder == null) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Open) return;

            float mult = HygieneManager.Instance != null ? HygieneManager.Instance.GetPatienceDrainMultiplier() : 1f;
            CurrentOrder.RemainingPatience -= Time.deltaTime * mult;

            if (!reactionLocked)
            {
                if (CurrentOrder.Patience01 < 0.30f)
                {
                    float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 10f);
                    ShowReaction("!", new Color(0.92f, 0.24f, 0.14f, 0.95f), pulse);
                }
                else
                {
                    HideReaction();
                }
            }

            if (CurrentOrder.RemainingPatience <= 0f)
            {
                var expired = CurrentOrder;
                CurrentOrder = null;
                OrderManager.Instance?.FailOrder(expired, "Pelanggan kehabisan kesabaran!");
            }
        }

        public void OnOrderServed(bool happy)
        {
            if (IsLeaving()) return;
            CurrentOrder = null;
            StartCoroutine(ReactAndLeaveRoutine(happy));
        }

        public void DismissAtDayEnd()
        {
            if (IsLeaving()) return;
            CurrentOrder = null;
            StopAllCoroutines();
            State = CustomerState.LeavingDismissed;
            Vector3 exitPos = queue != null && queue.ExitPoint != null
                ? queue.ExitPoint.position
                : transform.position + Vector3.right * 8f;
            StartMovingTo(exitPos);
            walkingToExit = true;
        }

        IEnumerator ReactAndLeaveRoutine(bool happy)
        {
            StopMoving();
            State = happy ? CustomerState.LeavingHappy : CustomerState.LeavingAngry;

            reactionLocked = true;
            if (happy)
                ShowReaction("★", new Color(0.18f, 0.72f, 0.34f, 0.96f), 1.18f);
            else
                ShowReaction("✕", new Color(0.84f, 0.16f, 0.14f, 0.96f), 1.18f);

            float reactDuration = 0.8f;
            if (anim != null)
                reactDuration = happy ? anim.Happy() : anim.Angry();

            yield return new WaitForSeconds(Mathf.Clamp(reactDuration, 0.35f, 1.4f));
            HideReaction();

            Vector3 exitPos = queue != null && queue.ExitPoint != null
                ? queue.ExitPoint.position
                : transform.position + Vector3.right * 8f;
            StartMovingTo(exitPos);
            walkingToExit = true;

            // Free the queue slot once this customer starts stepping away so Customer 2 does not overlap them
            queue?.LeaveQueue(this);
        }

        void EnsureReactionBubble()
        {
            if (reactionCanvas != null) return;
            var go = new GameObject("ReactionBubble", typeof(Canvas));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            go.transform.localScale = Vector3.one * 0.0055f;

            reactionCanvas = go.GetComponent<Canvas>();
            reactionCanvas.renderMode = RenderMode.WorldSpace;
            var rt = reactionCanvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(68f, 68f);

            var bgGo = new GameObject("Bg", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            bgGo.transform.SetParent(go.transform, false);
            var brt = bgGo.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            reactionBg = bgGo.GetComponent<UnityEngine.UI.Image>();
            var outline = bgGo.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = Color.white;
            outline.effectDistance = new Vector2(3f, -3f);

            var txtGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            txtGo.transform.SetParent(bgGo.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            reactionLabel = txtGo.GetComponent<UnityEngine.UI.Text>();
            reactionLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            reactionLabel.fontSize = 42;
            reactionLabel.fontStyle = FontStyle.Bold;
            reactionLabel.alignment = TextAnchor.MiddleCenter;
            reactionLabel.color = Color.white;
        }

        void ShowReaction(string symbol, Color bgColor, float scaleMult = 1f)
        {
            EnsureReactionBubble();
            if (reactionCanvas == null) return;
            if (!reactionCanvas.gameObject.activeSelf) reactionCanvas.gameObject.SetActive(true);
            reactionBg.color = bgColor;
            reactionLabel.text = symbol;
            reactionCanvas.transform.localScale = Vector3.one * (0.0055f * scaleMult);
            var cam = Camera.main;
            if (cam != null)
                reactionCanvas.transform.rotation = Quaternion.LookRotation(reactionCanvas.transform.position - cam.transform.position);
        }

        void HideReaction()
        {
            if (reactionCanvas != null && reactionCanvas.gameObject.activeSelf)
                reactionCanvas.gameObject.SetActive(false);
        }

        bool IsLeaving() =>
            State == CustomerState.LeavingHappy ||
            State == CustomerState.LeavingAngry ||
            State == CustomerState.LeavingDismissed;

        void FaceWindow()
        {
            if (queue == null || queue.WindowLookTarget == null) return;
            Vector3 dir = queue.WindowLookTarget.position - transform.position;
            dir.y = 0f;
            FaceDirection(dir);
        }

        void FaceDirection(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            Vector3 lookDir = modelFacesNegativeZ ? -dir : dir;
            Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }
    }
}
