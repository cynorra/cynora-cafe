using UnityEngine;

namespace TarlaKafe.UI
{
    /// <summary>Keeps a full-screen panel clear of notches, camera cutouts and the home indicator.</summary>
    public class SafeAreaFitter : MonoBehaviour
    {
        private Rect _applied;

        private void Update()
        {
            var area = Screen.safeArea;
            if (area == _applied || Screen.width <= 0 || Screen.height <= 0) return;
            _applied = area;
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            rect.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
