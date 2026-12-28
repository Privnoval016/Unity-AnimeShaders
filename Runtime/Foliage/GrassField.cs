using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AnimeShaders
{
    /**
     * <summary>A field of grass over the ground: chunks of seeded blade tufts built when it is switched on (in the Editor
     * too) and taken down when it is switched off. Before each camera draws, a chunk is left drawing only the tufts that
     * can stand at its distance, which allocates nothing. The chunks are hidden,
     * never saved, in this object's scene and on its layer, standing in world space at this object's height (so this object's scale and
     * turn never reach them, and the heights the mesh holds at half precision stay small).<para>It builds again a moment
     * after anything it reads changes in the Editor (its fields, its object moved, a clearing, the settings, the ground
     * material, the template material); after reimporting one of the ground's textures, press Rebuild.</para> Its colour is the
     * ground's: the runtime material is the settings' template with the ground material's values copied over it, and the
     * ground's answer at each tuft is baked into a small map as it builds.</summary>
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

        [Tooltip("The layers the ground is on: each tuft stands where a ray down meets them, and none grows where it meets nothing. The ray looks 50 m above and below this object. Nothing: flat at this object's height.")]
        [SerializeField] private LayerMask groundLayers;

        [Tooltip("Optional: a readable texture over the field whose red channel scales how much grows (black: none). None: everywhere.")]
        [SerializeField] private Texture2D densityMask;

        #endregion

        #region Private Fields

        private static readonly List<GrassField> _fields = new();

        /** <summary>Metres above and below the field's own height the ground is looked for.</summary> */
        private const float GroundReach = 50f;

        private bool _buildAsked;
        private readonly List<GrassChunk> _chunks = new();
        private Material _material;
        private GrassGroundMap _ground;
#if UNITY_EDITOR
        private int _materialEdits;
#endif

        #endregion

        #region Properties

        /** <summary>The material the chunks draw with, or null while nothing is built.</summary> */
        public Material Material => _material;

        /** <summary>How many chunks are built.</summary> */
        public int ChunkCount => _chunks.Count;

        /** <summary>How many tufts it holds, drawn or not, and the bytes of their meshes: both grow with the field's area, not with what is in view.</summary> */
        internal (int tufts, long bytes) Held
        {
            get
            {
                int tufts = 0;
                long bytes = 0;
                foreach (GrassChunk chunk in _chunks)
                {
                    tufts += chunk.Tufts;
                    bytes += chunk.Bytes;
                }
                return (tufts, bytes);
            }
        }

        /** <summary>The baked ground map, or null where nothing was baked (the grass then asks the ground at every vertex).</summary> */
        internal RenderTexture GroundMap => _ground?.Texture;

        /** <summary>Draws every tuft whatever the camera: what drawing the standing ones alone is compared against.</summary> */
        internal bool DrawsEverything { get; set; }

        #endregion

        #region MonoBehaviour Callbacks

        private void OnEnable()
        {
            _fields.Add(this);
            transform.hasChanged = false;
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            Build();
        }

        private void OnDisable()
        {
            _fields.Remove(this);
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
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

        /** <summary>Takes the field down and, if it is switched on, builds it again from its settings, ground and clearings.</summary> */
        public void Build()
        {
            Clear();
            if (!isActiveAndEnabled || settings == null || settings.TemplateMaterial == null || groundMaterial == null)
                return;

            _material = new Material(settings.TemplateMaterial) { name = settings.TemplateMaterial.name + " (field)", hideFlags = HideFlags.DontSave };
            _material.CopyMatchingPropertiesFromMaterial(groundMaterial);
            _material.SetFloat(AnimeShaderIds.MaterialProperties.GrassBaked, 0f);
#if UNITY_EDITOR
            _materialEdits = MaterialEdits();
#endif
            GrassMaterial.ApplySettings(_material, settings);

            float chunk = settings.ChunkSize;
            Vector3 centre = transform.position;
            var min = new Vector2(centre.x - size.x * 0.5f, centre.z - size.y * 0.5f);
            int columns = Mathf.CeilToInt(size.x / chunk);
            int rows = Mathf.CeilToInt(size.y / chunk);
            var ground = new GroundProbe(groundLayers, centre.y);
            float cleared = ClearedRadius(out Vector2 circleCentre);
            float baseHeight = centre.y;
            var roots = new List<Vector2>();
            for (int x = 0; x < columns; x++)
            for (int z = 0; z < rows; z++)
            {
                var corner = new Vector2(min.x + x * chunk, min.y + z * chunk);
                var chunkSize = new Vector2(Mathf.Min(chunk, min.x + size.x - corner.x), Mathf.Min(chunk, min.y + size.y - corner.y));
                Vector2Int place = Vector2Int.FloorToInt(corner / chunk);
                var tufts = new GrassTufts();
                Mesh mesh = GrassMeshBuilder.Build(new GrassBuild(settings, place, corner, chunkSize, world => ground.HeightAt(world) - baseHeight,
                    world => (world - circleCentre).sqrMagnitude < cleared * cleared ? 0f : Density(world, ground, min), roots.Count), tufts);
                if (mesh == null)
                    continue;
                foreach (Vector3 root in tufts.Roots)
                    roots.Add(corner + new Vector2(root.x, root.z));
                AddChunk(mesh, tufts, new Vector3(corner.x, baseHeight, corner.y));
            }
            if (GrassGroundMap.Fits(roots.Count))
                _ground = new GrassGroundMap(_material, roots);
            else if (roots.Count > 0 && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                Debug.LogWarning($"{name}: {roots.Count} tufts cannot be baked here, so the grass costs far more.", this);
        }

        /** <summary>Leaves each chunk drawing the tufts that can stand for a camera at <paramref name="eye" />. Allocates nothing.</summary> */
        internal void Stand(Vector3 eye)
        {
            if (_chunks.Count == 0)
                return;
            var standing = new GrassStanding(_material, (AnimeTierDrop)(int)Shader.GetGlobalFloat(AnimeShaderIds.Director.TierDrops));
            for (int i = 0; i < _chunks.Count; i++)
            {
                if (DrawsEverything)
                    _chunks[i].DrawAll();
                else
                    _chunks[i].Stand(standing, eye);
            }
        }

        #endregion

        #region Event Handlers

        private void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType == CameraType.Preview || camera.scene.IsValid() && camera.scene != gameObject.scene)
                return;
#if UNITY_EDITOR
            BuildAfterMaterialEdits();
#endif
            if (_ground != null && !_ground.Texture.IsCreated())
                _ground.Bake();
            Stand(camera.transform.position);
        }

        #endregion

        #region Helpers

#if UNITY_EDITOR
        /** <summary>Asks for a build once the ground or the template has been edited since the last: the field draws with a copy of both.</summary> */
        internal void BuildAfterMaterialEdits()
        {
            if (_material == null || groundMaterial == null || settings == null || settings.TemplateMaterial == null)
                return;
            int edits = MaterialEdits();
            if (edits == _materialEdits)
                return;
            _materialEdits = edits;
            RequestBuild();
        }

        private int MaterialEdits()
        {
            return UnityEditor.EditorUtility.GetDirtyCount(groundMaterial) + UnityEditor.EditorUtility.GetDirtyCount(settings.TemplateMaterial);
        }
#endif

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

        private void AddChunk(Mesh mesh, GrassTufts tufts, Vector3 corner)
        {
            var chunk = new GameObject(mesh.name) { hideFlags = HideFlags.HideAndDontSave, layer = gameObject.layer };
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
            _chunks.Add(new GrassChunk(chunk, renderer, mesh, tufts, corner));
        }

        private void Clear()
        {
            foreach (GrassChunk chunk in _chunks)
            {
                MadeObject.Destroy(chunk.Holder);
                MadeObject.Destroy(chunk.Mesh);
            }
            _chunks.Clear();
            _ground?.Dispose();
            _ground = null;
            MadeObject.Destroy(_material);
            _material = null;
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
                _hit = Physics.Raycast(new Vector3(world.x, _flat + GroundReach, world.y), Vector3.down, out RaycastHit hit, GroundReach * 2f, _layers, QueryTriggerInteraction.Ignore);
                _height = _hit ? hit.point.y : _flat;
            }
        }

        #endregion
    }
}
