using System;

namespace AnimeShaders
{
    /** <summary>One pushed light on <see cref="AnimeLightDirector" />: disposing it removes that light, over its <see cref="LeavesOver" /> (again, or late: nothing).</summary> */
    public sealed class LightToken : IDisposable
    {
        #region Properties

        /** <summary>The light pushed.</summary> */
        public LightSet Set { get; }

        /** <summary>The level it was pushed at.</summary> */
        public LightLevel Level { get; }

        /** <summary>Seconds its light takes to go once removed, from what was shown to what is left; 0 at once.</summary> */
        public float LeavesOver { get; }

        /** <summary>Whether its light is gone: disposed, or dropped by <see cref="AnimeLightDirector.Clear" />. A holder pushes again rather than keep one.</summary> */
        public bool Released { get; private set; }

        #endregion

        #region Public API

        /** <summary>Removes the light; a token already removed, or from before a reset, does nothing.</summary> */
        public void Dispose()
        {
            Released = true;
            AnimeLightDirector.Release(this);
        }

        #endregion

        #region Helpers

        internal LightToken(LightSet set, LightLevel level, float leavesOver)
        {
            Set = set;
            Level = level;
            LeavesOver = leavesOver;
        }

        /** <summary>Marks the light gone without asking the director (it is dropping it itself).</summary> */
        internal void Drop()
        {
            Released = true;
        }

        #endregion
    }
}
