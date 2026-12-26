using System.Collections.Generic;
using UnityEngine;

namespace AnimeShaders
{
    /**
     * <summary>Which of a chunk's tufts can stand, seen from a distance: the C# side of the thinning in
     * AnimeGrass.hlsl (AnimeGrassPast, AnimeGrassStanding), used to leave the rest undrawn. It never answers fewer than
     * the shader would show; the shader still shrinks and collapses what is drawn.</summary>
     */
    internal readonly struct GrassStanding
    {
        #region Private Fields

        /** <summary>ANIME_GRASS_THIN_BAND.</summary> */
        private const float ThinBand = 0.08f;

        /** <summary>ANIME_GRASS_THINNED_BY.</summary> */
        private const float ThinnedBy = 0.5f;

        /** <summary>Room for the shader's lower precision on some devices.</summary> */
        private const float Margin = 0.002f;

        private readonly float _start;
        private readonly float _end;
        private readonly float _kept;
        private readonly float _lowShare;
        private readonly bool _lowTier;

        #endregion

        #region Properties

        /** <summary>Tufts are drawn in whole runs of this many, so a moving camera changes few chunks.</summary> */
        public const int Run = 64;

        #endregion

        #region Public API

        /** <summary>The thinning <paramref name="material" /> draws with, under the tier drops <paramref name="drops" />.</summary> */
        public GrassStanding(Material material, AnimeTierDrop drops)
        {
            _start = material.GetFloat(AnimeShaderIds.MaterialProperties.GrassThinStart);
            _end = material.GetFloat(AnimeShaderIds.MaterialProperties.GrassThinEnd);
            _kept = material.GetFloat(AnimeShaderIds.MaterialProperties.GrassShareKept);
            _lowShare = material.GetFloat(AnimeShaderIds.MaterialProperties.GrassLowTierShare);
            _lowTier = (drops & AnimeTierDrop.ThinScatter) != 0;
        }

        /**
         * <summary>How many leading tufts to draw where the nearest root is <paramref name="nearest" /> metres from the
         * camera, of tufts whose draws <paramref name="draws" /> never fall along the list.</summary>
         */
        public int Drawn(List<float> draws, float nearest)
        {
            float past = _end > 0f ? Mathf.Clamp01((nearest - _start) / Mathf.Max(_end - _start, 0.01f)) : 0f;
            if (past >= 1f)
                return 0;
            float share = Mathf.Lerp(1f + ThinBand, _kept, Mathf.Clamp01(past / ThinnedBy));
            if (_lowTier && _lowShare < 1f)
                share = Mathf.Min(share, _lowShare);

            int low = 0;
            int high = draws.Count;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (draws[middle] < share + Margin)
                    low = middle + 1;
                else
                    high = middle;
            }
            return Mathf.Min(draws.Count, (low + Run - 1) / Run * Run);
        }

        #endregion
    }
}
