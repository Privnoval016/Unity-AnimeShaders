using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AnimeShaders
{
    /**
     * <summary>A field's ground, baked: a texel a tuft holding the field's colour at its root (rgb) and how much grows
     * there (a), drawn by the grass material's BakeGround pass, so the ground's own shader code still decides both. The
     * material reads it from then on.</summary>
     */
    internal sealed class GrassGroundMap : IDisposable
    {
        #region Private Fields

        /** <summary>The most rows: a tuft's row is a half float on its vertices, whole up to here.</summary> */
        private const int MostRows = 2048;

        private readonly Material _material;
        private readonly Texture2D _roots;

        #endregion

        #region Properties

        /** <summary>The baked map.</summary> */
        public RenderTexture Texture { get; }

        #endregion

        #region Public API

        /** <summary>Whether this device can bake a map for <paramref name="tufts" /> tufts.</summary> */
        public static bool Fits(int tufts)
        {
            return tufts > 0 && Rows(tufts) <= Mathf.Min(MostRows, SystemInfo.maxTextureSize)
                && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null
                && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)
                && SystemInfo.SupportsTextureFormat(TextureFormat.RGFloat);
        }

        /** <summary>Bakes the map for tufts rooted at <paramref name="roots" /> (world x and z, in slot order) and sets <paramref name="material" /> to read it.</summary> */
        public GrassGroundMap(Material material, List<Vector2> roots)
        {
            _material = material;
            int columns = GrassMeshBuilder.SlotColumns;
            int rows = Rows(roots.Count);
            var texels = new Vector2[columns * rows];
            roots.CopyTo(texels);
            _roots = new Texture2D(columns, rows, TextureFormat.RGFloat, false, true) { name = "Grass Roots", filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
            _roots.SetPixelData(texels, 0);
            _roots.Apply(false);
            Texture = new RenderTexture(columns, rows, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Grass Ground", filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
            material.SetTexture(AnimeShaderIds.Grass.Roots, _roots);
            material.SetTexture(AnimeShaderIds.Grass.Ground, Texture);
            material.SetFloat(AnimeShaderIds.MaterialProperties.GrassBaked, 1f);
            Bake();
        }

        /** <summary>Draws the map again: at first, and whenever the device has lost it.</summary> */
        public void Bake()
        {
            RenderTexture previous = RenderTexture.active;
            Texture.Create();
            Graphics.SetRenderTarget(Texture);
#if UNITY_EDITOR
            bool wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
#endif
            _material.SetPass(_material.FindPass(AnimeShaderIds.GrassBakePass));
            Graphics.DrawProceduralNow(MeshTopology.Triangles, 3);
#if UNITY_EDITOR
            UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
#endif
            RenderTexture.active = previous;
        }

        public void Dispose()
        {
            Texture.Release();
            MadeObject.Destroy(Texture);
            MadeObject.Destroy(_roots);
        }

        #endregion

        #region Helpers

        private static int Rows(int tufts)
        {
            return (tufts + GrassMeshBuilder.SlotColumns - 1) / GrassMeshBuilder.SlotColumns;
        }

        #endregion
    }
}
