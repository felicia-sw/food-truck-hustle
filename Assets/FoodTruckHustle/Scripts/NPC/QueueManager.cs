using System.Collections.Generic;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Manages customer queue slots outside the serving window.
    /// Slot 0 is the front serving position (z ~ -1.75 facing the truck).
    /// </summary>
    public class QueueManager : MonoBehaviour
    {
        public static QueueManager Instance { get; private set; }

        [SerializeField] Transform spawnPoint;
        [SerializeField] Transform exitPoint;
        [SerializeField] Transform windowLookTarget;
        [SerializeField] Transform[] queueSlots;

        readonly List<CustomerAI> queuedCustomers = new List<CustomerAI>();

        public Transform SpawnPoint => spawnPoint;
        public Transform ExitPoint => exitPoint;
        public Transform WindowLookTarget => windowLookTarget;
        public int Capacity => queueSlots != null ? queueSlots.Length : 0;
        public int Count => queuedCustomers.Count;
        public bool HasOpenSlot => queueSlots != null && queuedCustomers.Count < queueSlots.Length;
        public CustomerAI FrontCustomer => queuedCustomers.Count > 0 ? queuedCustomers[0] : null;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Configure(Transform spawn, Transform exit, Transform lookTarget, Transform[] slots)
        {
            spawnPoint = spawn;
            exitPoint = exit;
            windowLookTarget = lookTarget;
            queueSlots = slots;
        }

        public bool TryEnqueue(CustomerAI customer, out int assignedSlot)
        {
            assignedSlot = -1;
            if (customer == null || !HasOpenSlot) return false;
            if (queuedCustomers.Contains(customer)) return false;

            assignedSlot = queuedCustomers.Count;
            queuedCustomers.Add(customer);
            return true;
        }

        public Vector3 GetSlotPosition(int slotIndex)
        {
            if (queueSlots == null || queueSlots.Length == 0) return transform.position;
            int clamped = Mathf.Clamp(slotIndex, 0, queueSlots.Length - 1);
            return queueSlots[clamped] != null ? queueSlots[clamped].position : transform.position;
        }

        public void LeaveQueue(CustomerAI customer)
        {
            if (customer == null) return;
            int removedIndex = queuedCustomers.IndexOf(customer);
            if (removedIndex < 0) return;

            queuedCustomers.RemoveAt(removedIndex);

            // Advance everyone behind the departed customer by one slot
            for (int i = removedIndex; i < queuedCustomers.Count; i++)
            {
                if (queuedCustomers[i] != null)
                    queuedCustomers[i].AssignQueueSlot(i, GetSlotPosition(i));
            }
        }

        public void DismissAllCustomers()
        {
            var snapshot = new List<CustomerAI>(queuedCustomers);
            queuedCustomers.Clear();
            foreach (var c in snapshot)
            {
                if (c != null) c.DismissAtDayEnd();
            }
        }

        public void ClearAllCustomersImmediately()
        {
            var snapshot = new List<CustomerAI>(queuedCustomers);
            queuedCustomers.Clear();
            foreach (var c in snapshot)
            {
                if (c != null) Destroy(c.gameObject);
            }

            foreach (var c in FindObjectsByType<CustomerAI>())
            {
                if (c != null) Destroy(c.gameObject);
            }
        }
    }
}
