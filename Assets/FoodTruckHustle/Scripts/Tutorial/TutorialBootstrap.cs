using UnityEngine;
using UnityEngine.SceneManagement;

namespace FoodTruckHustle
{
    /// <summary>
    /// Adds the tutorial to the playable game scene (one with a GameManager and a first-person player) when it loads, from
    /// Resources/Tutorial/PF_Tutorial. This keeps the tutorial out of the scene files, which the team edits
    /// by hand and cannot merge.
    /// </summary>
    public static class TutorialBootstrap
    {
        public const string PrefabResourcePath = "Tutorial/PF_Tutorial";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;   // safe when domain reload is disabled
            SceneManager.sceneLoaded += HandleSceneLoaded;
            TrySpawn();
        }

        static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => TrySpawn();

        static void TrySpawn()
        {
            // Only the playable game: a GameManager AND a first-person player (sandbox scenes lack one of them).
            if (Object.FindAnyObjectByType<GameManager>() == null) return;
            if (Object.FindAnyObjectByType<PlayerFPSController>() == null) return;
            if (Object.FindAnyObjectByType<TutorialManager>() != null) return;  // already present

            var prefab = Resources.Load<GameObject>(PrefabResourcePath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Tutorial] Missing Resources/{PrefabResourcePath}. " +
                                 "Run Food Truck Hustle > Build Tutorial Prefab.");
                return;
            }
            Object.Instantiate(prefab).name = prefab.name;
        }
    }
}
