using UnityEngine;
using UnityEngine.InputSystem;

namespace FoodTruckHustle
{
    /// <summary>
    /// Keyboard sandbox helper for Scenes/Test_NPC.unity so Person 3 can test NPC spawning,
    /// order validation, hygiene penalties, truck cleanliness, DayEnd recap, and UI without Person 1 &amp; 2 prefabs.
    /// </summary>
    public class NPCTestSandboxController : MonoBehaviour
    {
        [SerializeField] CustomerSpawner spawner;
        [SerializeField] QueueManager queueManager;
        [SerializeField] ItemData wrongMenuFallback;

        bool truckCleanToggle;
        bool promptToggle;

        void Start()
        {
            if (spawner == null) spawner = FindFirstObjectByType<CustomerSpawner>();
            if (queueManager == null) queueManager = QueueManager.Instance ?? FindFirstObjectByType<QueueManager>();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame)
            {
                if (GameManager.Instance != null)
                {
                    if (GameManager.Instance.CurrentState == GameState.MainMenu)
                        GameManager.Instance.StartNewGame();
                    else if (GameManager.Instance.CurrentState == GameState.Prep)
                        GameManager.Instance.StartOpenPhase();
                    else if (GameManager.Instance.CurrentState == GameState.DayEnd)
                        GameManager.Instance.StartNextDay();
                }
            }
            else if (kb.digit2Key.wasPressedThisFrame)
            {
                spawner?.SpawnOne();
            }
            else if (kb.digit3Key.wasPressedThisFrame)
            {
                ServeFrontCustomer(correct: true, burnt: false);
            }
            else if (kb.digit4Key.wasPressedThisFrame)
            {
                ServeFrontCustomer(correct: false, burnt: true);
            }
            else if (kb.digit5Key.wasPressedThisFrame)
            {
                GameEvents.RaiseHygieneDelta(-15f, "Dummy penalti hygiene (Test_NPC)");
                KitchenFeedback.Say("Hygiene -15 (Simulasi kardus/tangan kotor)");
            }
            else if (kb.digit6Key.wasPressedThisFrame)
            {
                truckCleanToggle = !truckCleanToggle;
                GameEvents.RaiseTruckCleanlinessChanged(truckCleanToggle);
                KitchenFeedback.Say(truckCleanToggle ? "Truk dibersihkan! Tip & patience membaik." : "Truk kembali kusam.");
            }
            else if (kb.digit7Key.wasPressedThisFrame)
            {
                GameManager.Instance?.EndDay();
            }
            else if (kb.digit8Key.wasPressedThisFrame)
            {
                promptToggle = !promptToggle;
                GameEvents.RaiseInteractPromptChanged(promptToggle ? "[E] Sajikan Box Combo (Dummy Prompt)" : string.Empty, promptToggle ? 0.65f : 0f);
            }
        }

        void ServeFrontCustomer(bool correct, bool burnt)
        {
            var front = queueManager != null ? queueManager.FrontCustomer : null;
            if (front == null || !front.IsWaitingForOrder || OrderManager.Instance == null)
            {
                KitchenFeedback.Say("Belum ada customer yang menunggu pesanan di jendela.");
                return;
            }

            if (correct)
            {
                OrderManager.Instance.TryServePackagedItem(front, front.CurrentOrder.RequestedItem, FoodState.Cooked, out string msg);
                KitchenFeedback.Say(msg);
            }
            else
            {
                ItemData item = wrongMenuFallback != null ? wrongMenuFallback : front.CurrentOrder.RequestedItem;
                OrderManager.Instance.TryServePackagedItem(front, item, burnt ? FoodState.Burnt : FoodState.Cooked, out string msg);
                KitchenFeedback.Say(msg);
            }
        }

        void OnGUI()
        {
            const float w = 315f;
            const float h = 205f;
            GUI.Box(new Rect(12, Screen.height - h - 12, w, h), "Test_NPC Sandbox Controls (Person 3)");
            GUI.Label(new Rect(22, Screen.height - h + 14, w - 20, h - 20),
                "[1] Start / Open Shutter / Next Day\n" +
                "[2] Spawn 1 Customer ke Antrean\n" +
                "[3] Sajikan Pesanan BENAR (Happy + Tip)\n" +
                "[4] Sajikan Makanan GOSONG (Angry + Penalti)\n" +
                "[5] Hygiene -15%\n" +
                "[6] Toggle Eksterior Truk Bersih/Kusam\n" +
                "[7] Akhiri Hari (Daily Recap)\n" +
                "[8] Toggle Dummy Crosshair Prompt\n" +
                "[ESC] Pause / Resume");
        }
    }
}
