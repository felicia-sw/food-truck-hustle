using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Test-scene only: one button per animation function, so anyone can check every animation in Play mode.
    /// Not meant for the real game UI.
    /// </summary>
    public class AnimationTestPanel : MonoBehaviour
    {
        OpenCloseAnimator[] toggles;
        FryerBasketAnimator[] baskets;
        CustomerAnimator[] customers;
        ChefHandsAnimator hands;
        Vector2 scroll;

        void Start()
        {
            toggles = FindObjectsByType<OpenCloseAnimator>();
            System.Array.Sort(toggles, (a, b) => string.CompareOrdinal(a.name, b.name));
            baskets = FindObjectsByType<FryerBasketAnimator>();
            customers = FindObjectsByType<CustomerAnimator>();
            hands = FindAnyObjectByType<ChefHandsAnimator>();
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 300, Screen.height - 20), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("Panel Tes Animasi");

            foreach (var t in toggles)
                if (GUILayout.Button($"{t.name}: {(t.IsOpen ? "Close()" : "Open()")}")) t.Toggle();

            foreach (var b in baskets)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button($"{b.name}: Dip()")) b.Dip();
                if (GUILayout.Button("LiftShake()")) b.LiftShake();
                GUILayout.EndHorizontal();
            }

            foreach (var c in customers)
            {
                GUILayout.Label(c.name);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Jalan")) c.Walk();
                if (GUILayout.Button("Diam")) c.IdleWait();
                if (GUILayout.Button("Lambaikan")) c.Wave();
                if (GUILayout.Button("Senang")) c.Happy();
                if (GUILayout.Button("Marah")) c.Angry();
                GUILayout.EndHorizontal();
            }

            if (hands != null)
            {
                GUILayout.Label("Tangan Koki");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Ambil")) hands.Pickup();
                if (GUILayout.Button("Letakkan")) hands.Place();
                if (GUILayout.Button("Potong")) hands.KnifeChop();
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Penjepit")) hands.TongsGrab();
                if (GUILayout.Button("Goyang Keranjang")) hands.BasketLiftShake();
                GUILayout.EndHorizontal();
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
