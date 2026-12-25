using UnityEngine;

namespace TarlaKafe.World
{
    /// <summary>Decorative pieces assembled in code: textured ground, barn, windmill, pond, flowers and animals.</summary>
    public static class Scenery
    {
        private static readonly Color Wood = new Color(0.72f, 0.47f, 0.27f);
        private static readonly Color White = new Color(0.98f, 0.95f, 0.88f);
        private static readonly Color BarnRed = new Color(0.86f, 0.27f, 0.20f);
        private static readonly Color Roof = new Color(0.45f, 0.24f, 0.20f);
        private static readonly Color Straw = new Color(0.96f, 0.76f, 0.28f);
        private static readonly Color Stone = new Color(0.72f, 0.70f, 0.66f);

        // ---------- textures ----------

        /// <summary>Seamless mottled texture between two colours.</summary>
        public static Texture2D Mottled(Color a, Color b, int seed, int size = 256)
        {
            var texture = NewTexture(size);
            var pixels = new Color[size * size];
            var rng = new System.Random(seed);
            var coarse = Lattice(rng, 6);
            var fine = Lattice(rng, 24);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float n = Sample(coarse, u, v) * 0.65f + Sample(fine, u, v) * 0.35f;
                    pixels[y * size + x] = Color.Lerp(a, b, Mathf.SmoothStep(0f, 1f, (n - 0.3f) * 2.2f));
                }
            }
            // Short blades sprinkled on top.
            for (int i = 0; i < size * 2; i++)
            {
                int x = rng.Next(size), y = rng.Next(size);
                var tone = Color.Lerp(a, b, (float)rng.NextDouble()) * (rng.Next(2) == 0 ? 1.12f : 0.88f);
                tone.a = 1f;
                for (int k = 0; k < 4; k++) pixels[((y + k) % size) * size + x] = tone;
            }
            texture.SetPixels(pixels);
            texture.Apply(true);
            return texture;
        }

        /// <summary>Wooden floor boards.</summary>
        public static Texture2D Planks(Color baseColor, int seed, int size = 256)
        {
            var texture = NewTexture(size);
            var pixels = new Color[size * size];
            var rng = new System.Random(seed);
            const int rows = 8;
            int rowHeight = size / rows;
            for (int row = 0; row < rows; row++)
            {
                int joint = rng.Next(size);
                float first = 0.9f + (float)rng.NextDouble() * 0.18f, second = 0.9f + (float)rng.NextDouble() * 0.18f;
                for (int y = 0; y < rowHeight; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float tone = (x - joint + size) % size < size / 2 ? first : second;
                        tone += Mathf.Sin(x * 0.09f + row * 7f + Mathf.Sin(y * 0.5f)) * 0.025f;
                        if (y < 2 || (x - joint + size) % (size / 2) < 2) tone *= 0.72f;
                        var c = baseColor * tone;
                        c.a = 1f;
                        pixels[(row * rowHeight + y) * size + x] = c;
                    }
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(true);
            return texture;
        }

        private static Texture2D NewTexture(int size) => new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 4
        };

        private static float[,] Lattice(System.Random rng, int cells)
        {
            var values = new float[cells, cells];
            for (int x = 0; x < cells; x++)
                for (int y = 0; y < cells; y++) values[x, y] = (float)rng.NextDouble();
            return values;
        }

        private static float Sample(float[,] lattice, float u, float v)
        {
            int n = lattice.GetLength(0);
            float x = u * n, y = v * n;
            int x0 = (int)x, y0 = (int)y;
            float tx = Mathf.SmoothStep(0f, 1f, x - x0), ty = Mathf.SmoothStep(0f, 1f, y - y0);
            float a = Mathf.Lerp(lattice[x0 % n, y0 % n], lattice[(x0 + 1) % n, y0 % n], tx);
            float b = Mathf.Lerp(lattice[x0 % n, (y0 + 1) % n], lattice[(x0 + 1) % n, (y0 + 1) % n], tx);
            return Mathf.Lerp(a, b, ty);
        }

        public static void Ground(Transform root, float size)
        {
            var ground = ModelLibrary.Part(PrimitiveType.Cube, root, new Vector3(0f, -0.25f, 0f), new Vector3(size, 0.5f, size), Color.white);
            var texture = Mottled(new Color(0.45f, 0.70f, 0.22f), new Color(0.58f, 0.80f, 0.27f), 11);
            ground.GetComponent<Renderer>().sharedMaterial = ModelLibrary.Textured(texture, Color.white, Vector2.one * (size / 7f));
        }

        // ---------- props ----------

        public static void Barn(Transform root, Vector3 position, float yaw)
        {
            var barn = ModelLibrary.Group("Barn", root, position).transform;
            barn.localRotation = Quaternion.Euler(0f, yaw, 0f);
            barn.localScale = Vector3.one * 0.9f;

            ModelLibrary.Block(barn, new Vector3(0f, 0.7f, 0f), new Vector3(2.2f, 1.4f, 2f), BarnRed);
            ModelLibrary.Shape(MeshFactory.Gable(2.2f, 0.85f, 2f), barn, new Vector3(0f, 1.4f, 0f), BarnRed);
            // Two roof slabs resting on the gable.
            for (int side = -1; side <= 1; side += 2)
            {
                var slab = ModelLibrary.Block(barn, new Vector3(side * 0.62f, 1.9f, 0f), new Vector3(1.55f, 0.14f, 2.3f), Roof);
                slab.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 37.7f);
                ModelLibrary.Block(barn, new Vector3(side * 1.08f, 0.7f, -1.0f), new Vector3(0.1f, 1.42f, 0.1f), White, 0.03f);
            }
            ModelLibrary.Block(barn, new Vector3(0f, 2.37f, 0f), new Vector3(0.18f, 0.18f, 2.36f), White);

            // Double door with white bracing, loft window above.
            ModelLibrary.Block(barn, new Vector3(0f, 0.5f, -1.01f), new Vector3(1.02f, 1.02f, 0.06f), White, 0.02f);
            ModelLibrary.Block(barn, new Vector3(0f, 0.47f, -1.04f), new Vector3(0.88f, 0.92f, 0.06f), Roof, 0.02f);
            for (int side = -1; side <= 1; side += 2)
            {
                var brace = ModelLibrary.Block(barn, new Vector3(0f, 0.47f, -1.08f), new Vector3(1.18f, 0.08f, 0.03f), White, 0.01f);
                brace.transform.localRotation = Quaternion.Euler(0f, 0f, side * 46f);
            }
            ModelLibrary.Block(barn, new Vector3(0f, 1.5f, -1.01f), new Vector3(0.52f, 0.46f, 0.06f), White, 0.02f);
            ModelLibrary.Block(barn, new Vector3(0f, 1.5f, -1.04f), new Vector3(0.38f, 0.32f, 0.06f), Straw, 0.02f);
        }

        public static void Windmill(Transform root, Vector3 position)
        {
            var mill = ModelLibrary.Group("Windmill", root, position).transform;
            mill.localScale = Vector3.one * 0.85f;
            ModelLibrary.Shape(MeshFactory.Frustum(0.75f, 0.48f, 2.4f, 8), mill, Vector3.zero, White);
            ModelLibrary.Shape(MeshFactory.Frustum(0.64f, 0f, 0.75f, 8), mill, new Vector3(0f, 2.4f, 0f), BarnRed);
            var front = ModelLibrary.Group("Front", mill, Vector3.zero).transform;
            front.localRotation = Quaternion.Euler(0f, 45f, 0f);
            ModelLibrary.Block(front, new Vector3(0f, 0.35f, -0.72f), new Vector3(0.38f, 0.7f, 0.12f), Wood);
            ModelLibrary.Block(front, new Vector3(0f, 1.35f, -0.62f), new Vector3(0.28f, 0.32f, 0.1f), new Color(0.45f, 0.75f, 0.92f));

            var hub = ModelLibrary.Group("Hub", front, new Vector3(0f, 2.15f, -0.74f)).transform;
            ModelLibrary.Ball(hub, Vector3.zero, Vector3.one * 0.26f, Roof);
            for (int i = 0; i < 4; i++)
            {
                var arm = ModelLibrary.Group("Arm", hub, Vector3.zero).transform;
                arm.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
                ModelLibrary.Block(arm, new Vector3(0f, 0.72f, 0f), new Vector3(0.08f, 1.42f, 0.06f), Wood, 0.02f);
                ModelLibrary.Block(arm, new Vector3(0.19f, 0.87f, 0f), new Vector3(0.3f, 1.02f, 0.04f), White, 0.02f);
            }
            hub.gameObject.AddComponent<Spin>().DegreesPerSecond = 38f;
        }

        public static void Pond(Transform root, Vector3 position)
        {
            var pond = ModelLibrary.Group("Pond", root, position).transform;
            var water = new Color(0.26f, 0.68f, 0.90f);
            Disc(pond, new Vector3(0f, 0.015f, 0f), 3.2f, 2.5f, new Color(0.86f, 0.74f, 0.48f));
            Disc(pond, new Vector3(0f, 0.03f, 0f), 2.8f, 2.15f, water);
            Disc(pond, new Vector3(-0.35f, 0.045f, 0.2f), 1.4f, 0.9f, new Color(0.42f, 0.80f, 0.95f));
            var rng = new System.Random(5);
            for (int i = 0; i < 11; i++)
            {
                float a = i * Mathf.PI * 2f / 11f;
                float s = 0.2f + (float)rng.NextDouble() * 0.22f;
                ModelLibrary.Ball(pond, new Vector3(Mathf.Cos(a) * 1.55f, 0.05f, Mathf.Sin(a) * 1.22f), new Vector3(s, s * 0.6f, s), Stone);
            }
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3(-0.6f + i * 0.6f, 0.06f, (i % 2) * 0.5f - 0.25f);
                Disc(pond, at, 0.38f, 0.34f, new Color(0.36f, 0.68f, 0.28f));
                if (i == 1) ModelLibrary.Ball(pond, at + Vector3.up * 0.06f, new Vector3(0.16f, 0.12f, 0.16f), new Color(1f, 0.62f, 0.74f));
            }
        }

        private static void Disc(Transform parent, Vector3 position, float width, float depth, Color color)
        {
            ModelLibrary.Part(PrimitiveType.Cylinder, parent, position, new Vector3(width, 0.01f, depth), color);
        }

        public static void Scarecrow(Transform root, Vector3 position)
        {
            var crow = ModelLibrary.Group("Scarecrow", root, position).transform;
            crow.localRotation = Quaternion.Euler(0f, 45f, 0f);
            ModelLibrary.Block(crow, new Vector3(0f, 0.55f, 0f), new Vector3(0.12f, 1.1f, 0.12f), Wood);
            ModelLibrary.Block(crow, new Vector3(0f, 0.95f, 0f), new Vector3(1.1f, 0.12f, 0.12f), Wood);
            ModelLibrary.Block(crow, new Vector3(0f, 0.85f, 0f), new Vector3(0.52f, 0.52f, 0.3f), new Color(0.30f, 0.55f, 0.85f), 0.12f);
            ModelLibrary.Ball(crow, new Vector3(0f, 1.3f, 0f), Vector3.one * 0.38f, Straw);
            ModelLibrary.Shape(MeshFactory.Frustum(0.36f, 0.32f, 0.06f, 12), crow, new Vector3(0f, 1.42f, 0f), Roof);
            ModelLibrary.Shape(MeshFactory.Frustum(0.22f, 0.12f, 0.24f, 12), crow, new Vector3(0f, 1.47f, 0f), Roof);
            for (int side = -1; side <= 1; side += 2)
            {
                ModelLibrary.Ball(crow, new Vector3(side * 0.55f, 0.95f, 0f), Vector3.one * 0.2f, Straw);
                ModelLibrary.Ball(crow, new Vector3(side * 0.08f, 1.34f, -0.17f), Vector3.one * 0.05f, Roof);
            }
        }

        public static void HayBale(Transform root, Vector3 position, float yaw)
        {
            var bale = ModelLibrary.Group("Hay", root, position).transform;
            bale.localRotation = Quaternion.Euler(0f, yaw, 0f);
            ModelLibrary.Block(bale, new Vector3(0f, 0.27f, 0f), new Vector3(0.82f, 0.54f, 0.52f), Straw, 0.12f);
            for (int side = -1; side <= 1; side += 2)
                ModelLibrary.Block(bale, new Vector3(side * 0.2f, 0.27f, 0f), new Vector3(0.07f, 0.57f, 0.55f), Wood, 0.02f);
        }

        public static void Flowers(Transform root, Vector3 position, int seed)
        {
            var rng = new System.Random(seed);
            Color[] petals =
            {
                new Color(1f, 1f, 0.97f), new Color(1f, 0.82f, 0.20f), new Color(0.98f, 0.45f, 0.55f), new Color(0.68f, 0.52f, 0.95f)
            };
            var color = petals[rng.Next(petals.Length)];
            for (int i = 0; i < 5; i++)
            {
                var at = position + new Vector3((float)rng.NextDouble() * 0.7f - 0.35f, 0f, (float)rng.NextDouble() * 0.7f - 0.35f);
                ModelLibrary.Ball(root, at + Vector3.up * 0.05f, new Vector3(0.2f, 0.09f, 0.2f), new Color(0.30f, 0.60f, 0.20f));
                ModelLibrary.Ball(root, at + Vector3.up * 0.13f, new Vector3(0.14f, 0.1f, 0.14f), color);
                ModelLibrary.Ball(root, at + Vector3.up * 0.17f, Vector3.one * 0.06f, new Color(0.98f, 0.66f, 0.10f));
            }
        }

        public static void Chicken(Transform root, Vector3 position, int seed)
        {
            var hen = ModelLibrary.Group("Chicken", root, position).transform;
            var body = ModelLibrary.Group("Body", hen, Vector3.zero).transform;
            var feather = new Color(1f, 0.97f, 0.90f);
            ModelLibrary.Ball(body, new Vector3(0f, 0.27f, 0f), new Vector3(0.34f, 0.32f, 0.44f), feather);
            ModelLibrary.Ball(body, new Vector3(0f, 0.47f, 0.17f), Vector3.one * 0.23f, feather);
            ModelLibrary.Ball(body, new Vector3(0f, 0.37f, -0.2f), new Vector3(0.16f, 0.24f, 0.16f), feather);
            ModelLibrary.Ball(body, new Vector3(0f, 0.6f, 0.17f), new Vector3(0.06f, 0.11f, 0.12f), BarnRed);
            ModelLibrary.Block(body, new Vector3(0f, 0.46f, 0.31f), new Vector3(0.07f, 0.06f, 0.1f), new Color(1f, 0.65f, 0.10f), 0.02f);
            for (int side = -1; side <= 1; side += 2)
            {
                ModelLibrary.Ball(body, new Vector3(side * 0.08f, 0.5f, 0.25f), Vector3.one * 0.045f, new Color(0.12f, 0.08f, 0.06f));
                ModelLibrary.Block(hen, new Vector3(side * 0.08f, 0.07f, 0f), new Vector3(0.04f, 0.14f, 0.04f), new Color(1f, 0.65f, 0.10f), 0.01f);
            }
            hen.gameObject.AddComponent<Wander>().Init(seed);
        }

        public static void Butterfly(Transform root, Vector3 centre, Color color, float phase)
        {
            var fly = ModelLibrary.Group("Butterfly", root, centre).transform;
            var flutter = fly.gameObject.AddComponent<Flutter>();
            flutter.Phase = phase;
            for (int side = -1; side <= 1; side += 2)
            {
                var wing = ModelLibrary.Group("Wing", fly, Vector3.zero).transform;
                ModelLibrary.Ball(wing, new Vector3(side * 0.1f, 0f, 0f), new Vector3(0.19f, 0.025f, 0.15f), color);
                if (side < 0) flutter.Left = wing;
                else flutter.Right = wing;
            }
        }
    }

    public class Spin : MonoBehaviour
    {
        public float DegreesPerSecond;
        private void Update() => transform.Rotate(0f, 0f, DegreesPerSecond * Time.deltaTime, Space.Self);
    }

    /// <summary>Short random strolls around the starting point, pecking in between.</summary>
    public class Wander : MonoBehaviour
    {
        private System.Random _rng;
        private Vector3 _home, _target;
        private float _wait;
        private Transform _body;

        public void Init(int seed)
        {
            _rng = new System.Random(seed);
            _home = _target = transform.localPosition;
            _body = transform.Find("Body");
        }

        private void Update()
        {
            var to = _target - transform.localPosition;
            if (to.sqrMagnitude > 0.002f)
            {
                transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to), 8f * Time.deltaTime);
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, _target, 0.55f * Time.deltaTime);
                _body.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * 11f)) * 0.04f);
                _body.localRotation = Quaternion.identity;
                return;
            }
            _wait -= Time.deltaTime;
            _body.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(Time.time * 6f)) * 18f, 0f, 0f);
            if (_wait > 0f) return;
            _wait = 1.5f + (float)_rng.NextDouble() * 2.5f;
            _target = _home + new Vector3((float)_rng.NextDouble() * 1.4f - 0.7f, 0f, (float)_rng.NextDouble() * 1.4f - 0.7f);
        }
    }

    public class Flutter : MonoBehaviour
    {
        public Transform Left, Right;
        public float Phase;
        private Vector3 _centre;

        private void Start() => _centre = transform.localPosition;

        private void Update()
        {
            float t = Time.time * 0.45f + Phase;
            var next = _centre + new Vector3(Mathf.Sin(t) * 1.6f, Mathf.Sin(t * 5f) * 0.18f, Mathf.Sin(t * 1.7f) * 1.1f);
            var heading = next - transform.localPosition;
            heading.y = 0f;
            if (heading.sqrMagnitude > 0.000001f) transform.localRotation = Quaternion.LookRotation(heading);
            transform.localPosition = next;
            float flap = Mathf.Sin(Time.time * 18f + Phase) * 55f;
            Left.localRotation = Quaternion.Euler(0f, 0f, flap);
            Right.localRotation = Quaternion.Euler(0f, 0f, -flap);
        }
    }
}
