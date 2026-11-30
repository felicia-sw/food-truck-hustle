using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Periodically spawns PF_Customer during GameState.Open while QueueManager has an open slot.
    /// Dismisses remaining customers cleanly when DayEnd starts.
    /// </summary>
    public class CustomerSpawner : MonoBehaviour
    {
        [SerializeField] CustomerAI customerPrefab;
        [SerializeField] QueueManager queueManager;
        [SerializeField] float firstSpawnDelay = 2f;
        [SerializeField] float minSpawnInterval = 9f;
        [SerializeField] float maxSpawnInterval = 16f;

        float timer;
        bool spawningActive;

        void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        void Start()
        {
            if (queueManager == null) queueManager = QueueManager.Instance ?? FindFirstObjectByType<QueueManager>();
            if (GameManager.Instance != null)
                HandleGameStateChanged(GameManager.Instance.CurrentState);
        }

        void Update()
        {
            if (!spawningActive || customerPrefab == null || queueManager == null) return;
            if (!queueManager.HasOpenSlot) return;

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                SpawnOne();
                ScheduleNextSpawn();
            }
        }

        public void Configure(CustomerAI prefab, QueueManager queue)
        {
            customerPrefab = prefab;
            queueManager = queue;
        }

        void HandleGameStateChanged(GameState state)
        {
            spawningActive = state == GameState.Open;
            if (state == GameState.Open)
            {
                timer = firstSpawnDelay;
            }
            else if (state == GameState.DayEnd || state == GameState.MainMenu)
            {
                queueManager?.DismissAllCustomers();
            }
        }

        void ScheduleNextSpawn()
        {
            int day = GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;
            float daySpeedup = Mathf.Clamp((day - 1) * 0.8f, 0f, 4f);
            float min = Mathf.Max(4f, minSpawnInterval - daySpeedup);
            float max = Mathf.Max(min + 2f, maxSpawnInterval - daySpeedup);
            timer = Random.Range(min, max);
        }

        public CustomerAI SpawnOne()
        {
            if (customerPrefab == null || queueManager == null || !queueManager.HasOpenSlot)
                return null;

            Vector3 spawnPos = queueManager.SpawnPoint != null ? queueManager.SpawnPoint.position : transform.position;
            Quaternion spawnRot = queueManager.SpawnPoint != null ? queueManager.SpawnPoint.rotation : Quaternion.identity;

            var instance = Instantiate(customerPrefab, spawnPos, spawnRot);
            if (!queueManager.TryEnqueue(instance, out int slot))
            {
                Destroy(instance.gameObject);
                return null;
            }

            instance.Initialize(queueManager, slot, queueManager.GetSlotPosition(slot));
            return instance;
        }
    }
}
