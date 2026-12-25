using System.Collections;
using UnityEngine;

namespace Game.Presentation.Board
{
    /// <summary>
    /// A die that shows results; it never produces them. The match decides the number first, then
    /// <see cref="Roll"/> plays a tumble that ends with that face up.
    /// </summary>
    public sealed class DieView : MonoBehaviour
    {
        // Local direction of the face showing each value, index 1..6.
        private readonly Vector3[] _faceDirection =
        {
            Vector3.zero, Vector3.down, Vector3.right, Vector3.back, Vector3.forward, Vector3.left, Vector3.up,
        };

        private Vector3 _restPosition;

        public bool FacesReadFromMesh { get; private set; }

        /// <summary>
        /// Works out which side carries which number by counting pip vertices on each side of the pips mesh,
        /// so the model can be re-exported or re-oriented without touching code.
        /// </summary>
        public void Setup(MeshFilter pips)
        {
            _restPosition = transform.localPosition;
            if (pips == null || pips.sharedMesh == null || !pips.sharedMesh.isReadable) return;

            var vertices = pips.sharedMesh.vertices;
            if (vertices.Length == 0) return;

            var local = new Vector3[vertices.Length];
            float extent = 0f;
            for (int i = 0; i < vertices.Length; i++)
            {
                local[i] = transform.InverseTransformPoint(pips.transform.TransformPoint(vertices[i]));
                extent = Mathf.Max(extent, Mathf.Abs(local[i].x), Mathf.Abs(local[i].y), Mathf.Abs(local[i].z));
            }

            Vector3[] directions = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            var counts = new int[directions.Length];
            int smallest = int.MaxValue;
            for (int d = 0; d < directions.Length; d++)
            {
                for (int i = 0; i < local.Length; i++)
                {
                    if (Vector3.Dot(local[i], directions[d]) > extent * 0.8f) counts[d]++;
                }
                if (counts[d] > 0) smallest = Mathf.Min(smallest, counts[d]);
            }
            if (smallest == int.MaxValue) return;

            var found = new Vector3[7];
            int assigned = 0;
            for (int d = 0; d < directions.Length; d++)
            {
                int value = Mathf.RoundToInt(counts[d] / (float)smallest);
                if (value < 1 || value > 6 || found[value] != Vector3.zero) return; // not a standard die: keep defaults
                found[value] = directions[d];
                assigned++;
            }
            if (assigned != 6) return;

            for (int value = 1; value <= 6; value++) _faceDirection[value] = found[value];
            FacesReadFromMesh = true;
        }

        /// <summary>Where the die sits when it is not in the air (local position).</summary>
        public Vector3 RestPosition
        {
            get { return _restPosition; }
            set { _restPosition = value; }
        }

        /// <summary>Glides the resting die to a new spot, for example next to the checkpoint for a duel.</summary>
        public IEnumerator MoveRest(Vector3 localPosition, float duration = 0.35f)
        {
            var from = transform.localPosition;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                transform.localPosition = Vector3.Lerp(from, localPosition, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.8f);
                yield return null;
            }
            _restPosition = localPosition;
            transform.localPosition = localPosition;
        }

        public void ShowInstant(int value)
        {
            transform.localRotation = RotationFor(value, 0f);
            transform.localPosition = _restPosition;
        }

        public IEnumerator Roll(int value, float duration = 0.65f)
        {
            float yaw = Random.Range(-25f, 25f);
            var target = RotationFor(value, yaw);
            var axisA = Random.onUnitSphere;
            var axisB = Random.onUnitSphere;
            float height = 1.1f;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                float remaining = (1f - k) * (1f - k);
                transform.localRotation = target * Quaternion.AngleAxis(remaining * 900f, axisA) * Quaternion.AngleAxis(remaining * 640f, axisB);
                transform.localPosition = _restPosition + Vector3.up * (Mathf.Sin(k * Mathf.PI) * height);
                yield return null;
            }

            // Small settle bounce.
            elapsed = 0f;
            const float settle = 0.16f;
            while (elapsed < settle)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / settle);
                transform.localPosition = _restPosition + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.09f);
                yield return null;
            }

            transform.localRotation = target;
            transform.localPosition = _restPosition;
        }

        private Quaternion RotationFor(int value, float yaw)
        {
            value = Mathf.Clamp(value, 1, 6);
            return Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.FromToRotation(_faceDirection[value], Vector3.up);
        }
    }
}
