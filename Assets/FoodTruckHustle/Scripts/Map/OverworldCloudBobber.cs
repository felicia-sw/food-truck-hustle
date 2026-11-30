using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>Drives gentle cloud bobbing on the Overworld Map (uses baked clip via ClipPlayer or sinusoidal fallback).</summary>
    public class OverworldCloudBobber : MonoBehaviour
    {
        [SerializeField] ClipPlayer clipPlayer;
        [SerializeField] AnimationClip cloudLoopClip;
        [SerializeField] float bobAmplitude = 0.10f;
        [SerializeField] float bobSpeed = 1.4f;

        Vector3 startPos;

        void Start()
        {
            startPos = transform.localPosition;
            if (clipPlayer != null && cloudLoopClip != null)
                clipPlayer.Play(cloudLoopClip);
        }

        void Update()
        {
            if (clipPlayer != null && cloudLoopClip != null) return;
            transform.localPosition = startPos + new Vector3(0f, Mathf.Sin(Time.unscaledTime * bobSpeed) * bobAmplitude, 0f);
        }
    }
}
