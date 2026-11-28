using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// The customer FBX contains every modular part (casual, chef and inspector outfits, three hairstyles).
    /// Randomize() keeps one top, one bottom and one hairstyle and tints them, until textured outfits exist.
    /// </summary>
    public class CustomerOutfit : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color[] Cloth =
        {
            new Color(.85f, .25f, .25f), new Color(.2f, .45f, .85f), new Color(.95f, .75f, .2f),
            new Color(.3f, .7f, .4f), new Color(.6f, .35f, .75f), new Color(.95f, .95f, .95f), new Color(.2f, .2f, .25f),
        };
        static readonly Color[] Skin = { new Color(.96f, .8f, .66f), new Color(.85f, .65f, .5f), new Color(.6f, .42f, .3f) };
        static readonly Color[] Hair = { new Color(.1f, .08f, .07f), new Color(.35f, .22f, .12f), new Color(.75f, .55f, .3f) };

        [SerializeField] Renderer body;
        [SerializeField] Renderer[] tops;
        [SerializeField] Renderer[] bottoms;
        [SerializeField] Renderer[] hairs;
        [SerializeField] Renderer[] alwaysHidden;   // chef + inspector parts

        void Start() => Randomize();

        public void Randomize()
        {
            foreach (var r in alwaysHidden) r.gameObject.SetActive(false);
            PickOne(tops, Cloth);
            PickOne(bottoms, Cloth);
            PickOne(hairs, Hair);
            Tint(body, Skin[Random.Range(0, Skin.Length)]);
        }

        static void PickOne(Renderer[] set, Color[] palette)
        {
            int keep = Random.Range(0, set.Length);
            for (int i = 0; i < set.Length; i++) set[i].gameObject.SetActive(i == keep);
            Tint(set[keep], palette[Random.Range(0, palette.Length)]);
        }

        static void Tint(Renderer r, Color c)
        {
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(BaseColor, c);
            r.SetPropertyBlock(block);
        }
    }
}
