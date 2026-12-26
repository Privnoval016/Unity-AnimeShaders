using UnityEngine;
using Ids = AnimeShaders.AnimeShaderIds.LightShaft;

namespace AnimeShaders
{
    /**
     * <summary>A soft shaft of sunlight falling from this object (an opening) away from the scene's sun. Its shader turns
     * it with the sun's angle and fades it as the sun goes down, when seen along its length and into surfaces; its
     * streaks drift on unscaled time. After an edit to its material, press Rebuild.</summary>
     */
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class LightShaft : AmbienceEmitter
    {
        #region Inspector Fields

        [Tooltip("An Anime/Light Shaft material: the light's tint and strength, its streaks and its fades.")]
        [SerializeField] private Material material;

        [Tooltip("The shaft's width at the opening, in metres.")]
        [SerializeField] [Range(0.05f, 10f)] private float width = 0.8f;

        [Tooltip("How far the shaft reaches along the sun's light, in metres. What passes into the ground is hidden.")]
        [SerializeField] [Range(0.1f, 30f)] private float length = 3.2f;

        [Tooltip("How fast the streaks drift across, in streak patterns a second. 0: still.")]
        [SerializeField] [Range(0f, 0.2f)] private float shimmer = 0.006f;

        #endregion

        #region Private Fields

        private const int Segments = 8;

        private HiddenRenderer _drawn;
        private MaterialPropertyBlock _block;
        private double _drift;

        #endregion

        #region Properties

        /** <summary>The shaft's middle in the world under the scene's sun; the opening while the sun is not above.</summary> */
        public Vector3 Middle
        {
            get
            {
                Light sun = RenderSettings.sun;
                Vector3 along = sun != null ? sun.transform.forward : Vector3.down;
                return along.y < 0f ? transform.position + along * (length * 0.5f) : transform.position;
            }
        }

        internal override string Warning => MaterialWarning(material, AnimeShaderIds.LightShaftShader);

        #endregion

        #region Helpers

        internal override void Advance(float seconds)
        {
            if (_drawn == null)
                return;
            _drift = WindMath.Wrap(_drift + (double)shimmer * seconds, 1d);
            _drawn.Place(transform.position);
            _block.SetFloat(Ids.ShaftDrift, (float)_drift);
            _drawn.Renderer.SetPropertyBlock(_block);
        }

        private protected override void Make()
        {
            if (material == null)
                return;
            Mesh mesh = RibbonMeshBuilder.Build(1, Segments, 1);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2f * (length + width)));
            _drawn = new HiddenRenderer(gameObject, mesh, material, " (shaft)");
            _block ??= new MaterialPropertyBlock();
            _block.SetVector(Ids.ShaftShape, new Vector4(width, length, 0f, 0f));
            Keep(_drawn.Renderer);
        }

        private protected override void Clear()
        {
            _drawn?.Dispose();
            _drawn = null;
            base.Clear();
        }

        #endregion
    }
}
