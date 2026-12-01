using System.Collections;
using TarlaKafe.Core;
using UnityEngine;

namespace TarlaKafe.World
{
    /// <summary>
    /// Interactive FarmVille-style 2D soil plot in the world.
    /// Tap directly on the plot: Empty -> Plant selected seed, Growing -> Water (-25%), Ready -> Harvest with bounce & sparkles!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class FarmPlot2D : MonoBehaviour
    {
        public int PlotIndex;
        public SpriteRenderer SoilRenderer;
        public SpriteRenderer CropRenderer;
        public SpriteRenderer ReadyGlowRenderer;
        public ParticleSystem HarvestBurstParticles;

        private Vector3 _baseScale;
        private float _swayPhase;

        private static readonly Color EmptySoilColor = new Color(0.58f, 0.41f, 0.28f);
        private static readonly Color WateredSoilColor = new Color(0.42f, 0.29f, 0.19f);

        private void Start()
        {
            _baseScale = transform.localScale;
            _swayPhase = PlotIndex * 1.15f;
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State == null) return;
            var plots = GameManager.Instance.State.FarmPlots;
            if (PlotIndex < 0 || PlotIndex >= plots.Count)
            {
                gameObject.SetActive(false);
                return;
            }

            var data = plots[PlotIndex];
            long now = GameManager.NowMs;

            if (SoilRenderer != null)
                SoilRenderer.color = data.Watered ? WateredSoilColor : EmptySoilColor;

            if (!data.IsPlanted)
            {
                if (CropRenderer != null) CropRenderer.enabled = false;
                if (ReadyGlowRenderer != null) ReadyGlowRenderer.enabled = false;
                return;
            }

            float progress = data.Progress01(now);
            bool ready = data.IsReady(now);

            if (CropRenderer != null)
            {
                CropRenderer.enabled = true;
                CropRenderer.color = GetCropColor(data.Crop);

                // Smooth visual growth from seed (0.35) -> sprout (0.7) -> lush mature crop (1.1)
                float growthScale = Mathf.Lerp(0.35f, 1.05f, progress);
                float windSway = Mathf.Sin(Time.time * 2.6f + _swayPhase) * (ready ? 6f : 2.5f);
                CropRenderer.transform.localScale = Vector3.one * growthScale;
                CropRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, windSway);
            }

            if (ReadyGlowRenderer != null)
            {
                ReadyGlowRenderer.enabled = ready;
                if (ready)
                {
                    float pulse = 0.78f + Mathf.Sin(Time.time * 4.5f + _swayPhase) * 0.22f;
                    var c = new Color(0.94f, 0.77f, 0.40f, pulse * 0.65f);
                    ReadyGlowRenderer.color = c;
                }
            }
        }

        private void OnMouseDown()
        {
            if (GameManager.Instance == null) return;
            var plots = GameManager.Instance.State.FarmPlots;
            if (PlotIndex < 0 || PlotIndex >= plots.Count) return;

            var data = plots[PlotIndex];
            StartCoroutine(SquashBounce());

            if (!data.IsPlanted)
            {
                GameManager.Instance.PlantPlot(PlotIndex, GameManager.Instance.SelectedSeed);
            }
            else if (data.IsReady(GameManager.NowMs))
            {
                if (GameManager.Instance.HarvestPlot(PlotIndex) && HarvestBurstParticles != null)
                {
                    HarvestBurstParticles.Play();
                }
            }
            else if (!data.Watered)
            {
                GameManager.Instance.WaterPlot(PlotIndex);
            }
        }

        private IEnumerator SquashBounce()
        {
            float t = 0f;
            while (t < 0.18f)
            {
                t += Time.deltaTime;
                float s = Mathf.Sin((t / 0.18f) * Mathf.PI);
                transform.localScale = new Vector3(_baseScale.x * (1f + s * 0.12f), _baseScale.y * (1f - s * 0.10f), 1f);
                yield return null;
            }
            transform.localScale = _baseScale;
        }

        private static Color GetCropColor(CropId crop)
        {
            switch (crop)
            {
                case CropId.Wheat: return new Color(0.94f, 0.77f, 0.40f);
                case CropId.Tomato: return new Color(0.91f, 0.44f, 0.35f);
                case CropId.Strawberry: return new Color(0.95f, 0.55f, 0.66f);
                case CropId.Egg: return new Color(1.0f, 0.99f, 0.96f);
                case CropId.Milk: return new Color(0.56f, 0.78f, 0.91f);
                case CropId.Coffee: return new Color(0.48f, 0.33f, 0.24f);
                default: return Color.white;
            }
        }
    }
}
