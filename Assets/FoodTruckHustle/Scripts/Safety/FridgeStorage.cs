using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Fridge (EQP-05). Items inside do not spoil. Interact opens or closes the door; items can only go in or
    /// out while it is open. Includes an interior fridge light and clear shelf layout so stored pieces stay
    /// bright, visible, and effortless to grab.
    /// </summary>
    public class FridgeStorage : ItemHolder, IInteractable
    {
        [SerializeField] OpenCloseAnimator door;
        [SerializeField] float shelfSpacing = 0.16f;
        [SerializeField] float itemLiftY = 0.04f;
        // Renamed from interiorLightIntensity so the old 1.8 stored in the scene stops washing out the kitchen.
        [SerializeField] float interiorLightBrightness = 0.12f;   // low: the lamp sits close to the shiny walls, which clip to white fast
        [SerializeField] float interiorLightRange = 0.6f;   // upper limit; the lamp is also kept inside the cabinet

        Light interiorLight;
        bool lastOpenState;

        public bool IsOpen => door == null || door.IsOpen;
        public OpenCloseAnimator Door => door;

        bool restoringFromSave;

        public override bool CanTake => IsOpen;
        public override bool Accepts(FoodItem item) => base.Accepts(item) && (IsOpen || restoringFromSave);

        public bool TryPlaceRestored(FoodItem item)
        {
            restoringFromSave = true;
            bool ok = TryPlace(item);
            restoringFromSave = false;
            return ok;
        }

        public string Prompt => door == null ? "" : door.IsOpen ? "Tutup kulkas" : "Buka kulkas";

        public bool CanInteract(GameObject player) => door != null;

        void Start()
        {
            EnsureInteriorLight();
            lastOpenState = IsOpen;
            SyncInteriorLight();
        }

        void Update()
        {
            bool open = IsOpen;
            if (open != lastOpenState)
            {
                lastOpenState = open;
                SyncInteriorLight();
            }
        }

        public void Interact(GameObject player)
        {
            if (!CanInteract(player)) return;
            door.Toggle();
            GameEvents.RaisePlaySfx("click");
            SyncInteriorLight();
        }

        public FoodItem PeekLast() => Items.Count > 0 ? Items[Items.Count - 1] : null;

        protected override void OnPlaced(FoodItem item)
        {
            if (item == null) return;
            // Ensure stored pieces have an active renderer and a generous collider so they are easy to see and grab
            foreach (var r in item.GetComponentsInChildren<Renderer>(true))
                r.enabled = true;

            if (item.GetComponentInChildren<Collider>(true) == null)
            {
                var col = item.gameObject.AddComponent<BoxCollider>();
                col.size = new Vector3(0.22f, 0.14f, 0.22f);
                col.center = new Vector3(0f, 0.05f, 0f);
            }
        }

        protected override void Layout()
        {
            var root = Anchor;
            bool hasWhole = false;
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i] != null && Items[i].IsWhole)
                {
                    hasWhole = true;
                    break;
                }
            }

            int cols = hasWhole ? 2 : Mathf.Max(2, Columns);
            float stepX = hasWhole ? Mathf.Max(Spacing, shelfSpacing, 0.23f) : Mathf.Max(Spacing, shelfSpacing);
            float stepZ = hasWhole ? Mathf.Max(Spacing, shelfSpacing, 0.28f) : Mathf.Max(Spacing, shelfSpacing);
            int totalRows = Mathf.CeilToInt((float)Items.Count / cols);

            for (int i = 0; i < Items.Count; i++)
            {
                var t = Items[i].transform;
                t.SetParent(root, false);
                int col = i % cols;
                int row = i / cols;
                int colsInRow = Mathf.Min(cols, Items.Count - row * cols);
                t.localPosition = new Vector3(
                    (col - (colsInRow - 1) * 0.5f) * stepX,
                    itemLiftY,
                    hasWhole ? (row - (totalRows - 1) * 0.5f) * stepZ : row * stepZ);
                t.localRotation = Quaternion.Euler(0f, (i % 2 == 0) ? 12f : -12f, 0f);
            }
        }

        void EnsureInteriorLight()
        {
            if (interiorLight != null) return;
            // The scene already has a lamp for this door (LightWhileOpen); a second light here doubled the glare.
            foreach (var lwo in FindObjectsByType<LightWhileOpen>())
                if (lwo.Target == door && lwo.Lamp != null) { interiorLight = lwo.Lamp; break; }
            if (interiorLight == null)
            {
                var lightGo = new GameObject("FridgeInteriorLight");
                lightGo.transform.SetParent(Anchor, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.28f, 0.05f);
                interiorLight = lightGo.AddComponent<Light>();
                interiorLight.color = new Color(0.86f, 0.95f, 1f, 1f);
            }
            interiorLight.range = interiorLightRange;
            interiorLight.intensity = interiorLightBrightness;
            interiorLight.shadows = LightShadows.None;
            interiorLight.type = LightType.Point;
            CenterInCabinet();
        }

        // A lamp under the fridge ceiling made a hot spot, and its long range lit the wall above and behind the fridge.
        // In the middle of the cabinet with a range just past its inner walls, it lights the whole inside and stops there.
        void CenterInCabinet()
        {
            var root = transform.parent != null ? transform.parent : transform;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r.name != "EQP-05_Fridge_Body") continue;
                interiorLight.transform.position = r.bounds.center;
                interiorLight.range = Mathf.Min(interiorLightRange, r.bounds.extents.magnitude * 0.8f);
                return;
            }
        }

        void SyncInteriorLight()
        {
            if (interiorLight != null)
                interiorLight.enabled = IsOpen;
        }
    }
}
