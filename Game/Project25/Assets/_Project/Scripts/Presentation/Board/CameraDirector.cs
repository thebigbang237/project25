using UnityEngine;

namespace Game.Presentation.Board
{
    /// <summary>
    /// Keeps the whole board framed for any screen shape, and eases in to a close-up when asked
    /// (the checkpoint duel). The board never rotates, so route orientation stays readable.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraDirector : MonoBehaviour
    {
        private const float Tilt = 62f;
        private const float Distance = 30f;

        private Camera _camera;
        private Vector3 _boardCentre;
        private float _boardWidth;
        private float _boardDepth;

        private bool _focused;
        private Vector3 _focusPoint;
        private float _focusHalfWidth;

        private Vector3 _point;
        private float _size;
        private bool _initialised;

        /// <summary>Extra room above and below the board for the interface, as a multiple of the board's height.</summary>
        public float VerticalMargin = 1.36f;

        /// <summary>Set true for players who prefer no camera movement: framing changes become instant cuts.</summary>
        public bool ReducedMotion;

        public void Setup(Vector3 boardCentre, float boardWidth, float boardDepth)
        {
            _camera = GetComponent<Camera>();
            _boardCentre = boardCentre;
            _boardWidth = boardWidth;
            _boardDepth = boardDepth;
            _camera.orthographic = true;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 100f;
            transform.rotation = Quaternion.Euler(Tilt, 0f, 0f);
            _initialised = false;
            LateUpdate();
        }

        /// <summary>Close-up on a point of the board, wide enough to show <paramref name="halfWidth"/> either side.</summary>
        public void Focus(Vector3 point, float halfWidth)
        {
            _focused = true;
            _focusPoint = point;
            _focusHalfWidth = halfWidth;
        }

        public void Release()
        {
            _focused = false;
        }

        private void LateUpdate()
        {
            if (_camera == null) return;
            float aspect = Mathf.Max(0.1f, _camera.aspect);

            Vector3 targetPoint;
            float targetSize;
            if (_focused)
            {
                targetPoint = _focusPoint;
                targetSize = Mathf.Max(_focusHalfWidth / aspect, _focusHalfWidth * 0.9f);
            }
            else
            {
                // Slightly below centre so the board sits a little high, clear of the roll button.
                targetPoint = _boardCentre + new Vector3(0f, 0f, -0.35f);
                float vertical = _boardDepth * 0.5f * Mathf.Sin(Tilt * Mathf.Deg2Rad) * VerticalMargin;
                float horizontal = _boardWidth * 0.5f / aspect;
                targetSize = Mathf.Max(vertical, horizontal);
            }

            if (!_initialised || ReducedMotion)
            {
                _point = targetPoint;
                _size = targetSize;
                _initialised = true;
            }
            else
            {
                float k = 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime);
                _point = Vector3.Lerp(_point, targetPoint, k);
                _size = Mathf.Lerp(_size, targetSize, k);
            }

            transform.position = _point - transform.forward * Distance;
            _camera.orthographicSize = _size;
        }
    }
}
