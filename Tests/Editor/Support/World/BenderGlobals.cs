using System;
using System.Collections.Generic;
using UnityEngine;
using Ids = AnimeShaders.AnimeShaderIds.WindBenders;
using Object = UnityEngine.Object;

namespace AnimeShaders.Tests
{
    /** <summary>The benders held empty for a test: the open scene's are switched off and no push is left; disposing puts them and the globals back.</summary> */
    public sealed class BenderGlobals : IDisposable
    {
        #region Private Fields

        private readonly List<WindBender> _quieted = new();
        private readonly Vector4[] _places;
        private readonly Vector4[] _strengths;
        private readonly Vector4 _use;

        #endregion

        #region Public API

        /** <summary>Saves the globals and empties the registry and the slots.</summary> */
        public BenderGlobals()
        {
            _places = Shader.GetGlobalVectorArray(Ids.AnimeBenders);
            _strengths = Shader.GetGlobalVectorArray(Ids.AnimeBenderStrengths);
            _use = Shader.GetGlobalVector(Ids.AnimeBenderUse);
            foreach (WindBender bender in Object.FindObjectsByType<WindBender>(FindObjectsInactive.Exclude))
                if (bender.enabled)
                {
                    bender.enabled = false;
                    _quieted.Add(bender);
                }
            WindBenders.Reset();
            WindBenders.Write(0f);
            Shader.SetGlobalVector(Ids.AnimeBenderUse, Vector4.zero);
        }

        /** <summary>Puts the scene's benders and the saved globals back.</summary> */
        public void Dispose()
        {
            WindBenders.Reset();
            WindBenders.Write(0f);
            foreach (WindBender bender in _quieted)
                if (bender != null)
                    bender.enabled = true;
            Shader.SetGlobalVectorArray(Ids.AnimeBenders, _places ?? new Vector4[WindBenders.Slots]);
            Shader.SetGlobalVectorArray(Ids.AnimeBenderStrengths, _strengths ?? new Vector4[WindBenders.Slots]);
            Shader.SetGlobalVector(Ids.AnimeBenderUse, _use);
        }

        #endregion
    }
}
