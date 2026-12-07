using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>Deep-fryer basket (EQP-01): lower into the oil, then lift and shake off the oil.</summary>
    [RequireComponent(typeof(ClipPlayer))]
    public class FryerBasketAnimator : MonoBehaviour
    {
        [SerializeField] AnimationClip dipClip;
        [SerializeField] AnimationClip liftShakeClip;

        [Header("Height Tuning")]
        [Tooltip("Scales how high the basket rises above oil level so the player can look down into it clearly.")]
        [SerializeField, Range(0.2f, 1f)] float liftHeightScale = 0.42f;

        [Header("Effects (optional)")]
        [SerializeField] ParticleSystem splashOnDip;
        [SerializeField] ParticleSystem dripOnLift;

        ClipPlayer player;
        float downLocalY;
        bool hasDownY;

        void Awake()
        {
            player = GetComponent<ClipPlayer>();
            if (dipClip != null)
            {
                player.Pose(dipClip, dipClip.length);
                downLocalY = transform.localPosition.y;
                hasDownY = true;
            }
            player.Pose(dipClip, 0f);   // basket starts up, on its hook
            ApplyLiftScale();
        }

        void LateUpdate() => ApplyLiftScale();

        void ApplyLiftScale()
        {
            if (!hasDownY) return;
            var p = transform.localPosition;
            if (p.y > downLocalY)
            {
                p.y = downLocalY + (p.y - downLocalY) * liftHeightScale;
                transform.localPosition = p;
            }
        }

        /// <summary>Lowers the basket into the oil (0.46 s).</summary>
        public float Dip()
        {
            if (splashOnDip != null) splashOnDip.Play();
            return player.Play(dipClip);
        }

        /// <summary>Lifts the basket and shakes it (1.38 s). Sync with ChefHandsAnimator.BasketLiftShake.</summary>
        public float LiftShake()
        {
            if (dripOnLift != null) dripOnLift.Play();
            return player.Play(liftShakeClip);
        }
    }
}
