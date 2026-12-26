using System;
using System.Collections.Generic;

namespace AnimeShaders
{
    /** <summary>One hold on a <see cref="WorldWind" />'s gusts, scaling them by <see cref="Multiplier" /> until disposed.</summary> */
    public sealed class WindGust : IDisposable
    {
        #region Private Fields

        private readonly List<WindGust> _holds;

        #endregion

        #region Properties

        /** <summary>What the gusts are scaled by (1 changes nothing; below 0 counts as 0). Read at the wind's next step.</summary> */
        public float Multiplier { get; set; }

        #endregion

        #region Public API

        /** <summary>Lets the gusts go; again, nothing.</summary> */
        public void Dispose()
        {
            _holds.Remove(this);
        }

        #endregion

        #region Helpers

        internal WindGust(List<WindGust> holds, float multiplier)
        {
            _holds = holds;
            Multiplier = multiplier;
        }

        #endregion
    }
}
