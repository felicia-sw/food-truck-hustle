using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FoodTruckHustle
{
    /// <summary>
    /// Spawns charming voxel vehicles (sedans, vans/angkot, scooters with riders) on both lanes of the street
    /// and casual pedestrians strolling along the far sidewalk so the view outside the serving window feels alive.
    /// Auto-bootstraps in any scene containing "Street_Ground" so no manual scene wiring is required.
    /// </summary>
    public class AmbientStreetTraffic : MonoBehaviour
    {
        const float RoadY = -0.10f;
        const float NearLaneZ = -6.0f;      // moves Left -> Right (+X)
        const float FarLaneZ = -9.6f;       // moves Right -> Left (-X)
        const float FarSidewalkZ = -11.85f; // pedestrians strolling both ways
        const float SpawnExtentX = 24f;

        struct Mover
        {
            public Transform root;
            public float dir;          // +1 or -1 along X
            public float speed;
            public float baseY;
            public float phase;
            public bool isPedestrian;
            public Transform[] limbs;  // [legL, legR, armL, armR] for pedestrians, or wheels for vehicles
        }

        readonly List<Mover> activeVehicles = new List<Mover>();
        readonly List<Mover> activePedestrians = new List<Mover>();
        readonly Dictionary<Color, Material> matCache = new Dictionary<Color, Material>();

        Shader cachedShader;
        float nextVehicleTimer;
        float nextPedTimer;

        static bool hookRegistered;

        static readonly Color[] VehiclePalette =
        {
            new Color(0.84f, 0.24f, 0.20f), // chili red
            new Color(0.18f, 0.58f, 0.56f), // mint teal
            new Color(0.95f, 0.72f, 0.16f), // taxi/mustard yellow
            new Color(0.24f, 0.42f, 0.72f), // angkot blue
            new Color(0.92f, 0.90f, 0.84f), // warm white
            new Color(0.32f, 0.64f, 0.34f), // street green
            new Color(0.88f, 0.46f, 0.16f), // sunset orange
        };

        static readonly Color[] ShirtPalette =
        {
            new Color(0.86f, 0.30f, 0.26f),
            new Color(0.22f, 0.52f, 0.78f),
            new Color(0.94f, 0.76f, 0.22f),
            new Color(0.28f, 0.66f, 0.46f),
            new Color(0.76f, 0.42f, 0.68f),
            new Color(0.92f, 0.92f, 0.90f),
            new Color(0.28f, 0.30f, 0.36f),
        };

        static readonly Color[] PantsPalette =
        {
            new Color(0.18f, 0.24f, 0.36f), // denim
            new Color(0.22f, 0.20f, 0.19f), // charcoal
            new Color(0.56f, 0.48f, 0.38f), // khaki
            new Color(0.14f, 0.16f, 0.20f), // dark navy
        };

        static readonly Color[] SkinPalette =
        {
            new Color(0.88f, 0.70f, 0.54f),
            new Color(0.78f, 0.58f, 0.42f),
            new Color(0.94f, 0.78f, 0.64f),
            new Color(0.66f, 0.46f, 0.32f),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => hookRegistered = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void RegisterHook()
        {
            if (hookRegistered) return;
            hookRegistered = true;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            TrySpawnInActiveScene();
        }

        static void HandleSceneLoaded(Scene _, LoadSceneMode __) => TrySpawnInActiveScene();

        static void TrySpawnInActiveScene()
        {
            if (GameObject.Find("Street_Ground") == null) return;
            if (FindAnyObjectByType<AmbientStreetTraffic>() != null) return;
            var go = new GameObject("AmbientStreetTraffic");
            go.AddComponent<AmbientStreetTraffic>();
        }

        void Awake()
        {
            cachedShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        }

        void Start()
        {
            // Seed a couple of initial passersby & one vehicle so the street feels alive right away
            SpawnPedestrian(initialX: Random.Range(-10f, -3f), dir: 1f);
            SpawnPedestrian(initialX: Random.Range(4f, 11f), dir: -1f);
            SpawnVehicle(initialX: Random.Range(-14f, -8f), nearLane: true);

            nextVehicleTimer = Random.Range(2.5f, 5.0f);
            nextPedTimer = Random.Range(2.2f, 4.5f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            nextVehicleTimer -= dt;
            if (nextVehicleTimer <= 0f)
            {
                if (activeVehicles.Count < 4)
                {
                    bool nearLane = Random.value > 0.5f;
                    if (IsLaneClearAtSpawn(nearLane))
                        SpawnVehicle(null, nearLane);
                }
                nextVehicleTimer = Random.Range(3.2f, 7.0f);
            }

            nextPedTimer -= dt;
            if (nextPedTimer <= 0f)
            {
                if (activePedestrians.Count < 6)
                    SpawnPedestrian(null, Random.value > 0.5f ? 1f : -1f);
                nextPedTimer = Random.Range(2.6f, 5.8f);
            }

            TickMovers(activeVehicles, dt);
            TickMovers(activePedestrians, dt);
        }

        bool IsLaneClearAtSpawn(bool nearLane)
        {
            float spawnX = nearLane ? -SpawnExtentX : SpawnExtentX;
            float laneZ = nearLane ? NearLaneZ : FarLaneZ;
            for (int i = 0; i < activeVehicles.Count; i++)
            {
                var r = activeVehicles[i].root;
                if (r == null) continue;
                if (Mathf.Abs(r.position.z - laneZ) < 1.2f && Mathf.Abs(r.position.x - spawnX) < 8.5f)
                    return false;
            }
            return true;
        }

        void TickMovers(List<Mover> list, float dt)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var m = list[i];
                if (m.root == null) { list.RemoveAt(i); continue; }

                m.phase += dt * m.speed;
                Vector3 pos = m.root.position;
                pos.x += m.dir * m.speed * dt;

                if (m.isPedestrian)
                {
                    float swing = Mathf.Sin(m.phase * 4.4f);
                    pos.y = m.baseY + Mathf.Abs(swing) * 0.035f;
                    if (m.limbs != null && m.limbs.Length >= 4)
                    {
                        float legAngle = swing * 28f;
                        float armAngle = -swing * 22f;
                        if (m.limbs[0] != null) m.limbs[0].localRotation = Quaternion.Euler(legAngle, 0f, 0f);
                        if (m.limbs[1] != null) m.limbs[1].localRotation = Quaternion.Euler(-legAngle, 0f, 0f);
                        if (m.limbs[2] != null) m.limbs[2].localRotation = Quaternion.Euler(armAngle, 0f, 0f);
                        if (m.limbs[3] != null) m.limbs[3].localRotation = Quaternion.Euler(-armAngle, 0f, 0f);
                    }
                }
                else
                {
                    // Subtle engine/road suspension bounce
                    pos.y = m.baseY + Mathf.Sin(m.phase * 7.5f) * 0.012f;
                }

                m.root.position = pos;
                list[i] = m;

                if ((m.dir > 0f && pos.x > SpawnExtentX + 2f) || (m.dir < 0f && pos.x < -SpawnExtentX - 2f))
                {
                    Destroy(m.root.gameObject);
                    list.RemoveAt(i);
                }
            }
        }

        void SpawnVehicle(float? initialX, bool nearLane)
        {
            float dir = nearLane ? 1f : -1f;
            float x = initialX ?? (nearLane ? -SpawnExtentX : SpawnExtentX);
            float z = nearLane ? NearLaneZ : FarLaneZ;

            int kind = Random.Range(0, 3); // 0 = Sedan, 1 = Van/Angkot, 2 = Scooter + Rider
            Color bodyColor = VehiclePalette[Random.Range(0, VehiclePalette.Length)];

            var root = new GameObject($"AmbientVehicle_{kind}").transform;
            root.SetParent(transform, false);
            root.position = new Vector3(x, RoadY, z);
            root.rotation = Quaternion.Euler(0f, dir > 0f ? 90f : -90f, 0f);

            float speed;
            if (kind == 0)
            {
                BuildVoxelSedan(root, bodyColor);
                speed = Random.Range(5.4f, 7.4f);
            }
            else if (kind == 1)
            {
                BuildVoxelVan(root, bodyColor);
                speed = Random.Range(4.4f, 6.0f);
            }
            else
            {
                BuildVoxelScooter(root, bodyColor);
                speed = Random.Range(5.8f, 8.0f);
            }

            activeVehicles.Add(new Mover
            {
                root = root,
                dir = dir,
                speed = speed,
                baseY = RoadY,
                phase = Random.Range(0f, 6f),
                isPedestrian = false
            });
        }

        void SpawnPedestrian(float? initialX, float dir)
        {
            float x = initialX ?? (dir > 0f ? -SpawnExtentX : SpawnExtentX);
            float z = FarSidewalkZ + Random.Range(-0.22f, 0.22f);

            var root = new GameObject("AmbientPedestrian").transform;
            root.SetParent(transform, false);
            root.position = new Vector3(x, RoadY, z);
            root.rotation = Quaternion.Euler(0f, dir > 0f ? 90f : -90f, 0f);

            var limbs = BuildVoxelPedestrian(root);

            activePedestrians.Add(new Mover
            {
                root = root,
                dir = dir,
                speed = Random.Range(1.25f, 1.85f),
                baseY = RoadY,
                phase = Random.Range(0f, 6f),
                isPedestrian = true,
                limbs = limbs
            });
        }

        // =========================================================================
        // Voxel Vehicle & Pedestrian Builders (matches low-poly/voxel game aesthetic)
        // =========================================================================

        void BuildVoxelSedan(Transform root, Color bodyCol)
        {
            Color dark = new Color(0.14f, 0.15f, 0.17f);
            Color glass = new Color(0.24f, 0.34f, 0.44f);
            Color head = new Color(1.00f, 0.94f, 0.70f);
            Color tail = new Color(0.90f, 0.16f, 0.14f);

            // Lower chassis
            AddBox(root, "Body", new Vector3(0f, 0.56f, 0f), new Vector3(1.58f, 0.56f, 3.25f), bodyCol);
            // Upper cabin
            AddBox(root, "Cabin", new Vector3(0f, 1.06f, -0.14f), new Vector3(1.38f, 0.50f, 1.65f), bodyCol);
            // Windshield + rear/side glass band
            AddBox(root, "Glass", new Vector3(0f, 1.06f, -0.14f), new Vector3(1.42f, 0.36f, 1.48f), glass);
            // Bumpers
            AddBox(root, "BumperF", new Vector3(0f, 0.34f, 1.64f), new Vector3(1.62f, 0.18f, 0.14f), dark);
            AddBox(root, "BumperR", new Vector3(0f, 0.34f, -1.64f), new Vector3(1.62f, 0.18f, 0.14f), dark);
            // Lights
            AddBox(root, "HeadL", new Vector3(-0.52f, 0.58f, 1.64f), new Vector3(0.30f, 0.16f, 0.06f), head);
            AddBox(root, "HeadR", new Vector3(0.52f, 0.58f, 1.64f), new Vector3(0.30f, 0.16f, 0.06f), head);
            AddBox(root, "TailL", new Vector3(-0.52f, 0.58f, -1.64f), new Vector3(0.30f, 0.16f, 0.06f), tail);
            AddBox(root, "TailR", new Vector3(0.52f, 0.58f, -1.64f), new Vector3(0.30f, 0.16f, 0.06f), tail);
            // 4 Wheels
            AddBox(root, "WheelFL", new Vector3(-0.78f, 0.28f, 0.98f), new Vector3(0.24f, 0.56f, 0.56f), dark);
            AddBox(root, "WheelFR", new Vector3(0.78f, 0.28f, 0.98f), new Vector3(0.24f, 0.56f, 0.56f), dark);
            AddBox(root, "WheelRL", new Vector3(-0.78f, 0.28f, -0.98f), new Vector3(0.24f, 0.56f, 0.56f), dark);
            AddBox(root, "WheelRR", new Vector3(0.78f, 0.28f, -0.98f), new Vector3(0.24f, 0.56f, 0.56f), dark);
        }

        void BuildVoxelVan(Transform root, Color bodyCol)
        {
            Color dark = new Color(0.14f, 0.15f, 0.17f);
            Color glass = new Color(0.24f, 0.34f, 0.44f);
            Color stripe = new Color(0.96f, 0.94f, 0.88f);
            Color head = new Color(1.00f, 0.94f, 0.70f);
            Color tail = new Color(0.90f, 0.16f, 0.14f);

            AddBox(root, "VanBody", new Vector3(0f, 0.96f, 0f), new Vector3(1.64f, 1.32f, 3.50f), bodyCol);
            AddBox(root, "Stripe", new Vector3(0f, 0.74f, 0f), new Vector3(1.68f, 0.18f, 3.52f), stripe);
            AddBox(root, "Windshield", new Vector3(0f, 1.24f, 1.75f), new Vector3(1.42f, 0.46f, 0.06f), glass);
            AddBox(root, "SideWin", new Vector3(0f, 1.24f, -0.15f), new Vector3(1.68f, 0.42f, 2.55f), glass);
            AddBox(root, "HeadL", new Vector3(-0.56f, 0.56f, 1.76f), new Vector3(0.28f, 0.16f, 0.06f), head);
            AddBox(root, "HeadR", new Vector3(0.56f, 0.56f, 1.76f), new Vector3(0.28f, 0.16f, 0.06f), head);
            AddBox(root, "TailL", new Vector3(-0.56f, 0.56f, -1.76f), new Vector3(0.28f, 0.16f, 0.06f), tail);
            AddBox(root, "TailR", new Vector3(0.56f, 0.56f, -1.76f), new Vector3(0.28f, 0.16f, 0.06f), tail);
            AddBox(root, "WheelFL", new Vector3(-0.80f, 0.30f, 1.08f), new Vector3(0.26f, 0.60f, 0.60f), dark);
            AddBox(root, "WheelFR", new Vector3(0.80f, 0.30f, 1.08f), new Vector3(0.26f, 0.60f, 0.60f), dark);
            AddBox(root, "WheelRL", new Vector3(-0.80f, 0.30f, -1.08f), new Vector3(0.26f, 0.60f, 0.60f), dark);
            AddBox(root, "WheelRR", new Vector3(0.80f, 0.30f, -1.08f), new Vector3(0.26f, 0.60f, 0.60f), dark);
        }

        void BuildVoxelScooter(Transform root, Color bodyCol)
        {
            Color dark = new Color(0.14f, 0.15f, 0.17f);
            Color head = new Color(1.00f, 0.94f, 0.72f);
            Color jacket = ShirtPalette[Random.Range(0, ShirtPalette.Length)];
            Color helmet = VehiclePalette[Random.Range(0, VehiclePalette.Length)];

            // Scooter body & handlebars
            AddBox(root, "Deck", new Vector3(0f, 0.34f, 0f), new Vector3(0.46f, 0.24f, 1.42f), bodyCol);
            AddBox(root, "FrontShield", new Vector3(0f, 0.72f, 0.54f), new Vector3(0.48f, 0.62f, 0.22f), bodyCol);
            AddBox(root, "Handlebar", new Vector3(0f, 1.04f, 0.50f), new Vector3(0.76f, 0.08f, 0.08f), dark);
            AddBox(root, "Headlight", new Vector3(0f, 0.92f, 0.66f), new Vector3(0.20f, 0.16f, 0.06f), head);
            AddBox(root, "Seat", new Vector3(0f, 0.62f, -0.22f), new Vector3(0.40f, 0.16f, 0.66f), dark);
            AddBox(root, "WheelF", new Vector3(0f, 0.22f, 0.56f), new Vector3(0.16f, 0.44f, 0.44f), dark);
            AddBox(root, "WheelR", new Vector3(0f, 0.22f, -0.56f), new Vector3(0.16f, 0.44f, 0.44f), dark);
            // Rider
            AddBox(root, "RiderTorso", new Vector3(0f, 1.02f, -0.14f), new Vector3(0.42f, 0.54f, 0.28f), jacket);
            AddBox(root, "RiderHelmet", new Vector3(0f, 1.46f, -0.10f), new Vector3(0.34f, 0.34f, 0.34f), helmet);
            AddBox(root, "Visor", new Vector3(0f, 1.44f, 0.08f), new Vector3(0.28f, 0.14f, 0.06f), dark);
        }

        Transform[] BuildVoxelPedestrian(Transform root)
        {
            Color skin = SkinPalette[Random.Range(0, SkinPalette.Length)];
            Color shirt = ShirtPalette[Random.Range(0, ShirtPalette.Length)];
            Color pants = PantsPalette[Random.Range(0, PantsPalette.Length)];
            Color hair = new Color(0.14f, 0.11f, 0.09f);

            // Legs pivoted at hip
            var legL = new GameObject("LegL").transform;
            legL.SetParent(root, false);
            legL.localPosition = new Vector3(-0.11f, 0.68f, 0f);
            AddBox(legL, "Mesh", new Vector3(0f, -0.34f, 0f), new Vector3(0.18f, 0.68f, 0.20f), pants);

            var legR = new GameObject("LegR").transform;
            legR.SetParent(root, false);
            legR.localPosition = new Vector3(0.11f, 0.68f, 0f);
            AddBox(legR, "Mesh", new Vector3(0f, -0.34f, 0f), new Vector3(0.18f, 0.68f, 0.20f), pants);

            // Torso & head
            AddBox(root, "Torso", new Vector3(0f, 0.98f, 0f), new Vector3(0.44f, 0.58f, 0.24f), shirt);
            AddBox(root, "Head", new Vector3(0f, 1.44f, 0f), new Vector3(0.32f, 0.32f, 0.32f), skin);
            AddBox(root, "Hair", new Vector3(0f, 1.56f, -0.02f), new Vector3(0.34f, 0.12f, 0.34f), hair);

            // Arms pivoted at shoulder
            var armL = new GameObject("ArmL").transform;
            armL.SetParent(root, false);
            armL.localPosition = new Vector3(-0.30f, 1.22f, 0f);
            AddBox(armL, "Mesh", new Vector3(0f, -0.26f, 0f), new Vector3(0.14f, 0.52f, 0.16f), shirt);

            var armR = new GameObject("ArmR").transform;
            armR.SetParent(root, false);
            armR.localPosition = new Vector3(0.30f, 1.22f, 0f);
            AddBox(armR, "Mesh", new Vector3(0f, -0.26f, 0f), new Vector3(0.14f, 0.52f, 0.16f), shirt);

            // Optional backpack for extra street variety
            if (Random.value > 0.55f)
                AddBox(root, "Backpack", new Vector3(0f, 1.00f, -0.18f), new Vector3(0.32f, 0.40f, 0.14f), PantsPalette[Random.Range(0, PantsPalette.Length)]);

            return new[] { legL, legR, armL, armR };
        }

        void AddBox(Transform parent, string partName, Vector3 localPos, Vector3 size, Color col)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = partName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            var colComp = go.GetComponent<Collider>();
            if (colComp != null) Destroy(colComp);
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = GetMat(col);
        }

        Material GetMat(Color col)
        {
            if (matCache.TryGetValue(col, out var existing) && existing != null)
                return existing;
            var m = new Material(cachedShader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            else m.color = col;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.22f);
            matCache[col] = m;
            return m;
        }
    }
}
