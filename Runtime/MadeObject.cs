using UnityEngine;

namespace AnimeShaders
{
    /** <summary>Takes down what the pack made for itself.</summary> */
    internal static class MadeObject
    {
        #region Public API

        /** <summary>Destroys <paramref name="made" />, in Play Mode or in the Editor alike; nothing for null.</summary> */
        public static void Destroy(Object made)
        {
            if (made == null)
                return;
            if (Application.isPlaying)
                Object.Destroy(made);
            else
                Object.DestroyImmediate(made);
        }

        #endregion
    }
}
