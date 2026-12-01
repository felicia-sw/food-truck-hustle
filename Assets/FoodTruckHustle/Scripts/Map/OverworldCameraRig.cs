using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Overcooked-style 48-degree tabletop overhead follow camera with smooth damping
    /// and board-edge clamping so the wooden frame always stays neatly framed.
    /// </summary>
    public class OverworldCameraRig : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] Vector3 offset = new Vector3(0f, 6.2f, -5.8f);
        [SerializeField] float followSmooth = 5.5f;
        [SerializeField] Vector2 xClamp = new Vector2(-4.5f, 4.5f);
        [SerializeField] Vector2 zClamp = new Vector2(-7.5f, -3.5f);

        public void SetTarget(Transform t) => target = t;

        void LateUpdate()
        {
            if (target == null) return;
            Vector3 desired = target.position + offset;
            desired.x = Mathf.Clamp(desired.x, xClamp.x, xClamp.y);
            desired.z = Mathf.Clamp(desired.z, zClamp.x, zClamp.y);
            transform.position = Vector3.Lerp(transform.position, desired, followSmooth * Time.unscaledDeltaTime);
            transform.LookAt(target.position + new Vector3(0f, 0.25f, 0f));
        }
    }
}
