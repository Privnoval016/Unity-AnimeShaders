using System.Collections.Generic;
using UnityEngine;

namespace AnimeShaders
{
    /** <summary>A place where no grass grows: a disc or a box on the ground, its grass thinning out over a soft edge.</summary> */
    [ExecuteAlways]
    public sealed class GrassClearing : MonoBehaviour
    {
        #region Inspector Fields

        [Tooltip("The clearing's shape across the ground: a disc (Radius) or a box (Size, turned with the object).")]
        [SerializeField] private GrassClearingShape shape = GrassClearingShape.Disc;

        [Tooltip("The disc's radius in metres, where grass is gone entirely.")]
        [SerializeField] [Min(0f)] private float radius = 2f;

        [Tooltip("The box's size across x and z in metres, where grass is gone entirely.")]
        [SerializeField] private Vector2 size = new(4f, 4f);

        [Tooltip("Metres past the edge over which grass grows back to full.")]
        [SerializeField] [Min(0f)] private float softEdge = 1f;

        #endregion

        #region Private Fields

        private static readonly List<GrassClearing> _all = new();

        #endregion

        #region Properties

        /** <summary>Every clearing switched on.</summary> */
        public static IReadOnlyList<GrassClearing> All => _all;

        #endregion

        #region MonoBehaviour Callbacks

        private void OnEnable()
        {
            _all.Add(this);
            GrassField.RebuildAll();
        }

        private void OnDisable()
        {
            _all.Remove(this);
            GrassField.RebuildAll();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (isActiveAndEnabled)
                GrassField.RebuildAll();
        }

        private void Update()
        {
            if (Application.isPlaying || !transform.hasChanged)
                return;
            transform.hasChanged = false;
            GrassField.RebuildAll();
        }
#endif

        #endregion

        #region Public API

        /** <summary>How much grass grows at a world (x, z): 0 inside the clearing, 1 past its soft edge.</summary> */
        public float Density(Vector2 world)
        {
            Vector3 local = transform.InverseTransformPoint(new Vector3(world.x, transform.position.y, world.y));
            float outside = shape == GrassClearingShape.Disc
                ? new Vector2(local.x, local.z).magnitude - radius
                : Mathf.Max(Mathf.Abs(local.x) - size.x * 0.5f, Mathf.Abs(local.z) - size.y * 0.5f);
            return softEdge <= 0f ? (outside > 0f ? 1f : 0f) : Mathf.Clamp01(outside / softEdge);
        }

        #endregion
    }

    /** <summary>A clearing's shape.</summary> */
    public enum GrassClearingShape
    {
        Disc,
        Box
    }
}
