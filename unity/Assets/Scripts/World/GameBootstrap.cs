using TarlaKafe.Core;
using TarlaKafe.Services;
using TarlaKafe.UI;
using UnityEngine;

namespace TarlaKafe.World
{
    /// <summary>Assembles the whole game at runtime, so the scene file itself stays empty.</summary>
    public static class GameBootstrap
    {
        private const float PlotStep = 2.25f;
        private static readonly Vector3 CafeOrigin = new Vector3(40f, 0f, -40f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            Application.targetFrameRate = 60;

            var managers = new GameObject("GameManagers");
            managers.AddComponent<GameManager>();
            var adMob = managers.AddComponent<AdMobBridge>();
            managers.AddComponent<FirebaseBridge>();

            var camera = Camera.main;
            if (camera == null)
            {
                var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }
            camera.backgroundColor = new Color(0.55f, 0.78f, 0.28f);
            camera.allowMSAA = true;
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowDistance = 62f;
            QualitySettings.shadowCascades = 1;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.80f);
            sun.intensity = 1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.shadowBias = 0.02f;
            sun.shadowNormalBias = 0.25f;
            sun.transform.rotation = Quaternion.Euler(50f, 18f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.70f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.54f, 0.50f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.30f, 0.24f);
            sun.gameObject.AddComponent<CozyAtmosphere>().Init(sun);

            BuildFarm(new GameObject("FarmWorld").transform);

            var cafeObject = new GameObject("CafeWorld");
            cafeObject.transform.position = CafeOrigin;
            var cafe = cafeObject.AddComponent<CafeWorld>();

            var rig = camera.gameObject.AddComponent<IsoCameraRig>();
            rig.FarmFocus = new Vector3(0f, 0f, 0f);
            rig.CafeFocus = CafeOrigin + new Vector3(0f, 0.5f, 0f);

            new GameObject("HUD").AddComponent<GameHudController>().Init(rig, cafe, adMob);
        }

        private static void BuildFarm(Transform root)
        {
            Scenery.Ground(root, 46f);

            // A 3x3 field: the first four spots are open, four more are bought, the ninth holds a scarecrow.
            int[,] cells = { { -1, 1 }, { 0, 1 }, { -1, 0 }, { 0, 0 }, { 1, 1 }, { 1, 0 }, { -1, -1 }, { 0, -1 } };
            for (int i = 0; i < Upgrades.MaxPlots; i++)
            {
                var pos = new Vector3(cells[i, 0] * PlotStep, 0f, cells[i, 1] * PlotStep);
                ModelLibrary.Group("Plot_" + (i + 1), root, pos).AddComponent<FarmPlot>().Init(i);
            }
            Scenery.Scarecrow(root, new Vector3(PlotStep, 0f, -PlotStep));

            const float zMax = 3.6f, zMin = -3.6f;
            BuildFence(root, -3.6f, 3.6f, zMin, zMax);
            BuildPath(root, zMin);

            Scenery.Barn(root, new Vector3(4.9f, 0f, 5.2f), 18f);
            Scenery.HayBale(root, new Vector3(3.1f, 0f, 5.3f), 20f);
            Scenery.HayBale(root, new Vector3(2.4f, 0f, 5.0f), -35f);
            Scenery.HayBale(root, new Vector3(-5.1f, 0f, -4.6f), 65f);
            Scenery.HayBale(root, new Vector3(-5.5f, 0f, -3.8f), 15f);
            Scenery.Chicken(root, new Vector3(-3.0f, 0f, -5.6f), 4);
            Scenery.Windmill(root, new Vector3(6.4f, 0f, 1.4f));
            Scenery.Pond(root, new Vector3(-1.4f, 0f, 6.2f));
            Scenery.Chicken(root, new Vector3(4.5f, 0f, 3.4f), 1);
            Scenery.Chicken(root, new Vector3(1.0f, 0f, 4.6f), 2);
            Scenery.Chicken(root, new Vector3(-4.6f, 0f, -0.6f), 3);
            Scenery.Butterfly(root, new Vector3(-2.5f, 1.2f, 1.5f), new Color(1f, 0.55f, 0.2f), 0f);
            Scenery.Butterfly(root, new Vector3(2.5f, 1.4f, -2.5f), new Color(0.45f, 0.65f, 1f), 2.4f);

            Vector3[] flowers =
            {
                new Vector3(-4.3f, 0f, 2.2f), new Vector3(-4.2f, 0f, -2.4f), new Vector3(4.3f, 0f, -1.4f), new Vector3(4.2f, 0f, -4.2f),
                new Vector3(-2.1f, 0f, -4.6f), new Vector3(2.2f, 0f, 4.2f), new Vector3(-4.4f, 0f, 4.4f), new Vector3(-1.6f, 0f, -6.4f),
                new Vector3(5.2f, 0f, -2.7f), new Vector3(-5.6f, 0f, 0.8f), new Vector3(1.9f, 0f, -6.9f), new Vector3(7.2f, 0f, 3.6f)
            };
            for (int i = 0; i < flowers.Length; i++) Scenery.Flowers(root, flowers[i], 20 + i);

            Scatter(root, zMin, zMax);
        }

        /// <summary>Dirt path with stepping stones from the gate toward the bottom of the screen.</summary>
        private static void BuildPath(Transform root, float zMin)
        {
            var rng = new System.Random(3);
            var dirt = new Color(0.82f, 0.66f, 0.40f);
            for (int i = 0; i < 18; i++)
            {
                float x = Mathf.Sin(i * 0.4f) * 0.5f;
                ModelLibrary.Part(PrimitiveType.Cylinder, root, new Vector3(x, 0.005f + (i % 2) * 0.001f, zMin + 0.4f - i * 0.65f),
                    new Vector3(1.4f, 0.006f, 1.15f), dirt);
                if (i < 2) continue;
                float s = 0.34f + (float)rng.NextDouble() * 0.2f;
                ModelLibrary.Part(PrimitiveType.Cylinder, root,
                    new Vector3(x + (float)rng.NextDouble() * 0.5f - 0.25f, 0.025f, zMin + 0.4f - i * 0.65f),
                    new Vector3(s, 0.016f, s * 0.82f), new Color(0.86f, 0.80f, 0.68f));
            }
        }

        private static void BuildFence(Transform root, float xMin, float xMax, float zMin, float zMax)
        {
            var wood = new Color(0.80f, 0.54f, 0.30f);
            for (float x = xMin; x <= xMax + 0.01f; x += (xMax - xMin) / 7f)
            {
                if (Mathf.Abs(x) > 1.01f) PlaceFence(root, new Vector3(x, 0f, zMin), 0f, wood); // gap = entrance
                PlaceFence(root, new Vector3(x, 0f, zMax), 0f, wood);
            }
            for (float z = zMin + (zMax - zMin) / 7f; z < zMax - 0.01f; z += (zMax - zMin) / 7f)
            {
                PlaceFence(root, new Vector3(xMin, 0f, z), 90f, wood);
                PlaceFence(root, new Vector3(xMax, 0f, z), 90f, wood);
            }
        }

        private static void PlaceFence(Transform root, Vector3 pos, float yaw, Color fallback)
        {
            var go = ModelLibrary.TryLoad("Nature/fence_simple", root, pos);
            if (go != null) { go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); return; }
            ModelLibrary.Part(PrimitiveType.Cube, root, pos + new Vector3(0f, 0.35f, 0f), new Vector3(0.15f, 0.7f, 0.15f), fallback);
        }

        private static readonly string[] Decor =
        {
            "Nature/tree_default", "Nature/tree_oak", "Nature/tree_default", "Nature/tree_oak",
            "Nature/plant_bush", "Nature/plant_bush", "Nature/rock_largeA",
            "Nature/flower_redA", "Nature/flower_yellowA", "Nature/grass_large", "Nature/grass_large"
        };

        /// <summary>Deterministic scatter of trees, bushes, rocks and flowers around the fenced field.</summary>
        private static void Scatter(Transform root, float zMin, float zMax)
        {
            var rng = new System.Random(7);
            for (int n = 0; n < 230; n++)
            {
                float x = (float)(rng.NextDouble() * 34 - 17);
                float z = (float)(rng.NextDouble() * 34 - 17) + (zMin + zMax) * 0.5f;
                bool inField = x > -4.9f && x < 4.9f && z > zMin - 1.2f && z < zMax + 1.4f;
                bool landmark = (x > 1.4f && x < 8f && z > 3f && z < 8f)          // barn and hay
                                || (x > 4.8f && x < 8.2f && z > -0.6f && z < 3.4f)      // windmill
                                || (x > -3.8f && x < 1.2f && z > 4.2f && z < 8.2f)      // pond
                                || (Mathf.Abs(x) < 1.4f && z < zMin);                    // path
                if (inField || landmark) continue;
                string name = Decor[rng.Next(Decor.Length)];
                bool tree = name.Contains("tree");
                if (tree && x + z < 3f) continue; // keep trees behind the field so they never hide the farm or the buttons
                var go = ModelLibrary.TryLoad(name, root, new Vector3(x, 0f, z));
                if (go == null) continue;
                float scale = tree ? 1.2f + (float)rng.NextDouble() * 0.9f : 0.9f + (float)rng.NextDouble() * 0.6f;
                go.transform.localScale = Vector3.one * scale;
                go.transform.localRotation = Quaternion.Euler(0f, rng.Next(360), 0f);
            }
        }
    }
}
