using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace FoodTruckHustle
{
    /// <summary>
    /// Plays a single AnimationClip on this object without an Animator Controller.
    /// A non-looping clip holds its last frame, so "Open" stays open until "Close" is played.
    /// The graph is created on first use, so other components may call it from their own Awake.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class ClipPlayer : MonoBehaviour
    {
        PlayableGraph graph;
        AnimationPlayableOutput output;
        AnimationClipPlayable current;
        float currentSpeed;

        public AnimationClip CurrentClip { get; private set; }

        /// <summary>How far the current clip has played, 0..1 in its playing direction (1 when idle or done).</summary>
        public float Progress
        {
            get
            {
                // Stopped (posed, or a reverse that reached frame 0) counts as finished.
                if (!current.IsValid() || CurrentClip == null || CurrentClip.length <= 0f || CurrentClip.isLooping
                    || currentSpeed == 0f) return 1f;
                float t = Mathf.Clamp01((float)current.GetTime() / CurrentClip.length);
                return currentSpeed < 0f ? 1f - t : t;
            }
        }

        void EnsureGraph()
        {
            if (graph.IsValid()) return;
            var animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            graph = PlayableGraph.Create($"{name}_ClipPlayer");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            output = AnimationPlayableOutput.Create(graph, "out", animator);
        }

        /// <summary>Holds the clip at one moment (used to set the starting pose, e.g. shutter closed).</summary>
        public void Pose(AnimationClip clip, float time)
        {
            if (clip == null) return;
            Play(clip, 0f, time);
            graph.Evaluate();
        }

        /// <summary>
        /// Plays `clip` from `startTime` (default: its first frame, or its last frame when speed is negative,
        /// which plays it backwards). Returns the seconds until it finishes.
        /// </summary>
        public float Play(AnimationClip clip, float speed = 1f, float startTime = -1f)
        {
            if (clip == null) return 0f;
            EnsureGraph();
            if (current.IsValid()) current.Destroy();
            current = AnimationClipPlayable.Create(graph, clip);
            if (startTime < 0f) startTime = speed < 0f ? clip.length : 0f;
            current.SetTime(startTime);
            current.SetSpeed(speed);
            current.SetApplyFootIK(false);
            output.SetSourcePlayable(current);
            CurrentClip = clip;
            currentSpeed = speed;
            graph.Play();
            if (speed == 0f) return 0f;
            float remaining = speed > 0f ? clip.length - startTime : startTime;
            return Mathf.Max(0f, remaining) / Mathf.Abs(speed);
        }

        void Update()
        {
            // Reverse playback: stop at frame 0 instead of running into negative time.
            if (currentSpeed < 0f && current.IsValid() && current.GetTime() <= 0d)
            {
                current.SetTime(0d);
                current.SetSpeed(0d);
                currentSpeed = 0f;
            }
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
