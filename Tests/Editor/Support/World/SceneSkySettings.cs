using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace AnimeShaders.Tests
{
    /** <summary>Saves the open scene's render settings a sky preset writes, and puts them back on dispose.</summary> */
    public sealed class SceneSkySettings : IDisposable
    {
        #region Private Fields

        private readonly Material _skybox = RenderSettings.skybox;
        private readonly Light _sun = RenderSettings.sun;
        private readonly Texture _reflection = RenderSettings.customReflectionTexture;
        private readonly AmbientMode _ambientMode = RenderSettings.ambientMode;
        private readonly Color _ambientSky = RenderSettings.ambientSkyColor;
        private readonly Color _ambientEquator = RenderSettings.ambientEquatorColor;
        private readonly Color _ambientGround = RenderSettings.ambientGroundColor;
        private readonly DefaultReflectionMode _reflectionMode = RenderSettings.defaultReflectionMode;
        private readonly bool _fog = RenderSettings.fog;
        private readonly FogMode _fogMode = RenderSettings.fogMode;
        private readonly Color _fogColor = RenderSettings.fogColor;
        private readonly float _fogStart = RenderSettings.fogStartDistance;
        private readonly float _fogEnd = RenderSettings.fogEndDistance;

        #endregion

        #region Public API

        /** <summary>Puts every setting back as it was.</summary> */
        public void Dispose()
        {
            RenderSettings.skybox = _skybox;
            RenderSettings.sun = _sun;
            RenderSettings.customReflectionTexture = _reflection;
            RenderSettings.ambientMode = _ambientMode;
            RenderSettings.ambientSkyColor = _ambientSky;
            RenderSettings.ambientEquatorColor = _ambientEquator;
            RenderSettings.ambientGroundColor = _ambientGround;
            RenderSettings.defaultReflectionMode = _reflectionMode;
            RenderSettings.fog = _fog;
            RenderSettings.fogMode = _fogMode;
            RenderSettings.fogColor = _fogColor;
            RenderSettings.fogStartDistance = _fogStart;
            RenderSettings.fogEndDistance = _fogEnd;
        }

        #endregion
    }
}
