using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimeShaders
{
    /** <summary>Every renderer the ambience has made (motes, smoke, light shafts), drawn or not, for whatever must hide them from some camera.</summary> */
    public static class AmbienceRenderers
    {
        #region Private Fields

        private static readonly List<Renderer> _all = new();

        #endregion

        #region Properties

        /** <summary>Those made and not taken down. One destroyed with its scene reads as null until its owner goes too.</summary> */
        public static IReadOnlyList<Renderer> All => _all;

        /** <summary>Raised with each one as it is made.</summary> */
        public static event Action<Renderer> Made = delegate { };

        #endregion

        #region Helpers

        internal static void Add(Renderer made)
        {
            _all.Add(made);
            Made(made);
        }

        internal static void Remove(Renderer made)
        {
            _all.Remove(made);
        }

        #endregion
    }
}
