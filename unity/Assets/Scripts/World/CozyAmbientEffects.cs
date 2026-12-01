using UnityEngine;

namespace TarlaKafe.World
{
    /// <summary>
    /// Gentle cozy ambient motion: drifting sky clouds on the farm & soft rising coffee steam wisps in the cafe.
    /// </summary>
    public class CozyAmbientEffects : MonoBehaviour
    {
        public Transform[] DriftingClouds;
        public float CloudSpeed = 0.25f;
        public float CloudResetX = 4.2f;

        private void Update()
        {
            if (DriftingClouds == null) return;
            foreach (var cloud in DriftingClouds)
            {
                if (cloud == null) continue;
                cloud.position += Vector3.right * (CloudSpeed * Time.deltaTime);
                if (cloud.position.x > CloudResetX)
                {
                    var p = cloud.position;
                    p.x = -CloudResetX;
                    cloud.position = p;
                }
            }
        }
    }
}
