using UnityEngine;
using Ids = AnimeShaders.AnimeShaderIds.Smoke;

namespace AnimeShaders
{
    /**
     * <summary>A thin ribbon of smoke rising from this object, leaning in the <see cref="WorldWind" />'s wind, straight up
     * whatever way the object is turned. It rises on unscaled time. After changing its
     * material's noise size, curl or spread, press Rebuild: its speed and bounds are worked out from them.</summary>
     */
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class SmokeSource : AmbienceEmitter
    {
        #region Inspector Fields

        [Tooltip("An Anime/Smoke material: the two tones, how strong, how it breaks up, curls and leans.")]
        [SerializeField] private Material material;

        [Tooltip("How high the ribbon reaches, in metres.")]
        [SerializeField] [Range(0.1f, 6f)] private float height = 1.4f;

        [Tooltip("The ribbon's width at its foot and at its top, in metres.")]
        [SerializeField] private Vector2 width = new(0.06f, 0.3f);

        [Tooltip("How many strands cross each other. Each is drawn over the last; 0: none.")]
        [SerializeField] [Range(0, 6)] private int cards = 2;

        [Tooltip("How fast the smoke climbs, in metres a second.")]
        [SerializeField] [Range(0f, 2f)] private float riseSpeed = 0.22f;

        [Tooltip("The farthest the wind carries the ribbon's top sideways, as a share of its height, however hard it blows. The material's Lean says how soon it gets there.")]
        [SerializeField] [Range(0f, 2f)] private float mostLean = 0.8f;

        [Tooltip("Another number curls the strands another way.")]
        [SerializeField] private int seed = 3;

        #endregion

        #region Private Fields

        private const int Segments = 24;

        private HiddenRenderer _drawn;
        private MaterialPropertyBlock _block;
        private double _rise;
        private float _noiseSize;

        #endregion

        #region Properties

        internal override string Warning => cards <= 0 || width.x <= 0f && width.y <= 0f ? "No cards or no width: nothing is drawn." : MaterialWarning(material, AnimeShaderIds.SmokeShader);

        #endregion

        #region Helpers

        internal override void Advance(float seconds)
        {
            if (_drawn == null)
                return;
            _rise = WindMath.Wrap(_rise + (double)riseSpeed * seconds / _noiseSize, 1d);
            _drawn.Place(transform.position);
            _block.SetFloat(Ids.SmokeRise, (float)_rise);
            _drawn.Renderer.SetPropertyBlock(_block);
        }

        private protected override void Make()
        {
            if (material == null)
                return;
            Mesh mesh = RibbonMeshBuilder.Build(cards, Segments, seed);
            if (mesh == null)
                return;
            _noiseSize = Mathf.Max(0.1f, material.GetFloat(Ids.SmokeNoiseSize));
            float reach = height * mostLean + material.GetFloat(Ids.SmokeCurl) + material.GetFloat(Ids.SmokeSpread) + Mathf.Max(width.x, width.y);
            mesh.bounds = new Bounds(new Vector3(0f, height * 0.5f, 0f), new Vector3(reach * 2f, height + width.y * 2f, reach * 2f));
            _drawn = new HiddenRenderer(gameObject, mesh, material);
            _block ??= new MaterialPropertyBlock();
            _block.SetVector(Ids.SmokeShape, new Vector4(height, width.x, width.y, height * mostLean));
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
