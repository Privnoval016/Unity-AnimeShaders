using System.Collections.Generic;
using UnityEngine;

namespace AnimeShaders
{
    /** <summary>What a built chunk's tufts are, in the mesh's order: where each roots, its draw, and where its indices end.</summary> */
    internal sealed class GrassTufts
    {
        #region Properties

        /** <summary>Each tuft's root in the chunk's space, rounded as the mesh holds it.</summary> */
        public List<Vector3> Roots { get; } = new();

        /** <summary>Each tuft's random, rounded as the mesh holds it; never falling along the list.</summary> */
        public List<float> Draws { get; } = new();

        /** <summary>For each tuft, how many of the mesh's indices it and the tufts before it take.</summary> */
        public List<int> IndexEnds { get; } = new();

        #endregion
    }
}
