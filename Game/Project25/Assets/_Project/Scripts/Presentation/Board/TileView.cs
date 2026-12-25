using UnityEngine;

namespace Game.Presentation.Board
{
    /// <summary>
    /// A space on the route that behaves as if it sat on a spring: it dips when a pawn lands on or hops
    /// across it, and rests slightly lower while occupied. Purely cosmetic.
    /// </summary>
    public sealed class TileView : MonoBehaviour
    {
        private const float Stiffness = 260f;
        private const float Damping = 14f;
        private const float MaxDip = 0.09f;
        private const float OccupiedRest = -0.025f;

        private Transform _top;
        private Renderer _label;
        private float _offset;
        private float _velocity;
        private float _rest;

        public int Space { get; private set; }

        public void Setup(int space, Transform top, Renderer label = null)
        {
            Space = space;
            _top = top;
            _label = label;
        }

        /// <summary>A pawn touched down: push the tile into its spring.</summary>
        public void Bump(float strength = 1f)
        {
            _velocity -= 1.3f * strength;
        }

        public void SetOccupied(bool occupied)
        {
            _rest = occupied ? OccupiedRest : 0f;
            // The number is hidden under a pawn rather than drawn through it.
            if (_label != null) _label.enabled = !occupied;
        }

        private void Update()
        {
            if (_top == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            float acceleration = -Stiffness * (_offset - _rest) - Damping * _velocity;
            _velocity += acceleration * dt;
            _offset = Mathf.Clamp(_offset + _velocity * dt, -MaxDip, 0.03f);
            _top.localPosition = new Vector3(0f, _offset, 0f);
        }

        /// <summary>Current height change of the tile surface, so pawns can ride it.</summary>
        public float Offset { get { return _offset; } }
    }
}
