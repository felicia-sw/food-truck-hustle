using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Customer body animations (CHR_Rig). Walk and IdleWait loop; Wave, Happy and Angry play once
    /// and hold their last frame. Moving the customer around is the caller's job.
    /// </summary>
    [RequireComponent(typeof(ClipPlayer))]
    public class CustomerAnimator : MonoBehaviour
    {
        [SerializeField] AnimationClip walk;
        [SerializeField] AnimationClip idleWait;
        [SerializeField] AnimationClip wave;
        [SerializeField] AnimationClip happy;
        [SerializeField] AnimationClip angry;

        ClipPlayer player;

        void Awake()
        {
            player = GetComponent<ClipPlayer>();
            IdleWait();
        }

        public float Walk() => player.Play(walk);
        public float IdleWait() => player.Play(idleWait);
        public float Wave() => player.Play(wave);
        public float Happy() => player.Play(happy);
        public float Angry() => player.Play(angry);
    }
}
