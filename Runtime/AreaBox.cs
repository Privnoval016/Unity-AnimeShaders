using UnityEngine;

namespace AnimeShaders
{
    /** <summary>A box standing on a transform, for the areas that act on what is inside one: whether a point is in it, what an area tracks and how the box is drawn.</summary> */
    internal static class AreaBox
    {
        #region Private Fields

        /** <summary>The smallest scale an axis is taken to have, so a flattened box never divides by zero.</summary> */
        private const float MinScale = 1e-4f;

        #endregion

        #region Properties

        /** <summary>The colour a place of ambience is drawn in.</summary> */
        public static Color AmbienceColour => new(0.6f, 0.9f, 0.7f);

        #endregion

        #region Public API

        /**
         * <summary>Whether <paramref name="position" /> is inside the box of <paramref name="size" /> centred on
         * <paramref name="box" />, in its space, grown by <paramref name="margin" /> metres whatever its scale.</summary>
         */
        public static bool Contains(Transform box, Vector3 size, Vector3 position, float margin)
        {
            Vector3 local = box.InverseTransformPoint(position);
            Vector3 scale = box.lossyScale;
            Vector3 half = size * 0.5f + new Vector3(margin / Mathf.Max(Mathf.Abs(scale.x), MinScale), margin / Mathf.Max(Mathf.Abs(scale.y), MinScale),
                margin / Mathf.Max(Mathf.Abs(scale.z), MinScale));
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        /** <summary>Where <paramref name="tracked" /> stands, or the main camera with none; null with neither.</summary> */
        public static Vector3? PositionOf(Transform tracked)
        {
            Transform target = tracked;
            if (target == null)
            {
                Camera main = Camera.main;
                target = main != null ? main.transform : null;
            }
            return target != null ? target.position : (Vector3?)null;
        }

        /** <summary>Draws the box's edges as a gizmo.</summary> */
        public static void DrawGizmo(Transform box, Vector3 size, Color colour)
        {
            Gizmos.matrix = box.localToWorldMatrix;
            Gizmos.color = colour;
            Gizmos.DrawWireCube(Vector3.zero, size);
        }

        #endregion
    }
}
