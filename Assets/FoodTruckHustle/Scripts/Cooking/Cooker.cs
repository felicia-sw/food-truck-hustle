using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Shared heat logic for the deep fryer and the stove pan: while Heating, every held item gains heat and
    /// goes Raw/Cut -> half cooked -> Cooked -> Burnt. Burning costs hygiene and starts the smoke effect.
    /// </summary>
    public abstract class Cooker : ItemHolder, IInteractable
    {
        [SerializeField] float burntPenalty = 5f;
        [SerializeField] ParticleSystem burntSmoke;
        ParticleSystem cookedSteam;
        float sizzleTimer;

        protected abstract bool Heating { get; }
        public bool IsHeating => Heating;

        /// <summary>Where the pieces sit (fryer basket / pan); the progress bar floats above it.</summary>
        public Transform ItemsAnchor => Anchor;

        protected virtual void Start()
        {
            GiveOwnSmoke();
            EnsureCookedSteam();
            if (GetComponent<CookerProgressUI>() == null)
                gameObject.AddComponent<CookerProgressUI>();
        }

        void EnsureCookedSteam()
        {
            if (cookedSteam != null) return;
            var go = new GameObject("FX_Cooked_Steam");
            go.transform.SetParent(transform, false);
            go.transform.position = (Anchor != null ? Anchor.position : transform.position) + Vector3.up * 0.08f;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.startColor = new Color(1f, 0.98f, 0.94f, 0.38f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;

            var em = ps.emission;
            em.rateOverTime = 10f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.08f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.7f));

            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (rend != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
                if (shader != null)
                {
                    var mat = new Material(shader);
                    mat.color = new Color(1f, 0.98f, 0.94f, 0.45f);
                    rend.material = mat;
                }
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            cookedSteam = ps;
        }

        // Both fryer baskets were wired to the left basket's smoke, so the right basket smoked on the wrong side and
        // cleaning one basket stopped the other's smoke. A cooker using another cooker's smoke gets its own copy.
        void GiveOwnSmoke()
        {
            if (burntSmoke == null || burntSmoke.transform.IsChildOf(transform)) return;
            var owner = burntSmoke.GetComponentInParent<Cooker>();
            var offset = owner != null ? burntSmoke.transform.position - owner.Anchor.position : Vector3.up * 0.3f;
            burntSmoke = Instantiate(burntSmoke, Anchor.position + offset, burntSmoke.transform.rotation, transform);
            burntSmoke.name = "FX_Burnt_Smoke";
            burntSmoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public abstract string Prompt { get; }
        public abstract bool CanInteract(GameObject player);
        public abstract void Interact(GameObject player);

        public override bool Accepts(FoodItem item) =>
            base.Accepts(item) && !item.IsWhole
            && item.State != FoodState.Burnt && item.State != FoodState.Spoiled;

        protected virtual void Update()
        {
            if (GameManager.Instance != null
                && GameManager.Instance.CurrentState != GameState.Prep
                && GameManager.Instance.CurrentState != GameState.Open)
                return;

            if (!Heating)
            {
                sizzleTimer = 0f;
                return;
            }

            if (Items.Count > 0)
            {
                sizzleTimer -= Time.deltaTime;
                if (sizzleTimer <= 0f)
                {
                    sizzleTimer = 2.6f;
                    GameEvents.RaisePlaySfx("fry");
                }
            }

            for (int i = Items.Count - 1; i >= 0; i--)
            {
                var item = Items[i];
                var before = item.State;
                item.AddHeat(Time.deltaTime);
                if (item.State == before) continue;
                if (item.State == FoodState.Cooked)
                {
                    KitchenFeedback.Say($"{item.DisplayName} matang, angkat sekarang");
                    UpdateSteamState();
                }
                else if (item.State == FoodState.Burnt) OnBurnt(item);
            }
        }

        void OnBurnt(FoodItem item)
        {
            KitchenFeedback.Say($"{item.DisplayName} gosong! Buang ke tempat sampah");
            GameEvents.RaiseHygieneChanged(-burntPenalty);
            GameEvents.RaisePlaySfx("burn");
            if (burntSmoke != null && !burntSmoke.isPlaying) burntSmoke.Play();
            UpdateSteamState();
        }

        protected override void OnPlaced(FoodItem item) => UpdateSteamState();
        protected override void OnRemoved(FoodItem item)
        {
            StopSmokeIfClean();
            UpdateSteamState();
        }

        void UpdateSteamState()
        {
            if (cookedSteam == null) return;
            bool hasCooked = false;
            bool hasBurnt = false;
            foreach (var i in Items)
            {
                if (i == null) continue;
                if (i.State == FoodState.Burnt) hasBurnt = true;
                else if (i.State == FoodState.Cooked) hasCooked = true;
            }
            if (hasCooked && !hasBurnt)
            {
                if (!cookedSteam.isPlaying) cookedSteam.Play();
            }
            else if (cookedSteam.isPlaying)
            {
                cookedSteam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        protected void StopSmokeIfClean()
        {
            if (burntSmoke == null) return;
            foreach (var i in Items) if (i.State == FoodState.Burnt) return;
            burntSmoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
