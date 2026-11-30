using System;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>Short player-facing messages from the kitchen ("Tangan kotor!"). The HUD (Person 3) subscribes.</summary>
    public static class KitchenFeedback
    {
        public static event Action<string> Message;

        public static void Say(string text)
        {
            Debug.Log($"[Kitchen] {text}");
            Message?.Invoke(text);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Message = null;   // survives "Enter Play Mode" without domain reload
    }
}
