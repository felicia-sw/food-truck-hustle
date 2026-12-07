using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>Turns a lamp on while an OpenCloseAnimator is open, e.g. the fridge interior light (EQP-05).</summary>
    public class LightWhileOpen : MonoBehaviour
    {
        [SerializeField] OpenCloseAnimator target;
        [SerializeField] Light lamp;

        public OpenCloseAnimator Target => target;
        public Light Lamp => lamp;

        void Update()
        {
            if (target != null && lamp != null) lamp.enabled = target.IsOpen;
        }
    }
}
