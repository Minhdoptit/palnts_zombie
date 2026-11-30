using System.Collections.Generic;
using UnityEngine;

namespace OriginalLaneDefense
{
    public sealed class LaneDefenseDemo : MonoBehaviour
    {
        private const int Lanes = 5;
        private const int Columns = 7;
        private const float Left = -5f;
        private const float Bottom = -2.45f;
        private const float StepX = 1.30f;
        private const float StepY = 1.02f;

        [SerializeField] private RuntimeAnimatorController motionController;

        private sealed class Unit
        {
            public Transform Root;
            public Transform Art;
            public int Lane;
            public int Column;
            public float Health;
            public float Cooldown;
            public float Age;
            public float Pulse;
            public Animator Animator;
        }

        private sealed class Shot
        {
            public Transform Art;
            public int Lane;
        }

        private sealed class Spark
        {
            public Transform Art;
            public Vector3 Velocity;
            public float Life = 0.32f;
        }

        private readonly List<Spark> sparks = new List<Spark>();
        private readonly List<Unit> defenders = new List<Unit>();
        private readonly List<Unit> enemies = new List<Unit>();
        private readonly List<Shot> shots = new List<Shot>();
        private readonly Transform[] sweepers = new Transform[Lanes];
        private readonly bool[] sweeping = new bool[Lanes];
        private Transform stage;
        private Camera view;
        private Sprite square;
        private Sprite disc;
        private Sprite diamond;
        private int arena;
        private int energy;
        private int defeated;
        private float spawnDelay;
        private bool lost;
        private bool won;

        private void Awake()
        {
            square = MakeSprite(0);
            disc = MakeSprite(1);
            diamond = MakeSprite(2);
            view = Camera.main;
            if (view == null)
            {
                var cameraObject = new GameObject("Lane Defense Camera", typeof(Camera));
                cameraObject.transform.SetParent(transform);
                view = cameraObject.GetComponent<Camera>();
            }

            view.transform.position = new Vector3(0, 0.15f, -10);
            view.orthographic = true;
            view.clearFlags = CameraClearFlags.SolidColor;
            ResetArena(0);
        }

        private void ResetArena(int index)
        {
            if (stage != null)
            {
                stage.gameObject.SetActive(false);
                Destroy(stage.gameObject);
            }

            arena = index;
            energy = 7;
            defeated = 0;
            spawnDelay = 2;
            lost = false;
            won = false;
            defenders.Clear();
            enemies.Clear();
            shots.Clear();
            sparks.Clear();
            stage = new GameObject("Arena").transform;
            stage.SetParent(transform);
            view.backgroundColor = Palette(arena == 0 ? 0x172a22 : arena == 1 ? 0x132831 : 0x30202d);
            Piece(stage, "Arena backdrop", square, Palette(0x172032), 0, -0.35f, 13.6f, 5.5f, -4);

            for (int lane = 0; lane < Lanes; lane++)
            {
                bool water = arena == 1 && (lane == 1 || lane == 2);
                float y = LaneY(lane);
                for (int column = 0; column < Columns; column++)
                {
                    bool alternate = (column + lane) % 2 == 0;
                    int tone = water ? (alternate ? 0x246079 : 0x21556d)
                        : arena == 2 ? (alternate ? 0x815568 : 0x71485c)
                        : (alternate ? 0x426952 : 0x375c49);
                    Piece(stage, "Grid cell", square, Palette(tone), CellX(column), y, 1.25f, 0.96f, -2);
                    if (water || arena == 2)
                    {
                        Piece(stage, "Surface detail", square, Palette(water ? 0x4387a0 : 0xa47484),
                            CellX(column), y - 0.34f, 0.95f, 0.035f, -1);
                    }
                }

                var cart = Actor("Sweep rover", lane, -6.05f, out Transform art);
                Piece(art, "Chassis", square, Palette(0xf4b65c), 0, 0, 0.70f, 0.33f, 3);
                Piece(art, "Cab", square, Palette(0xffdf92), -0.12f, 0.22f, 0.30f, 0.18f, 3);
                Piece(art, "Front wheel", disc, Palette(0x252940), 0.22f, -0.19f, 0.23f, 0.23f, 4);
                Piece(art, "Back wheel", disc, Palette(0x252940), -0.24f, -0.19f, 0.23f, 0.23f, 4);
                sweepers[lane] = cart;
                sweeping[lane] = false;
            }
        }

        private void Update()
        {
            view.orthographicSize = Mathf.Max(4.25f, 7.05f / Mathf.Max(0.2f, view.aspect));
            if (lost || won)
                return;

            float delta = Time.deltaTime;
            spawnDelay -= delta;
            if (spawnDelay <= 0)
            {
                SpawnEnemy();
                spawnDelay = Mathf.Max(0.95f, 2.45f - defeated * 0.07f);
            }

            UpdateDefenders(delta);
            UpdateShots(delta);
            UpdateEnemies(delta);
            UpdateSweepers(delta);
            UpdateSparks(delta);
            won = !lost && defeated >= 24;
        }

        private void UpdateDefenders(float delta)
        {
            foreach (Unit unit in defenders)
            {
                unit.Cooldown -= delta;
                if (unit.Cooldown <= 0 && enemies.Exists(e => e.Lane == unit.Lane && e.Root.position.x > unit.Root.position.x))
                {
                    unit.Cooldown = 1.1f;
                    unit.Pulse = 0.22f;
                    Vector3 p = unit.Root.position;
                    Burst(p + new Vector3(0.38f, 0.10f), Palette(0xc6f377), 3);
                    shots.Add(new Shot
                    {
                        Lane = unit.Lane,
                        Art = Piece(stage, "Seed", disc, Palette(0xe4f987), p.x + 0.4f, p.y + 0.08f, 0.23f, 0.15f, 5)
                    });
                }

                ApplyMotion(unit, delta, false);

            }
        }

        private void UpdateShots(float delta)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                Shot shot = shots[i];
                float oldX = shot.Art.position.x;
                shot.Art.position += Vector3.right * (7f * delta);
                float newX = shot.Art.position.x;
                Unit target = null;
                foreach (Unit enemy in enemies)
                {
                    float x = enemy.Root.position.x;
                    if (enemy.Lane == shot.Lane && x + 0.27f >= oldX && x - 0.27f <= newX &&
                        (target == null || x < target.Root.position.x))
                        target = enemy;
                }

                if (target != null)
                {
                    Burst(target.Root.position + Vector3.up * 0.15f, Palette(0xffcb68), 6);
                    target.Health -= 1;
                    if (target.Health <= 0)
                        RemoveEnemy(target);
                }

                if (target != null || newX > 7.2f)
                {
                    Destroy(shot.Art.gameObject);
                    shots.RemoveAt(i);
                }
            }
        }

        private void UpdateEnemies(float delta)
        {
            foreach (Unit enemy in enemies)
            {
                float x = enemy.Root.position.x;
                Unit target = defenders.Find(d => d.Lane == enemy.Lane && Mathf.Abs(d.Root.position.x - x) < 0.63f);
                if (target == null)
                {
                    enemy.Root.position += Vector3.left * ((0.72f + defeated * 0.013f) * delta);
                }
                else
                {
                    enemy.Cooldown -= delta;
                    if (enemy.Cooldown <= 0)
                    {
                        target.Health -= 1;
                        enemy.Cooldown = 0.65f;
                        enemy.Pulse = 0.25f;
                        if (target.Health <= 0)
                        {
                            defenders.Remove(target);
                            Destroy(target.Root.gameObject);
                        }
                    }
                }

                ApplyMotion(enemy, delta, target == null);

                if (x < -5.68f && sweepers[enemy.Lane] != null)
                    sweeping[enemy.Lane] = true;
                if (x < -6.75f && sweepers[enemy.Lane] == null)
                    lost = true;
            }
        }

        private void UpdateSweepers(float delta)
        {
            for (int lane = 0; lane < Lanes; lane++)
            {
                if (!sweeping[lane] || sweepers[lane] == null)
                    continue;

                Transform cart = sweepers[lane];
                float previousX = cart.position.x;
                cart.position += Vector3.right * (9f * delta);
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    Unit unit = enemies[i];
                    float x = unit.Root.position.x;
                    if (unit.Lane == lane && x >= previousX - 0.65f && x <= cart.position.x + 0.55f)
                        RemoveEnemy(unit);
                }

                if (cart.position.x > 7.3f)
                {
                    Destroy(cart.gameObject);
                    sweepers[lane] = null;
                }
            }
        }

        private void SpawnEnemy()
        {
            int lane = Random.Range(0, Lanes);
            Transform root = Actor("Marsh zombie", lane, 6.35f, out Transform art);
            Piece(art, "Shadow", disc, Palette(0x283947), 0, -0.37f, 0.63f, 0.12f, 1);
            Piece(art, "Far boot", square, Palette(0x344154), 0.12f, -0.30f, 0.19f, 0.17f, 2);
            Piece(art, "Near boot", square, Palette(0x45566b), -0.15f, -0.30f, 0.23f, 0.17f, 3);
            Piece(art, "Overalls", square, Palette(0x5d789e), 0.02f, -0.12f, 0.42f, 0.37f, 3);
            Piece(art, "Raised arm", square, Palette(0x9bc0a3), -0.29f, -0.02f, 0.36f, 0.13f, 4);
            Piece(art, "Head", disc, Palette(0xb0ccad), -0.06f, 0.23f, 0.52f, 0.40f, 4);
            Piece(art, "Cap", disc, Palette(0x7f6f9d), 0.00f, 0.40f, 0.48f, 0.19f, 5);
            Piece(art, "Eye", disc, Palette(0xffe6a5), -0.20f, 0.25f, 0.13f, 0.13f, 5);
            Piece(art, "Pupil", disc, Palette(0x253747), -0.23f, 0.25f, 0.055f, 0.055f, 6);
            Piece(art, "Mouth", square, Palette(0x476652), -0.18f, 0.13f, 0.19f, 0.06f, 5);
            enemies.Add(new Unit { Root = root, Art = art, Lane = lane, Health = 3 + defeated / 8, Animator = AddAnimator(art) });
        }

        private void Place(int lane, int column)
        {
            if (lost || won || energy < 2 || defenders.Exists(d => d.Lane == lane && d.Column == column))
                return;

            energy -= 2;
            Transform root = Actor("Lantern bloom", lane, CellX(column), out Transform art);
            Piece(art, "Shadow", disc, Palette(0x283947), 0, -0.34f, 0.62f, 0.13f, 1);
            Piece(art, "Stem", square, Palette(0x5cb079), -0.03f, -0.11f, 0.15f, 0.43f, 3);
            Piece(art, "Left leaf", disc, Palette(0x85ce84), -0.21f, -0.23f, 0.37f, 0.15f, 4).localRotation = Quaternion.Euler(0, 0, -25);
            Piece(art, "Right leaf", disc, Palette(0x3b986d), 0.16f, -0.24f, 0.36f, 0.15f, 4).localRotation = Quaternion.Euler(0, 0, 26);
            for (int i = 0; i < 7; i++)
            {
                float angle = i * (Mathf.PI * 2 / 7);
                Piece(art, "Petal", disc, Palette(i % 2 == 0 ? 0xffbe70 : 0xffa175),
                    -0.04f + Mathf.Cos(angle) * 0.19f, 0.19f + Mathf.Sin(angle) * 0.19f, 0.22f, 0.23f, 4);
            }
            Piece(art, "Face", disc, Palette(0xffe68b), -0.04f, 0.19f, 0.36f, 0.36f, 5);
            Piece(art, "Left eye", disc, Palette(0x4c5640), -0.12f, 0.21f, 0.049f, 0.068f, 6);
            Piece(art, "Right eye", disc, Palette(0x4c5640), 0.00f, 0.21f, 0.049f, 0.068f, 6);
            Piece(art, "Seed lantern", diamond, Palette(0xc2ed82), 0.27f, 0.10f, 0.25f, 0.25f, 6);
            defenders.Add(new Unit { Root = root, Art = art, Lane = lane, Column = column, Health = 3, Animator = AddAnimator(art) });
        }

        private void RemoveEnemy(Unit enemy)
        {
            Burst(enemy.Root.position, Palette(0xa7d4b3), 11);
            enemies.Remove(enemy);
            Destroy(enemy.Root.gameObject);
            defeated++;
            energy += 2;
        }

        private void Burst(Vector3 origin, Color color, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = i * (Mathf.PI * 2 / count);
                Vector3 velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 1.35f;
                Transform art = Piece(stage, "Particle", diamond, color, origin.x, origin.y, 0.095f, 0.095f, 8);
                sparks.Add(new Spark { Art = art, Velocity = velocity });
            }
        }

        private void UpdateSparks(float delta)
        {
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark spark = sparks[i];
                spark.Life -= delta;
                if (spark.Life <= 0)
                {
                    Destroy(spark.Art.gameObject);
                    sparks.RemoveAt(i);
                    continue;
                }
                spark.Art.position += spark.Velocity * delta;
                float size = 0.095f * Mathf.Sqrt(spark.Life / 0.32f);
                spark.Art.localScale = new Vector3(size, size, 1);
            }
        }

        private void OnGUI()
        {
            if (view == null)
                return;

            const float height = 32f;
            float buttonWidth = Mathf.Min(115f, Screen.width / 4.5f);
            Rect bar = new Rect(10, 10, buttonWidth, height);
            string[] labels = { "Terrace", "Canal", "Rooftop" };
            for (int i = 0; i < labels.Length; i++)
            {
                if (GUI.Button(bar, labels[i]))
                    ResetArena(i);
                bar.x += buttonWidth + 4;
            }
            if (GUI.Button(bar, "Restart"))
                ResetArena(arena);

            GUI.Label(new Rect(12, 49, Screen.width - 24, 24),
                $"Energy {energy}    Bloom cost 2    Zombies {defeated}/24");
            GUI.Label(new Rect(12, 69, Screen.width - 24, 24), "Click an empty cell to place a lantern bloom.");

            if (lost || won)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 105, Screen.height * 0.5f - 30, 210, 60),
                    won ? "Arena secured" : "The zombies got through");
                return;
            }

            Event input = Event.current;
            if (input.type != EventType.MouseDown || input.button != 0 || input.mousePosition.y < 94)
                return;

            Vector3 world = view.ScreenToWorldPoint(
                new Vector3(input.mousePosition.x, Screen.height - input.mousePosition.y, 10));
            int lane = Mathf.RoundToInt((world.y - Bottom) / StepY);
            int column = Mathf.RoundToInt((world.x - Left) / StepX);
            if (lane >= 0 && lane < Lanes && column >= 0 && column < Columns)
            {
                Place(lane, column);
                input.Use();
            }
        }

        private Transform Actor(string label, int lane, float x, out Transform art)
        {
            var root = new GameObject(label).transform;
            root.SetParent(stage);
            root.position = new Vector3(x, LaneY(lane), 0);
            art = new GameObject("Sprite rig").transform;
            art.SetParent(root, false);
            return root;
        }

        private Animator AddAnimator(Transform art)
        {
            if (motionController == null)
                return null;

            Animator animator = art.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = motionController;
            return animator;
        }

        private static void ApplyMotion(Unit unit, float delta, bool moving)
        {
            unit.Age += delta;
            unit.Pulse = Mathf.Max(0, unit.Pulse - delta);
            if (unit.Animator != null)
            {
                unit.Animator.SetBool("Moving", moving);
                unit.Animator.SetBool("Attacking", unit.Pulse > 0);
                return;
            }

            float lift = Mathf.Sin(unit.Age * (moving ? 9f : 3f)) * (moving ? 0.065f : 0.035f);
            unit.Art.localPosition = new Vector3(unit.Pulse * 0.25f, lift, 0);
        }

        private static float CellX(int column) => Left + column * StepX;
        private static float LaneY(int lane) => Bottom + lane * StepY;
        private static Color32 Palette(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private static Transform Piece(Transform parent, string label, Sprite sprite, Color tint,
            float x, float y, float width, float height, int layer)
        {
            var renderer = new GameObject(label, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.localPosition = new Vector3(x, y, 0);
            renderer.transform.localScale = new Vector3(width, height, 1);
            renderer.sprite = sprite;
            renderer.color = tint;
            renderer.sortingOrder = layer;
            return renderer.transform;
        }

        private static Sprite MakeSprite(int shape)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs((x + 0.5f) / size * 2 - 1);
                float dy = Mathf.Abs((y + 0.5f) / size * 2 - 1);
                float distance = shape == 0 ? 0 : shape == 1 ? Mathf.Sqrt(dx * dx + dy * dy) : dx + dy;
                byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01((1 - distance) * 32f) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}

