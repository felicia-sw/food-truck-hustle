using UnityEngine;
using UnityEngine.AI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Periodically spawns PF_Customer during GameState.Open while QueueManager has an open slot.
    /// Guarantees immediate arrival when the shop opens or whenever the queue becomes empty.
    /// </summary>
    public class CustomerSpawner : MonoBehaviour
    {
        [SerializeField] CustomerAI customerPrefab;
        [SerializeField] QueueManager queueManager;
        [SerializeField] float firstSpawnDelay = 0.25f;
        [SerializeField] float minSpawnInterval = 4.5f;
        [SerializeField] float maxSpawnInterval = 8f;
        [SerializeField] float earlyCloseDelaySeconds = 2f;

        float timer;
        bool spawningActive;
        int spawnedToday;
        bool earlyCloseAnnounced;
        float earlyCloseTimer;

        public int SpawnedToday => spawnedToday;

        void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnOrderCompleted += HandleOrderFinished;
            GameEvents.OnOrderFailed += HandleOrderFinished;
        }

        void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnOrderCompleted -= HandleOrderFinished;
            GameEvents.OnOrderFailed -= HandleOrderFinished;
        }

        void Start()
        {
            if (queueManager == null) queueManager = QueueManager.Instance ?? FindAnyObjectByType<QueueManager>();
            if (GameManager.Instance != null)
                HandleGameStateChanged(GameManager.Instance.CurrentState);
        }

        void Update()
        {
            if (queueManager == null)
                queueManager = QueueManager.Instance;

            if (!spawningActive && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Open)
            {
                spawningActive = true;
                timer = firstSpawnDelay;
            }

            if (!spawningActive || customerPrefab == null || queueManager == null) return;
            if (HasReachedDailyTrafficCap())
            {
                bool noCustomersLeft = queueManager.Count == 0
                    && (OrderManager.Instance == null || OrderManager.Instance.ActiveOrders.Count == 0);
                if (noCustomersLeft)
                {
                    if (!earlyCloseAnnounced)
                    {
                        earlyCloseAnnounced = true;
                        earlyCloseTimer = earlyCloseDelaySeconds;
                        KitchenFeedback.Say("Semua pembeli hari ini sudah dilayani! Menutup lapak...");
                    }

                    earlyCloseTimer -= Time.deltaTime;
                    if (earlyCloseTimer <= 0f)
                    {
                        spawningActive = false;
                        GameManager.Instance?.EndDay();
                    }
                }
                return;
            }
            if (!queueManager.HasOpenSlot) return;

            // Only fast-spawn the first customer; afterwards cap empty-queue waits proportionally to the active city's pace.
            if (queueManager.Count == 0 && spawnedToday > 0)
            {
                float cap = GetEmptyQueueCapSeconds();
                if (timer > cap)
                    timer = cap;
            }

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                SpawnOne();
                ScheduleNextSpawn();
            }
        }

        bool HasReachedDailyTrafficCap()
        {
            if (GameManager.Instance == null) return false;
            int cap = GameManager.Instance.ActiveDistrict.maxCustomersPerDay;
            return cap > 0 && spawnedToday >= cap;
        }

        public void Configure(CustomerAI prefab, QueueManager queue)
        {
            customerPrefab = prefab;
            queueManager = queue;
        }

        void HandleOrderFinished(OrderEventData _)
        {
            if (!spawningActive || HasReachedDailyTrafficCap()) return;
            // Keep city pacing intact; only cap long empty-queue waits proportionally.
            if (queueManager != null && queueManager.Count == 0)
                timer = Mathf.Min(timer, GetEmptyQueueCapSeconds());
        }

        void HandleGameStateChanged(GameState state)
        {
            spawningActive = state == GameState.Open;
            if (state != GameState.Open)
            {
                earlyCloseAnnounced = false;
                earlyCloseTimer = 0f;
            }
            if (state == GameState.Prep || state == GameState.MainMenu)
            {
                spawnedToday = 0;
            }
            if (state == GameState.Open)
            {
                if (queueManager == null || queueManager.Count == 0)
                    timer = firstSpawnDelay;
            }
            else if (state == GameState.Prep || state == GameState.DayEnd || state == GameState.DayFailed || state == GameState.MainMenu)
            {
                queueManager?.DismissAllCustomers();
            }
        }

        float GetScaledDistrictInterval()
        {
            float districtInterval = GameManager.Instance != null
                ? GameManager.Instance.ActiveDistrict.orderSpawnIntervalSeconds
                : 0f;

            if (districtInterval <= 1f) return 0f;

            // Scale city spawn interval proportionally to the active shift duration (reference 300s)
            var cycle = FindAnyObjectByType<DayNightCycle>();
            float scale = (cycle != null && cycle.DayLengthSeconds > 30f)
                ? Mathf.Clamp(cycle.DayLengthSeconds / 300f, 0.45f, 1.25f)
                : 1f;
            return districtInterval * scale;
        }

        float GetEmptyQueueCapSeconds()
        {
            float scaled = GetScaledDistrictInterval();
            if (scaled > 0f)
                return Mathf.Clamp(scaled * 0.35f, 2.5f, 10f);
            return Mathf.Clamp(minSpawnInterval * 0.5f, 2f, 4f);
        }

        void ScheduleNextSpawn()
        {
            float scaled = GetScaledDistrictInterval();
            if (scaled > 0f)
            {
                timer = Random.Range(scaled * 0.78f, scaled * 1.15f);
                return;
            }

            int day = GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;
            float daySpeedup = Mathf.Clamp((day - 1) * 0.6f, 0f, 2.5f);
            float min = Mathf.Max(2.5f, minSpawnInterval - daySpeedup);
            float max = Mathf.Max(min + 1.5f, maxSpawnInterval - daySpeedup);
            timer = Random.Range(min, max);
        }

        public CustomerAI SpawnOne()
        {
            if (customerPrefab == null || queueManager == null || !queueManager.HasOpenSlot)
                return null;
            if (HasReachedDailyTrafficCap())
                return null;

            Vector3 spawnPos = queueManager.SpawnPoint != null ? queueManager.SpawnPoint.position : transform.position;
            if (NavMesh.SamplePosition(spawnPos, out NavMeshHit navHit, 2.5f, NavMesh.AllAreas))
                spawnPos = navHit.position;

            Quaternion spawnRot = queueManager.SpawnPoint != null ? queueManager.SpawnPoint.rotation : Quaternion.identity;

            var instance = Instantiate(customerPrefab, spawnPos, spawnRot);
            if (!queueManager.TryEnqueue(instance, out int slot))
            {
                Destroy(instance.gameObject);
                return null;
            }

            spawnedToday++;
            instance.Initialize(queueManager, slot, queueManager.GetSlotPosition(slot));
            return instance;
        }
    }
}
