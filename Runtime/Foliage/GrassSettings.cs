using UnityEngine;

namespace AnimeShaders
{
    /** <summary>What a field of grass is made of, as data: its tufts, its blades, its chunks and how it thins.</summary> */
    [CreateAssetMenu(menuName = "Anime Shaders/Grass Settings", fileName = "GrassSettings")]
    public sealed class GrassSettings : ScriptableObject
    {
        #region Inspector Fields

        [Tooltip("The material every field copies its own from. Holding it here keeps the grass shader in builds.")]
        [SerializeField] private Material templateMaterial;

        [Header("Tufts")]
        [Tooltip("Tufts per square metre.")]
        [SerializeField] [Range(0f, 100f)] private float density = 16f;

        [Tooltip("The fewest blades a tuft has.")]
        [SerializeField] [Range(1, 16)] private int minBlades = 4;

        [Tooltip("The most blades a tuft has.")]
        [SerializeField] [Range(1, 16)] private int maxBlades = 6;

        [Tooltip("How far from its middle a tuft's blades take root, in metres.")]
        [SerializeField] [Range(0f, 0.5f)] private float tuftRadius = 0.06f;

        [Header("Blades")]
        [Tooltip("The shortest blade, in metres from root to tip.")]
        [SerializeField] [Range(0.02f, 2f)] private float minHeight = 0.12f;

        [Tooltip("The tallest blade, in metres from root to tip.")]
        [SerializeField] [Range(0.02f, 2f)] private float maxHeight = 0.22f;

        [Tooltip("The narrowest blade's width at its root, in metres.")]
        [SerializeField] [Range(0.002f, 0.2f)] private float minWidth = 0.012f;

        [Tooltip("The widest blade's width at its root, in metres.")]
        [SerializeField] [Range(0.002f, 0.2f)] private float maxWidth = 0.022f;

        [Tooltip("The most a blade leans out from its tuft, in degrees from upright.")]
        [SerializeField] [Range(0f, 75f)] private float maxLean = 30f;

        [Header("Chunks and thinning")]
        [Tooltip("The side of one chunk of the field, in metres: each is one mesh, culled as one.")]
        [SerializeField] [Range(1f, 32f)] private float chunkSize = 8f;

        [Tooltip("The distance from the camera, in metres, past which tufts start to go.")]
        [SerializeField] [Range(0f, 200f)] private float thinningStart = 15f;

        [Tooltip("The distance from the camera, in metres, by which thinning is complete.")]
        [SerializeField] [Range(0f, 300f)] private float thinningEnd = 30f;

        [Tooltip("The share of tufts still drawn past thinning.")]
        [SerializeField] [Range(0f, 1f)] private float shareKept = 0.35f;

        [Tooltip("The share of tufts drawn on a quality level that thins the grass.")]
        [SerializeField] [Range(0f, 1f)] private float lowTierShare = 0.5f;

        [Tooltip("Another number lays the field out another way; the same number, the same field.")]
        [SerializeField] private int seed = 1;

        #endregion

#if UNITY_EDITOR
        #region MonoBehaviour Callbacks

        private void OnValidate()
        {
            GrassField.RebuildAll();
        }

        #endregion
#endif

        #region Properties

        /** <summary>The material a field copies, or null.</summary> */
        public Material TemplateMaterial => templateMaterial;

        /** <summary>Tufts per square metre.</summary> */
        public float Density => density;

        /** <summary>The fewest (x) and most (y) blades in a tuft.</summary> */
        public Vector2Int BladesPerTuft => new(Mathf.Min(minBlades, maxBlades), Mathf.Max(minBlades, maxBlades));

        /** <summary>How far from a tuft's middle its blades take root, in metres.</summary> */
        public float TuftRadius => tuftRadius;

        /** <summary>The shortest (x) and tallest (y) blade, in metres.</summary> */
        public Vector2 HeightRange => new(Mathf.Min(minHeight, maxHeight), Mathf.Max(minHeight, maxHeight));

        /** <summary>The narrowest (x) and widest (y) blade at its root, in metres.</summary> */
        public Vector2 WidthRange => new(Mathf.Min(minWidth, maxWidth), Mathf.Max(minWidth, maxWidth));

        /** <summary>The most a blade leans from upright, in degrees.</summary> */
        public float MaxLean => maxLean;

        /** <summary>A chunk's side in metres.</summary> */
        public float ChunkSize => chunkSize;

        /** <summary>The camera distance in metres where thinning starts.</summary> */
        public float ThinningStart => thinningStart;

        /** <summary>The camera distance in metres where thinning is complete.</summary> */
        public float ThinningEnd => thinningEnd;

        /** <summary>The share of tufts drawn past thinning, 0 to 1.</summary> */
        public float ShareKept => shareKept;

        /** <summary>The share of tufts drawn on a level that thins, 0 to 1.</summary> */
        public float LowTierShare => lowTierShare;

        /** <summary>What the layout is seeded with.</summary> */
        public int Seed => seed;

        #endregion

        #region Public API

        /**
         * <summary>The most a square chunk of these numbers can hold: its <paramref name="tufts" />, and the
         * <paramref name="bytes" /> of its vertices and indices when every tuft has the most blades.</summary>
         */
        public static void ChunkCeiling(float density, float chunkSize, int maxBlades, out int tufts, out long bytes)
        {
            tufts = Mathf.CeilToInt(Mathf.Max(0f, density) * chunkSize * chunkSize);
            long blades = (long)tufts * Mathf.Max(0, maxBlades);
            long vertices = blades * GrassMeshBuilder.BladeVertices;
            int indexBytes = vertices > ushort.MaxValue ? sizeof(uint) : sizeof(ushort);
            bytes = vertices * GrassMeshBuilder.VertexBytes + blades * GrassMeshBuilder.BladeIndices * indexBytes;
        }

        #endregion
    }
}
