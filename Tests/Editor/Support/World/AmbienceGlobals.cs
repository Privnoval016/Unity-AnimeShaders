using System;
using UnityEngine;
using Ids = AnimeShaders.AnimeShaderIds.Ambience;

namespace AnimeShaders.Tests
{
    /** <summary>Holds the ambience's globals neutral (zero) for a test and puts back what they were on dispose.</summary> */
    public sealed class AmbienceGlobals : IDisposable
    {
        #region Private Fields

        private readonly Vector4 _ambience = Shader.GetGlobalVector(Ids.AnimeAmbience);
        private readonly Vector4 _glow = Shader.GetGlobalVector(Ids.AnimeAmbienceGlow);

        #endregion

        #region Public API

        /** <summary>Saves the globals and sets each to zero.</summary> */
        public AmbienceGlobals()
        {
            Shader.SetGlobalVector(Ids.AnimeAmbience, Vector4.zero);
            Shader.SetGlobalVector(Ids.AnimeAmbienceGlow, Vector4.zero);
        }

        /** <summary>Puts every global back as it was.</summary> */
        public void Dispose()
        {
            Shader.SetGlobalVector(Ids.AnimeAmbience, _ambience);
            Shader.SetGlobalVector(Ids.AnimeAmbienceGlow, _glow);
        }

        #endregion
    }
}
