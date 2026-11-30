using System.Collections.Generic;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Marks something that clutters the kitchen once used, such as an unpacked supply box (PRP-02).
    /// With a box animator it only counts while unpacked (open). Destroying or disabling it removes the clutter.
    /// </summary>
    public class ClutterItem : MonoBehaviour
    {
        [SerializeField] OpenCloseAnimator box;

        static readonly List<ClutterItem> all = new List<ClutterItem>();
        public static IReadOnlyList<ClutterItem> All => all;

        public bool IsClutter => box == null || box.IsOpen;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);
    }
}
