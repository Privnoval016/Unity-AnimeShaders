using System;
using UnityEngine;
using Ids = AnimeShaders.AnimeShaderIds.Motes;

namespace AnimeShaders
{
    /** <summary>One built <see cref="MoteRow" />: its renderer and the values written over its material, in a box round the camera or a fixed one.</summary> */
    internal sealed class MoteLayer : IDisposable
    {
        #region Private Fields

        private readonly MoteRow _row;
        private readonly HiddenRenderer _drawn;
        private readonly MaterialPropertyBlock _block = new();

        #endregion

        #region Properties

        public Renderer Renderer => _drawn.Renderer;

        #endregion

        #region Public API

        /** <summary>The layer of <paramref name="row" />, or null for a row with no material or no motes.</summary> */
        public static MoteLayer Make(GameObject owner, MoteRow row, bool followsCamera)
        {
            if (row == null || row.Material == null)
                return null;
            Mesh mesh = MoteMeshBuilder.Build(row.Count, row.Seed);
            return mesh == null ? null : new MoteLayer(owner, row, mesh, followsCamera);
        }

        /** <summary>Stands a fixed box's middle at <paramref name="position" />.</summary> */
        public void Place(Vector3 position)
        {
            _drawn.Place(position);
        }

        /** <summary>Writes how far the wind has carried the row, wrapped at its own box.</summary> */
        public void Drift(WorldWind wind)
        {
            Vector2 drift = Vector2.zero;
            if (wind != null)
                drift = new Vector2(wind.Offset(_row.BoxSize.x, _row.DriftShare).x, wind.Offset(_row.BoxSize.z, _row.DriftShare).y);
            _block.SetVector(Ids.MoteDrift, drift);
            _drawn.Renderer.SetPropertyBlock(_block);
        }

        public void Dispose()
        {
            _drawn.Dispose();
        }

        #endregion

        #region Helpers

        private MoteLayer(GameObject owner, MoteRow row, Mesh mesh, bool followsCamera)
        {
            _row = row;
            if (!followsCamera)
                mesh.bounds = new Bounds(Vector3.zero, row.BoxSize + Vector3.one * (2f * (row.Wander + row.SizeRange.y + row.Material.GetFloat(Ids.MotePush))));
            _drawn = new HiddenRenderer(owner, mesh, row.Material, " (motes)");
            _block.SetFloat(Ids.MoteFollowCamera, followsCamera ? 1f : 0f);
            _block.SetVector(Ids.MoteBox, new Vector4(row.BoxSize.x, row.BoxSize.y, row.BoxSize.z, row.Ahead));
            _block.SetVector(Ids.MoteSize, row.SizeRange);
            _block.SetFloat(Ids.MoteWander, row.Wander);
            _block.SetFloat(Ids.MoteNearFade, row.NearFade);
            _block.SetFloat(Ids.MoteLowTierShare, row.LowTierShare);
            _drawn.Renderer.SetPropertyBlock(_block);
        }

        #endregion
    }
}
