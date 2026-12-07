using UnityEngine;
using UnityEngine.EventSystems;

namespace TarlaKafe.World
{
    /// <summary>
    /// Fixed isometric orthographic camera that pans between farm and cafe and turns taps into world hits.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class IsoCameraRig : MonoBehaviour
    {
        private const float Distance = 40f;

        public Vector3 FarmFocus;
        public Vector3 CafeFocus;
        public bool ViewingCafe;

        /// <summary>Screen pixels the HUD covers; the scene is framed in what is left.</summary>
        public float TopInset, BottomInset;

        private Camera _camera;
        private Vector3 _focus;
        private float _size, _lift;

        private void Start()
        {
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            transform.rotation = Quaternion.Euler(35f, 45f, 0f);
            _focus = FarmFocus;
        }

        private void LateUpdate()
        {
            // What has to fit, in world units on screen, and where its middle sits above the focus point.
            float width = ViewingCafe ? 11.8f : 8.5f;
            float height = ViewingCafe ? 8.2f : 8.5f;
            float centre = ViewingCafe ? 0.6f : 1.55f;

            float band = Mathf.Max(Screen.height * 0.3f, Screen.height - TopInset - BottomInset);
            float size = Mathf.Max(width / (2f * _camera.aspect), height * Screen.height / (2f * band));
            float lift = centre - (BottomInset - TopInset) * size / Screen.height;

            float ease = _size <= 0f ? 1f : 1f - Mathf.Exp(-7f * Time.deltaTime);
            _focus = Vector3.Lerp(_focus, ViewingCafe ? CafeFocus : FarmFocus, ease);
            _size = Mathf.Lerp(_size, size, ease);
            _lift = Mathf.Lerp(_lift, lift, ease);

            _camera.orthographicSize = _size;
            transform.position = _focus + transform.up * _lift - transform.forward * Distance;
        }

        private void Update()
        {
            if (!Input.GetMouseButtonDown(0) || IsOverUi()) return;
            if (!Physics.Raycast(_camera.ScreenPointToRay(Input.mousePosition), out var hit, 200f)) return;
            hit.collider.GetComponentInParent<ITappable>()?.OnTapped();
        }

        private static bool IsOverUi()
        {
            var events = EventSystem.current;
            if (events == null) return false;
            return Input.touchCount > 0
                ? events.IsPointerOverGameObject(Input.GetTouch(0).fingerId)
                : events.IsPointerOverGameObject();
        }
    }
}
