using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>Deep-fryer basket (EQP-01): lower into the oil, then lift and shake off the oil.</summary>
    [RequireComponent(typeof(ClipPlayer))]
    public class FryerBasketAnimator : MonoBehaviour
    {
        [SerializeField] AnimationClip dipClip;
        [SerializeField] AnimationClip liftShakeClip;

        [Header("Effects (optional)")]
        [SerializeField] ParticleSystem splashOnDip;
        [SerializeField] ParticleSystem dripOnLift;

        ClipPlayer player;

        void Awake()
        {
            player = GetComponent<ClipPlayer>();
            player.Pose(dipClip, 0f);   // basket starts up, on its hook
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
