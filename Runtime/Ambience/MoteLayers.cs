using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimeShaders
{
    /**
     * <summary>The layers of one set of mote rows round the camera, a <see cref="MoteLayer" /> a row, made at once and
     * destroyed on dispose. Each step only writes how far the wind has carried each row, and allocates nothing.</summary>
     */
    internal sealed class MoteLayers : IDisposable
    {
        #region Private Fields

        private readonly List<MoteLayer> _layers = new();
        private readonly List<Renderer> _renderers = new();

        #endregion

        #region Properties

        /** <summary>The rows' renderers.</summary> */
        public IReadOnlyList<Renderer> Renderers => _renderers;

        #endregion

        #region Public API

        /** <summary>Builds <paramref name="rows" /> in <paramref name="owner" />'s scene and layer. A row with no material or no motes is left out.</summary> */
        public MoteLayers(IReadOnlyList<MoteRow> rows, GameObject owner)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                MoteLayer layer = MoteLayer.Make(owner, rows[i], true);
                if (layer == null)
                    continue;
                _layers.Add(layer);
                _renderers.Add(layer.Renderer);
            }
        }

        /** <summary>Draws the layers or not.</summary> */
        public void Show(bool shown)
        {
            for (int i = 0; i < _layers.Count; i++)
                _layers[i].Renderer.enabled = shown;
        }

        /** <summary>Writes each row how far <paramref name="wind" /> has carried it, wrapped at its own box; no wind, no drift.</summary> */
        public void Drift(WorldWind wind)
        {
            for (int i = 0; i < _layers.Count; i++)
                _layers[i].Drift(wind);
        }

        /** <summary>Destroys everything built; again, nothing.</summary> */
        public void Dispose()
        {
            foreach (MoteLayer layer in _layers)
                layer.Dispose();
            _layers.Clear();
            _renderers.Clear();
        }

        #endregion
    }
}
