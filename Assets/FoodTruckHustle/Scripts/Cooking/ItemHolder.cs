using System;
using System.Collections.Generic;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// A place that holds food items in a small grid: cutting board, fryer basket, pan, takeout box, fridge.
    /// Player code (Person 1) moves items with TryPlace / TakeLast; stations add their rules on top.
    /// </summary>
    public class ItemHolder : MonoBehaviour
    {
        [SerializeField] Transform anchor;          // first slot; this transform when empty
        [SerializeField] int capacity = 4;
        [SerializeField] int columns = 2;
        [SerializeField] float spacing = 0.08f;

        readonly List<FoodItem> items = new List<FoodItem>();

        public IReadOnlyList<FoodItem> Items => items;
        public int Capacity => capacity;
        public bool IsFull => items.Count >= capacity;
        public virtual bool CanTake => true;

        public event Action Changed;

        public virtual bool Accepts(FoodItem item) => item != null;

        /// <summary>Moves `item` here (taking it out of its old holder). False when full or not allowed.</summary>
        public bool TryPlace(FoodItem item)
        {
            if (item == null || IsFull || items.Contains(item) || !Accepts(item)) return false;
            if (item.Holder != null)
            {
                if (!item.Holder.CanTake) return false;
                item.Holder.Remove(item);
            }
            items.Add(item);
            item.Holder = this;
            Layout();
            OnPlaced(item);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Takes the most recently placed item out (null when empty or locked).</summary>
        public FoodItem TakeLast()
        {
            if (items.Count == 0 || !CanTake) return null;
            var item = items[items.Count - 1];
            Remove(item);
            return item;
        }

        public bool Remove(FoodItem item)
        {
            if (!items.Remove(item)) return false;
            item.Holder = null;
            item.transform.SetParent(null, true);
            Layout();
            OnRemoved(item);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Destroys every item held (used after serving or binning).</summary>
        public void DestroyAll()
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var item = items[i];
                items.RemoveAt(i);
                item.Holder = null;
                Destroy(item.gameObject);
            }
            Changed?.Invoke();
        }

        // Called by FoodItem.OnDestroy: drop the reference without touching the dying object's transform.
        internal void Forget(FoodItem item)
        {
            if (items.Remove(item)) Changed?.Invoke();
        }

        protected Transform Anchor => anchor != null ? anchor : transform;
        protected int Columns => Mathf.Max(1, columns);
        protected float Spacing => spacing;

        protected virtual void OnPlaced(FoodItem item) { }
        protected virtual void OnRemoved(FoodItem item) { }

        protected virtual void Layout()
        {
            var root = Anchor;
            int cols = Columns;
            for (int i = 0; i < items.Count; i++)
            {
                var t = items[i].transform;
                t.SetParent(root, false);
                t.localPosition = new Vector3((i % cols - (cols - 1) * 0.5f) * spacing, 0f, i / cols * spacing);
                t.localRotation = Quaternion.identity;
            }
        }
    }
}
