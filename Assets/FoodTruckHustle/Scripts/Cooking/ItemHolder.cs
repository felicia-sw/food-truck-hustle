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
        [SerializeField] float wholeItemSpacingX = 0.24f;
        [SerializeField] float wholeItemSpacingZ = 0.28f;

        readonly List<FoodItem> items = new List<FoodItem>();

        public IReadOnlyList<FoodItem> Items => items;
        public int Capacity => capacity;
        public bool IsFull => items.Count >= capacity;
        public virtual bool CanTake => true;

        public event Action Changed;

        float itemYOffset;

        void Awake()
        {
            // Open staging counter next to the cutting board has ~0.77m x 0.50m of surface:
            // expand from the cramped 4-slot default to 12 slots (4 cols x 3 rows) and add a prep tray.
            if (GetType() == typeof(ItemHolder) && capacity <= 4)
            {
                capacity = 12;
                columns = 4;
                var col = GetComponent<BoxCollider>();
                if (col != null && col.size.x < 0.5f)
                    col.size = new Vector3(0.64f, col.size.y, Mathf.Max(col.size.z, 0.42f));
                EnsureStagingTray();
            }
        }

        void EnsureStagingTray()
        {
            if (transform.Find("StagingTray") != null)
            {
                itemYOffset = 0.015f;
                return;
            }

            var tray = new GameObject("StagingTray");
            tray.transform.SetParent(Anchor, false);
            tray.transform.localPosition = Vector3.zero;
            tray.transform.localRotation = Quaternion.identity;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var rimMat = new Material(shader);
            rimMat.SetColor("_BaseColor", new Color(0.72f, 0.75f, 0.78f, 1f));
            rimMat.SetFloat("_Metallic", 0.75f);
            rimMat.SetFloat("_Smoothness", 0.78f);

            var linerMat = new Material(shader);
            linerMat.SetColor("_BaseColor", new Color(0.94f, 0.90f, 0.82f, 1f)); // warm parchment paper liner
            linerMat.SetFloat("_Metallic", 0f);
            linerMat.SetFloat("_Smoothness", 0.15f);

            const float w = 0.62f;
            const float d = 0.42f;
            const float baseH = 0.012f;
            const float rimT = 0.014f;
            const float rimH = 0.024f;

            void MakePart(string partName, Vector3 pos, Vector3 scale, Material mat)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = partName;
                go.transform.SetParent(tray.transform, false);
                go.transform.localPosition = pos;
                go.transform.localScale = scale;
                var c = go.GetComponent<Collider>();
                if (c != null) Destroy(c);
                var r = go.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = mat;
            }

            MakePart("TrayBase", new Vector3(0f, baseH * 0.5f, 0f), new Vector3(w, baseH, d), rimMat);
            MakePart("RimFront", new Vector3(0f, rimH * 0.5f, -d * 0.5f + rimT * 0.5f), new Vector3(w, rimH, rimT), rimMat);
            MakePart("RimBack",  new Vector3(0f, rimH * 0.5f,  d * 0.5f - rimT * 0.5f), new Vector3(w, rimH, rimT), rimMat);
            MakePart("RimLeft",  new Vector3(-w * 0.5f + rimT * 0.5f, rimH * 0.5f, 0f), new Vector3(rimT, rimH, d - rimT * 2f), rimMat);
            MakePart("RimRight", new Vector3( w * 0.5f - rimT * 0.5f, rimH * 0.5f, 0f), new Vector3(rimT, rimH, d - rimT * 2f), rimMat);
            MakePart("ParchmentLiner", new Vector3(0f, baseH + 0.0015f, 0f), new Vector3(w - rimT * 2.4f, 0.003f, d - rimT * 2.4f), linerMat);

            itemYOffset = baseH + 0.003f;
        }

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

        /// <summary>Places a restored FoodItem bypassing station Accepts() rules (used by SaveSystem on load).</summary>
        public bool ForcePlaceRestored(FoodItem item)
        {
            if (item == null || IsFull || items.Contains(item)) return false;
            if (item.Holder != null) item.Holder.Remove(item);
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
            var savedScale = item.transform.localScale;
            item.transform.SetParent(null, true);
            item.transform.localScale = savedScale;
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
            int count = items.Count;
            if (count == 0) return;

            bool hasWhole = false;
            for (int i = 0; i < count; i++)
            {
                if (items[i] != null && items[i].IsWhole)
                {
                    hasWhole = true;
                    break;
                }
            }

            int cols = Mathf.Min(Columns, count);
            int totalRows = Mathf.CeilToInt((float)count / cols);

            float stepX = spacing;
            float stepZ = spacing;

            if (GetType() == typeof(ItemHolder))
            {
                // Open staging counter (0.77m x 0.50m): 4 cols x 3 rows fits cleanly with zero wing overlap
                stepX = Mathf.Max(spacing, 0.145f);
                stepZ = Mathf.Max(spacing, 0.13f);
            }
            else if (this is CuttingStation)
            {
                // Cutting board (0.40m x 0.30m): clear wing overlap while staying strictly inside the board
                stepX = Mathf.Max(spacing, 0.115f);
                stepZ = Mathf.Max(spacing, 0.135f);
            }

            if (hasWhole)
            {
                // Give whole items extra breathing room while clamping the total grid footprint
                // so multi-item / multi-row layouts never spill off the cutting board or counter.
                float maxSpanX = Mathf.Max((Columns - 1) * stepX, wholeItemSpacingX);
                int maxRows = Mathf.Max(1, Mathf.CeilToInt((float)capacity / Columns));
                float maxSpanZ = Mathf.Max((maxRows - 1) * stepZ, wholeItemSpacingZ * 0.65f);

                float desiredX = Mathf.Max(stepX, wholeItemSpacingX);
                float desiredZ = Mathf.Max(stepZ, wholeItemSpacingZ * 0.65f);

                stepX = cols > 1 ? Mathf.Min(desiredX, maxSpanX / (cols - 1)) : 0f;
                stepZ = totalRows > 1 ? Mathf.Min(desiredZ, maxSpanZ / (totalRows - 1)) : 0f;
            }

            for (int i = 0; i < count; i++)
            {
                var t = items[i].transform;
                t.SetParent(root, false);
                int row = i / cols;
                int col = i % cols;
                int colsInRow = Mathf.Min(cols, count - row * cols);
                t.localPosition = new Vector3(
                    (col - (colsInRow - 1) * 0.5f) * stepX,
                    itemYOffset,
                    (row - (totalRows - 1) * 0.5f) * stepZ);
                t.localRotation = Quaternion.identity;
            }
        }
    }
}
