using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Anything with two states: fridge door, vent window, stove knob, faucet handle, trash bin,
    /// serving-window shutter, supply box (Open = unpack) and takeout box (Close = fold shut).
    /// If only one clip exists, the other direction plays that clip backwards.
    /// Every method returns the animation length in seconds so callers can wait for it.
    /// </summary>
    [RequireComponent(typeof(ClipPlayer))]
    public class OpenCloseAnimator : MonoBehaviour
    {
        [SerializeField] AnimationClip openClip;
        [SerializeField] AnimationClip closeClip;
        [SerializeField] bool startsOpen;

        [Header("Effects (optional)")]
        [Tooltip("Runs while open, e.g. stove flame, tap water.")]
        [SerializeField] ParticleSystem loopWhileOpen;
        [Tooltip("Plays once when opened, e.g. cold mist from the fridge.")]
        [SerializeField] ParticleSystem burstOnOpen;

        ClipPlayer player;

        public bool IsOpen { get; private set; }

        void Awake()
        {
            player = GetComponent<ClipPlayer>();
            IsOpen = startsOpen;
            if (openClip == null && closeClip == null)
            {
                Debug.LogError($"{name}: OpenCloseAnimator has no open or close clip.", this);
                enabled = false;
                return;
            }
            // Snap to the starting pose in Awake, so an Open() called from any Start() is never overridden.
            // Open pose = first frame of "close" (or last frame of "open"), and the reverse for closed.
            AnimationClip startClip = IsOpen ? closeClip : openClip;
            AnimationClip endClip = IsOpen ? openClip : closeClip;
            if (startClip != null) player.Pose(startClip, 0f);
            else player.Pose(endClip, endClip.length);

            if (loopWhileOpen != null)
            {
                if (IsOpen) loopWhileOpen.Play();
                else loopWhileOpen.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        public float Open()
        {
            if (IsOpen || !enabled) return 0f;
            IsOpen = true;
            if (loopWhileOpen != null) loopWhileOpen.Play();
            if (burstOnOpen != null) burstOnOpen.Play();
            return PlayDirection(openClip, closeClip);
        }

        public float Close()
        {
            if (!IsOpen || !enabled) return 0f;
            IsOpen = false;
            if (loopWhileOpen != null) loopWhileOpen.Stop(true, ParticleSystemStopBehavior.StopEmitting);   // let live particles fade
            return PlayDirection(closeClip, openClip);
        }

        public float Toggle() => IsOpen ? Close() : Open();

        // Plays `wanted`, or `other` backwards when `wanted` is missing. If the opposite motion is still
        // running (progress p < 1), start from the matching point so the object does not jump first:
        // e.g. a close that is 20% done leaves the door 80% open, so "open" starts at 80% of its clip.
        float PlayDirection(AnimationClip wanted, AnimationClip other)
        {
            float p = player.Progress;
            if (wanted != null) return player.Play(wanted, 1f, (1f - p) * wanted.length);
            return player.Play(other, -1f, p * other.length);
        }
    }
}
