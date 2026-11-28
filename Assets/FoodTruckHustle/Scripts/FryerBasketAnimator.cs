using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>Deep-fryer basket (EQP-01): lower into the oil, then lift and shake off the oil.</summary>
    [RequireComponent(typeof(ClipPlayer))]
    public class FryerBasketAnimator : MonoBehaviour
    {
        [SerializeField] AnimationClip dipClip;
        [SerializeField] AnimationClip liftShakeClip;

        ClipPlayer player;

        void Awake()
        {
            player = GetComponent<ClipPlayer>();
            player.Pose(dipClip, 0f);   // basket starts up, on its hook
        }

        /// <summary>Lowers the basket into the oil (0.46 s).</summary>
        public float Dip() => player.Play(dipClip);

        /// <summary>Lifts the basket and shakes it (1.38 s). Sync with ChefHandsAnimator.BasketLiftShake.</summary>
        public float LiftShake() => player.Play(liftShakeClip);
    }
}
