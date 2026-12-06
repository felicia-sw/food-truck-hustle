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
        [SerializeField] Vector3 offset = new Vector3(0f, 8.6f, 8.2f);
        [SerializeField] float followSmooth = 5.5f;
        [SerializeField] Vector2 xClamp = new Vector2(-2.2f, 2.2f);
        [SerializeField] Vector2 zClamp = new Vector2(6.8f, 9.6f);
        [SerializeField] bool keepFullIslandWestToEast = true;

        static readonly Vector3 BoardCenter = new Vector3(0f, 0.45f, -0.1f);
        static readonly Vector3 FullIslandOffset = new Vector3(0f, 8.6f, 8.2f);

        public void SetTarget(Transform t) => target = t;

        void LateUpdate()
        {
            if (target == null) return;

            if (keepFullIslandWestToEast)
            {
                // Gentle parallax around board center from +Z side so Jakarta is West (left), Surabaya is East (right), and all 4 cities stay visible
                Vector3 focus = Vector3.Lerp(BoardCenter, target.position, 0.22f);
                focus.y = 0.45f;
                Vector3 desiredFull = focus + FullIslandOffset;
                desiredFull.x = Mathf.Clamp(desiredFull.x, -2.0f, 2.0f);
                desiredFull.z = Mathf.Clamp(desiredFull.z, 7.2f, 9.2f);
                transform.position = Vector3.Lerp(transform.position, desiredFull, followSmooth * Time.unscaledDeltaTime);
                transform.LookAt(focus);
                return;
            }

            Vector3 desired = target.position + offset;
            desired.x = Mathf.Clamp(desired.x, xClamp.x, xClamp.y);
            desired.z = Mathf.Clamp(desired.z, zClamp.x, zClamp.y);
            transform.position = Vector3.Lerp(transform.position, desired, followSmooth * Time.unscaledDeltaTime);
            transform.LookAt(target.position + new Vector3(0f, 0.25f, 0f));
        }
    }
}
