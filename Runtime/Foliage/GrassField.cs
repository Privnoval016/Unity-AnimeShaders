using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AnimeShaders
{
    /**
     * <summary>A field of grass over the ground: chunks of seeded blade tufts built when it is switched on (in the Editor
     * too) and taken down when it is switched off, drawn by Unity with no work in C# each frame. The chunks are hidden,
     * never saved, in this object's scene, standing in world space at this object's height (so this object's scale and
     * turn never reach them, and the heights the mesh holds at half precision stay small).<para>It builds again a moment
     * after anything it reads changes in the Editor (its fields, its object moved, a clearing, the settings); after an edit
     * to the ground material, press Rebuild.</para> Its colour is the
     * ground's: the runtime material is the settings' template with the ground material's values copied over it.</summary>
     */
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class GrassField : MonoBehaviour
    {
        #region Inspector Fields

        [Tooltip("What the grass is made of: its template material, density, sizes, thinning and seed.")]
        [SerializeField] private GrassSettings settings;

        [Tooltip("The ground the grass grows on (an Anime/Ground material): its colours, patches, circle and bare earth are the grass's too.")]
        [SerializeField] private Material groundMaterial;

        [Tooltip("The field's size across x and z in metres, centred on this object.")]
        [SerializeField] private Vector2 size = new(40f, 40f);

        [Tooltip("The layers the ground is on: each tuft stands where a ray down meets them, and none grows where it meets nothing. Nothing: flat at this object's height.")]
        [SerializeField] private LayerMask groundLayers;

        [Tooltip("Optional: a readable texture over the field whose red channel scales how much grows (black: none). None: everywhere.")]
        [SerializeField] private Texture2D densityMask;

        #endregion

        #region Private Fields

        private static readonly List<GrassField> _fields = new();

        private const float RayHeight = 50f;
        private const float RayLength = 100f;

        private bool _buildAsked;
        private readonly List<GameObject> _chunks = new();
        private readonly List<Mesh> _meshes = new();
        private Material _material;

        #endregion

        #region Properties

        /** <summary>The material the chunks draw with, or null while nothing is built.</summary> */
        public Material Material => _material;

        /** <summary>How many chunks are built.</summary> */
        public int ChunkCount => _chunks.Count;

        #endregion

        #region MonoBehaviour Callbacks

        private void OnEnable()
        {
            _fields.Add(this);
            transform.hasChanged = false;
            Build();
        }

        private void OnDisable()
        {
            _fields.Remove(this);
            _buildAsked = false;
            Clear();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (isActiveAndEnabled)
                RequestBuild();
        }

        private void Update()
        {
            if (Application.isPlaying || !transform.hasChanged)
                return;
            transform.hasChanged = false;
            RequestBuild();
        }
#endif

        #endregion

        #region Public API

        /** <summary>Asks every switched-on field to build again once, a moment later (a clearing moved, appeared or went; the settings changed): many asks in one frame build once.</summary> */
        public static void RebuildAll()
        {
            for (int i = 0; i < _fields.Count; i++)
                _fields[i].RequestBuild();
        }

        /** <summary>Builds this field again a moment later, once however often it is asked before then; nothing if it is gone or switched off by then.</summary> */
        public void RequestBuild()
        {
            if (_buildAsked)
                return;
            _buildAsked = true;
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorApplication.delayCall += BuildAsked;
                return;
            }
#endif
            Invoke(nameof(BuildAsked), 0f);
        }

        /** <summary>Takes the field down and builds it again from its settings, ground and clearings.</summary> */
        public void Build()
        {
            Clear();
            if (settings == null || settings.TemplateMaterial == null || groundMaterial == null)
                return;

            _material = new Material(settings.TemplateMaterial) { name = settings.TemplateMaterial.name + " (field)", hideFlags = HideFlags.DontSave };
            _material.CopyMatchingPropertiesFromMaterial(groundMaterial);
            GrassMaterial.ApplySettings(_material, settings);

            float chunk = settings.ChunkSize;
            Vector3 centre = transform.position;
            var min = new Vector2(centre.x - size.x * 0.5f, centre.z - size.y * 0.5f);
            int columns = Mathf.CeilToInt(size.x / chunk);
            int rows = Mathf.CeilToInt(size.y / chunk);
            var ground = new GroundProbe(groundLayers, centre.y);
            float cleared = ClearedRadius(out Vector2 circleCentre);
            float baseHeight = centre.y;
            for (int x = 0; x < columns; x++)
            for (int z = 0; z < rows; z++)
            {
                var corner = new Vector2(min.x + x * chunk, min.y + z * chunk);
                var chunkSize = new Vector2(Mathf.Min(chunk, min.x + size.x - corner.x), Mathf.Min(chunk, min.y + size.y - corner.y));
                Vector2Int place = Vector2Int.FloorToInt(corner / chunk);
                Mesh mesh = GrassMeshBuilder.Build(new GrassBuild(settings, place, corner, chunkSize, world => ground.HeightAt(world) - baseHeight,
                    world => (world - circleCentre).sqrMagnitude < cleared * cleared ? 0f : Density(world, ground, min)));
                if (mesh != null)
                    AddChunk(mesh, new Vector3(corner.x, baseHeight, corner.y));
            }
        }

        #endregion

        #region Helpers

        private void BuildAsked()
        {
            if (this == null)
                return;
            _buildAsked = false;
            if (isActiveAndEnabled)
                Build();
        }

        /**
         * <summary>The radius round the ground's circle (a plaza, an arena) inside which it surely shows no grass: its
         * radius less its soft edge and its edge's widest wobble, so nothing is built there that the shader would only
         * collapse. 0 with no circle.</summary>
         */
        private float ClearedRadius(out Vector2 centre)
        {
            Vector4 circle = groundMaterial.HasProperty(AnimeShaderIds.MaterialProperties.GroundCircle) ? groundMaterial.GetVector(AnimeShaderIds.MaterialProperties.GroundCircle) : Vector4.zero;
            float softness = groundMaterial.HasProperty(AnimeShaderIds.MaterialProperties.EdgeSoftness) ? groundMaterial.GetFloat(AnimeShaderIds.MaterialProperties.EdgeSoftness) : 0f;
            centre = new Vector2(circle.x, circle.y);
            return circle.z > 0f ? Mathf.Max(0f, circle.z - softness - circle.w) : 0f;
        }

        private float Density(Vector2 world, GroundProbe ground, Vector2 min)
        {
            if (!ground.Hits(world))
                return 0f;
            float density = 1f;
            if (densityMask != null && densityMask.isReadable)
                density *= densityMask.GetPixelBilinear((world.x - min.x) / size.x, (world.y - min.y) / size.y).r;
            IReadOnlyList<GrassClearing> clearings = GrassClearing.All;
            for (int i = 0; i < clearings.Count && density > 0f; i++)
                density *= clearings[i].Density(world);
            return density;
        }

        private void AddChunk(Mesh mesh, Vector3 corner)
        {
            var chunk = new GameObject(mesh.name) { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(chunk, gameObject.scene);
            chunk.transform.SetPositionAndRotation(corner, Quaternion.identity);
            chunk.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = chunk.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.allowOcclusionWhenDynamic = false;
            _chunks.Add(chunk);
            _meshes.Add(mesh);
        }

        private void Clear()
        {
            foreach (GameObject chunk in _chunks)
                Remove(chunk);
            foreach (Mesh mesh in _meshes)
                Remove(mesh);
            _chunks.Clear();
            _meshes.Clear();
            Remove(_material);
            _material = null;
        }

        /** <summary>Destroys something made, in Play Mode or in the Editor alike.</summary> */
        private static void Remove(Object made)
        {
            if (made == null)
                return;
            if (Application.isPlaying)
                Object.Destroy(made);
            else
                DestroyImmediate(made);
        }

        /** <summary>The ground's height under a point, asked once per place: a ray down against the ground layers, or flat with none.</summary> */
        private sealed class GroundProbe
        {
            private readonly LayerMask _layers;
            private readonly float _flat;
            private Vector2 _asked = new(float.NaN, float.NaN);
            private bool _hit;
            private float _height;

            public GroundProbe(LayerMask layers, float flat)
            {
                _layers = layers;
                _flat = flat;
            }

            public bool Hits(Vector2 world)
            {
                Ask(world);
                return _hit;
            }

            public float HeightAt(Vector2 world)
            {
                Ask(world);
                return _height;
            }

            private void Ask(Vector2 world)
            {
                if (world == _asked)
                    return;
                _asked = world;
                if (_layers.value == 0)
                {
                    _hit = true;
                    _height = _flat;
                    return;
                }
                _hit = Physics.Raycast(new Vector3(world.x, _flat + RayHeight, world.y), Vector3.down, out RaycastHit hit, RayLength, _layers, QueryTriggerInteraction.Ignore);
                _height = _hit ? hit.point.y : _flat;
            }
        }

        #endregion
    }
}
