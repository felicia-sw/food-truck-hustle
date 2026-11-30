using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Serving-window shutter (ENV_Shutter) and vent glass (ENV_VentGlass). Person 3's GameManager calls
    /// OpenForBusiness when the Open state starts and CloseForBusiness at DayEnd. Both return the seconds to wait.
    /// </summary>
    public class KitchenOpenings : MonoBehaviour
    {
        [SerializeField] OpenCloseAnimator shutter;
        [SerializeField] OpenCloseAnimator ventGlass;

        public bool IsOpenForBusiness => shutter != null && shutter.IsOpen;

        public float OpenForBusiness()
        {
            float t = 0f;
            if (shutter != null) t = Mathf.Max(t, shutter.Open());
            if (ventGlass != null) t = Mathf.Max(t, ventGlass.Open());
            return t;
        }

        public float CloseForBusiness()
        {
            float t = 0f;
            if (shutter != null) t = Mathf.Max(t, shutter.Close());
            if (ventGlass != null) t = Mathf.Max(t, ventGlass.Close());
            return t;
        }

        public float Toggle() => IsOpenForBusiness ? CloseForBusiness() : OpenForBusiness();
    }
}
