using System.Collections;
using System;
using System.Collections.Generic;
using TarlaKafe.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace TarlaKafe.World
{
    public interface ITappable
    {
        void OnTapped();
    }

    /// <summary>
    /// One soil plot. Tap: empty -> plant selected seed, growing -> water, ready -> harvest.
    /// Crop models are looked up as Models/Crop_{Crop}_{stage 0..2}.
    /// </summary>
    public class FarmPlot : MonoBehaviour, ITappable
    {
        private static readonly Color DrySoil = new Color(0.56f, 0.35f, 0.20f);
        private static readonly Color DryRidge = new Color(0.66f, 0.43f, 0.25f);
        private static readonly Color WetSoil = new Color(0.34f, 0.21f, 0.13f);
        private static readonly Color WetRidge = new Color(0.43f, 0.27f, 0.16f);
        private static readonly Color Frame = new Color(0.82f, 0.56f, 0.30f);
        private static readonly Color FramePost = new Color(0.60f, 0.37f, 0.20f);
        private static readonly Color Leaf = new Color(0.34f, 0.66f, 0.24f);
        private static readonly Color LightLeaf = new Color(0.50f, 0.78f, 0.28f);

        /// <summary>Every plot in the scene; the HUD hangs timers and harvest badges on them.</summary>
        public static readonly List<FarmPlot> All = new List<FarmPlot>();

        private readonly List<Renderer> _ridges = new List<Renderer>();
        private Renderer _soil;
        private Transform _crop;
        private string _shownKey = "";
        private bool _wet;
        private Coroutine _bounce;
        private GameObject _bed, _sign;

        /// <summary>Tapped a plot that is still locked (the HUD opens the shop).</summary>
        public static Action LockedTapped;
        /// <summary>Tapped a watered, still growing plot (the HUD offers to finish it).</summary>
        public static Action<int> SpeedUpRequested;

        public int Index { get; private set; }

        public void Init(int index)
        {
            Index = index;
            All.Add(this);

            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.3f, 0f);
            box.size = new Vector3(2f, 0.8f, 2f);

            var bed = ModelLibrary.Group("Bed", transform, Vector3.zero).transform;
            _bed = bed.gameObject;
            BuildSign();
            _soil = ModelLibrary.Block(bed, new Vector3(0f, 0.08f, 0f), new Vector3(1.86f, 0.2f, 1.86f), DrySoil).GetComponent<Renderer>();
            for (int i = -1; i <= 1; i++)
            {
                _ridges.Add(ModelLibrary.Block(bed, new Vector3(0f, 0.18f, i * 0.55f), new Vector3(1.66f, 0.14f, 0.32f),
                    DryRidge, 0.07f).GetComponent<Renderer>());
            }
            for (int side = -1; side <= 1; side += 2)
            {
                ModelLibrary.Block(bed, new Vector3(0f, 0.13f, side * 0.96f), new Vector3(2.04f, 0.26f, 0.14f), Frame);
                ModelLibrary.Block(bed, new Vector3(side * 0.96f, 0.13f, 0f), new Vector3(0.14f, 0.26f, 2.04f), Frame);
                ModelLibrary.Block(bed, new Vector3(side * 0.96f, 0.18f, 0.96f), new Vector3(0.2f, 0.36f, 0.2f), FramePost);
                ModelLibrary.Block(bed, new Vector3(side * 0.96f, 0.18f, -0.96f), new Vector3(0.2f, 0.36f, 0.2f), FramePost);
            }
            _crop = ModelLibrary.Group("Crop", bed, new Vector3(0f, 0.22f, 0f)).transform;
        }

        /// <summary>A weedy patch with a wooden "+" sign where a plot can be bought.</summary>
        private void BuildSign()
        {
            var sign = ModelLibrary.Group("Locked", transform, Vector3.zero).transform;
            _sign = sign.gameObject;
            ModelLibrary.Block(sign, new Vector3(0f, 0.02f, 0f), new Vector3(1.8f, 0.06f, 1.8f), new Color(0.62f, 0.56f, 0.32f), 0.03f);
            var board = ModelLibrary.Group("Board", sign, Vector3.zero).transform;
            board.localRotation = Quaternion.Euler(0f, 45f, 0f);
            ModelLibrary.Block(board, new Vector3(0f, 0.3f, 0f), new Vector3(0.12f, 0.6f, 0.12f), FramePost);
            ModelLibrary.Block(board, new Vector3(0f, 0.68f, -0.03f), new Vector3(0.7f, 0.46f, 0.1f), Frame);
            ModelLibrary.Block(board, new Vector3(0f, 0.68f, -0.09f), new Vector3(0.3f, 0.09f, 0.03f), Color.white, 0.01f);
            ModelLibrary.Block(board, new Vector3(0f, 0.68f, -0.09f), new Vector3(0.09f, 0.3f, 0.03f), Color.white, 0.01f);
        }

        private void OnDestroy() => All.Remove(this);

        private void Update()
        {
            var data = Data;
            if (_bed.activeSelf != (data != null)) _bed.SetActive(data != null);
            if (_sign.activeSelf != (data == null)) _sign.SetActive(data == null);
            if (data == null) return;

            if (_wet != data.Watered)
            {
                _wet = data.Watered;
                ModelLibrary.Paint(_soil, _wet ? WetSoil : DrySoil);
                foreach (var ridge in _ridges) ModelLibrary.Paint(ridge, _wet ? WetRidge : DryRidge);
            }

            long now = GameManager.NowMs;
            int stage = !data.IsPlanted ? -1 : data.IsReady(now) ? 2 : data.Progress01(now) < 0.5f ? 0 : 1;
            string key = stage < 0 ? "" : data.Crop + "_" + stage;
            if (key != _shownKey)
            {
                _shownKey = key;
                RebuildCrop(data.Crop, stage);
            }
            for (int i = 0; i < _crop.childCount; i++)
                _crop.GetChild(i).localRotation = Quaternion.Euler(0f, i * 73f, Mathf.Sin(Time.time * 2.2f + Index + i) * 3f);
        }

        public FarmPlotData Data
        {
            get
            {
                var manager = GameManager.Instance;
                if (manager == null || manager.State == null) return null;
                var plots = manager.State.FarmPlots;
                return Index >= 0 && Index < plots.Count ? plots[Index] : null;
            }
        }

        private void RebuildCrop(CropId crop, int stage)
        {
            foreach (Transform child in _crop) Destroy(child.gameObject);
            if (stage < 0) return;

            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    // Dense crops fill all nine spots, big ones only the four corners.
                    bool dense = crop == CropId.Wheat;
                    if (!dense && (x == 0 || z == 0)) continue;
                    var spot = ModelLibrary.Group("Spot", _crop, new Vector3(x * (dense ? 0.55f : 0.44f), 0f, z * (dense ? 0.55f : 0.44f))).transform;

                    var model = ModelLibrary.TryLoad("Crop_" + crop + "_" + stage, spot, Vector3.zero);
                    if (model != null)
                    {
                        model.transform.localScale = Vector3.one * (stage == 0 ? 1.5f : 1.7f);
                        continue;
                    }
                    spot.localScale = Vector3.one * (stage == 0 ? 0.5f : stage == 1 ? 0.78f : 1.05f);
                    BuildPlant(spot, crop, stage);
                }
            }
        }

        private static void BuildPlant(Transform spot, CropId crop, int stage)
        {
            switch (crop)
            {
                case CropId.Egg:
                    var straw = new Color(0.92f, 0.74f, 0.32f);
                    ModelLibrary.Part(PrimitiveType.Cylinder, spot, new Vector3(0f, 0.05f, 0f), new Vector3(0.66f, 0.06f, 0.66f), straw);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f;
                        ModelLibrary.Ball(spot, new Vector3(Mathf.Cos(a) * 0.27f, 0.13f, Mathf.Sin(a) * 0.27f), new Vector3(0.2f, 0.12f, 0.2f), straw);
                    }
                    for (int i = 0; i <= stage; i++)
                    {
                        float a = i * Mathf.PI * 2f / 3f;
                        ModelLibrary.Ball(spot, new Vector3(Mathf.Cos(a) * 0.11f, 0.23f, Mathf.Sin(a) * 0.11f), new Vector3(0.2f, 0.27f, 0.2f),
                            new Color(1f, 0.95f, 0.85f));
                    }
                    break;

                case CropId.Milk:
                    var steel = new Color(0.82f, 0.88f, 0.92f);
                    ModelLibrary.Shape(MeshFactory.Frustum(0.22f, 0.22f, 0.4f, 12), spot, Vector3.zero, steel);
                    ModelLibrary.Shape(MeshFactory.Frustum(0.22f, 0.11f, 0.14f, 12), spot, new Vector3(0f, 0.4f, 0f), steel);
                    ModelLibrary.Shape(MeshFactory.Frustum(0.13f, 0.13f, 0.1f, 12), spot, new Vector3(0f, 0.54f, 0f), new Color(0.30f, 0.66f, 0.92f));
                    ModelLibrary.Shape(MeshFactory.Frustum(0.23f, 0.23f, 0.12f, 12), spot, new Vector3(0f, 0.13f, 0f), new Color(0.30f, 0.66f, 0.92f));
                    break;

                default:
                    ModelLibrary.Ball(spot, new Vector3(0f, 0.2f, 0f), new Vector3(0.56f, 0.4f, 0.56f), Leaf);
                    ModelLibrary.Ball(spot, new Vector3(0.14f, 0.37f, 0.05f), new Vector3(0.36f, 0.3f, 0.36f), LightLeaf);
                    ModelLibrary.Ball(spot, new Vector3(-0.15f, 0.32f, -0.06f), new Vector3(0.34f, 0.28f, 0.34f), LightLeaf);
                    if (stage == 0) break;
                    var fruit = stage == 2 ? CropColor(crop) : new Color(0.72f, 0.82f, 0.32f);
                    float size = crop == CropId.Coffee ? 0.13f : 0.2f;
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * Mathf.PI * 0.4f + 0.3f;
                        var pos = new Vector3(Mathf.Cos(a) * 0.27f, 0.26f + (i % 2) * 0.14f, Mathf.Sin(a) * 0.27f);
                        ModelLibrary.Ball(spot, pos, new Vector3(size, crop == CropId.Strawberry ? size * 1.2f : size, size), fruit);
                    }
                    break;
            }
        }

        public void OnTapped()
        {
            var data = Data;
            if (data == null)
            {
                LockedTapped?.Invoke();
                return;
            }
            var manager = GameManager.Instance;

            if (_bounce != null) StopCoroutine(_bounce);
            _bounce = StartCoroutine(Bounce());

            if (!data.IsPlanted)
            {
                manager.PlantPlot(Index, manager.SelectedSeed);
            }
            else if (data.IsReady(GameManager.NowMs))
            {
                var crop = data.Crop;
                if (manager.HarvestPlot(Index)) HarvestBurst.Spawn(transform.position + Vector3.up * 0.6f, CropColor(crop));
            }
            else if (!data.Watered)
            {
                if (manager.WaterPlot(Index))
                    HarvestBurst.Spawn(transform.position + Vector3.up * 0.9f, new Color(0.30f, 0.70f, 0.98f));
            }
            else
            {
                SpeedUpRequested?.Invoke(Index);
            }
        }

        private IEnumerator Bounce()
        {
            for (float t = 0f; t < 0.2f; t += Time.deltaTime)
            {
                float s = Mathf.Sin(t / 0.2f * Mathf.PI) * 0.12f;
                transform.localScale = new Vector3(1f + s, 1f - s, 1f + s);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }

        public static Color CropColor(CropId crop)
        {
            switch (crop)
            {
                case CropId.Wheat: return new Color(0.98f, 0.78f, 0.24f);
                case CropId.Tomato: return new Color(0.94f, 0.24f, 0.17f);
                case CropId.Strawberry: return new Color(0.96f, 0.20f, 0.38f);
                case CropId.Egg: return new Color(1.0f, 0.97f, 0.90f);
                case CropId.Milk: return new Color(0.72f, 0.86f, 0.96f);
                case CropId.Coffee: return new Color(0.48f, 0.30f, 0.20f);
                default: return Color.white;
            }
        }
    }

    /// <summary>Small procedural pop of pieces on harvest.</summary>
    public class HarvestBurst : MonoBehaviour
    {
        private Vector3[] _velocities;
        private float _age;

        public static void Spawn(Vector3 position, Color color)
        {
            var burst = new GameObject("HarvestBurst").AddComponent<HarvestBurst>();
            burst.transform.position = position;
            burst._velocities = new Vector3[10];
            for (int i = 0; i < burst._velocities.Length; i++)
            {
                ModelLibrary.Part(PrimitiveType.Sphere, burst.transform, Vector3.zero, Vector3.one * 0.18f, color);
                burst._velocities[i] = new Vector3(Random.Range(-2f, 2f), Random.Range(2.5f, 4.5f), Random.Range(-2f, 2f));
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            for (int i = 0; i < transform.childCount; i++)
            {
                var piece = transform.GetChild(i);
                _velocities[i] += Vector3.down * (9f * Time.deltaTime);
                piece.localPosition += _velocities[i] * Time.deltaTime;
                piece.localScale = Vector3.one * (0.18f * Mathf.Clamp01(1f - _age / 0.7f));
            }
            if (_age >= 0.7f) Destroy(gameObject);
        }
    }
}
