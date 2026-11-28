using System.Collections;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// First-person chef hands. Each action plays once, shows the tool it needs (knife or tongs),
    /// then returns to the idle loop by itself. A new action interrupts the current one.
    /// </summary>
    public class ChefHandsAnimator : MonoBehaviour
    {
        [SerializeField] ClipPlayer player;          // on FP_Hands_Rig
        [SerializeField] AnimationClip idle;
        [SerializeField] AnimationClip pickup;
        [SerializeField] AnimationClip place;
        [SerializeField] AnimationClip knifeChop;
        [SerializeField] AnimationClip tongsGrab;
        [SerializeField] AnimationClip basketLiftShake;
        [SerializeField] GameObject knife;
        [SerializeField] GameObject tongs;

        Coroutine running;

        void Awake()
        {
            ShowTool(null);
            player.Play(idle);
        }

        public float Pickup() => Act(pickup, null);
        public float Place() => Act(place, null);
        public float KnifeChop() => Act(knifeChop, knife);
        public float TongsGrab() => Act(tongsGrab, tongs);
        /// <summary>Sync with FryerBasketAnimator.LiftShake (same 1.38 s timing).</summary>
        public float BasketLiftShake() => Act(basketLiftShake, null);

        float Act(AnimationClip clip, GameObject tool)
        {
            if (!isActiveAndEnabled) return 0f;   // coroutines cannot run on an inactive object
            if (running != null) StopCoroutine(running);
            ShowTool(tool);
            float length = player.Play(clip);
            running = StartCoroutine(BackToIdle(length));
            return length;
        }

        IEnumerator BackToIdle(float delay)
        {
            yield return new WaitForSeconds(delay);
            ShowTool(null);
            player.Play(idle);
            running = null;
        }

        void ShowTool(GameObject tool)
        {
            if (knife != null) knife.SetActive(tool == knife);
            if (tongs != null) tongs.SetActive(tool == tongs);
        }
    }
}
