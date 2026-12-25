using System;
using TarlaKafe.Core;
using UnityEngine;

namespace TarlaKafe.World
{
    /// <summary>
    /// Gentle 4-minute day -> golden hour -> cozy dusk cycle.
    /// During Golden Hour, cafe customers leave +25% tips.
    /// </summary>
    public class CozyAtmosphere : MonoBehaviour
    {
        private const float CycleSeconds = 240f;

        public static bool IsGoldenHour { get; private set; }
        public static event Action<bool> OnGoldenHourChanged;

        private Light _sun;
        private float _elapsed;

        private static readonly Color DaySun = new Color(1f, 0.94f, 0.80f);
        private static readonly Color GoldenSun = new Color(1f, 0.74f, 0.44f);
        private static readonly Color DuskSun = new Color(0.68f, 0.72f, 0.94f);

        private static readonly Color DaySky = new Color(0.66f, 0.70f, 0.78f);
        private static readonly Color GoldenSky = new Color(0.86f, 0.66f, 0.50f);
        private static readonly Color DuskSky = new Color(0.45f, 0.48f, 0.68f);

        private static readonly Color DayEq = new Color(0.58f, 0.54f, 0.50f);
        private static readonly Color GoldenEq = new Color(0.72f, 0.52f, 0.40f);
        private static readonly Color DuskEq = new Color(0.40f, 0.40f, 0.54f);

        public void Init(Light sun)
        {
            _sun = sun;
            IsGoldenHour = false;
        }

        private void OnDestroy()
        {
            IsGoldenHour = false;
        }

        private void Update()
        {
            if (_sun == null) return;
            _elapsed = (_elapsed + Time.deltaTime) % CycleSeconds;
            float t = _elapsed / CycleSeconds;

            bool golden = t >= 0.50f && t < 0.78f;
            if (golden != IsGoldenHour)
            {
                IsGoldenHour = golden;
                OnGoldenHourChanged?.Invoke(golden);
            }

            Color sunColor, skyColor, eqColor;
            float intensity, pitch, yaw;

            if (t < 0.50f)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.38f, 0.50f, t));
                sunColor = Color.Lerp(DaySun, GoldenSun, k);
                skyColor = Color.Lerp(DaySky, GoldenSky, k);
                eqColor = Color.Lerp(DayEq, GoldenEq, k);
                intensity = Mathf.Lerp(1.0f, 0.95f, k);
                pitch = Mathf.Lerp(50f, 32f, k);
                yaw = Mathf.Lerp(18f, 38f, k);
            }
            else if (t < 0.78f)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.68f, 0.78f, t));
                sunColor = Color.Lerp(GoldenSun, DuskSun, k);
                skyColor = Color.Lerp(GoldenSky, DuskSky, k);
                eqColor = Color.Lerp(GoldenEq, DuskEq, k);
                intensity = Mathf.Lerp(0.95f, 0.80f, k);
                pitch = Mathf.Lerp(32f, 24f, k);
                yaw = Mathf.Lerp(38f, 52f, k);
            }
            else
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 1.00f, t));
                sunColor = Color.Lerp(DuskSun, DaySun, k);
                skyColor = Color.Lerp(DuskSky, DaySky, k);
                eqColor = Color.Lerp(DuskEq, DayEq, k);
                intensity = Mathf.Lerp(0.80f, 1.0f, k);
                pitch = Mathf.Lerp(24f, 50f, k);
                yaw = Mathf.Lerp(52f, 18f, k);
            }

            _sun.color = sunColor;
            _sun.intensity = intensity;
            _sun.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            RenderSettings.ambientSkyColor = skyColor;
            RenderSettings.ambientEquatorColor = eqColor;
        }
    }
}
