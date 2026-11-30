using System;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// The chef's hands. Cutting raw chicken makes them dirty; washing at the sink cleans them.
    /// Packaging with dirty hands is blocked (cross-contamination, SDG 3 food safety).
    /// </summary>
    public static class HandHygiene
    {
        public static bool Dirty { get; private set; }
        public static event Action<bool> Changed;

        public static void MarkDirty()
        {
            if (Dirty) return;
            Dirty = true;
            Changed?.Invoke(true);
        }

        public static void Wash()
        {
            if (!Dirty) return;
            Dirty = false;
            Changed?.Invoke(false);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Dirty = false;
            Changed = null;
        }
    }
}
