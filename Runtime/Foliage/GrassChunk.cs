using UnityEngine;
using UnityEngine.Rendering;

namespace AnimeShaders
{
    /** <summary>One built chunk of a field: its hidden renderer and mesh, and how much of the mesh is drawn.</summary> */
    internal sealed class GrassChunk
    {
        #region Private Fields

        /** <summary>Metres taken off the nearest distance, so rounding never drops a tuft at a boundary.</summary> */
        private const float Slack = 0.01f;

        private const MeshUpdateFlags Unchecked = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontResetBoneBounds;

        private readonly GrassTufts _tufts;
        private readonly Bounds _roots;
        private readonly Bounds _bounds;
        private int _drawn;

        #endregion

        #region Properties

        /** <summary>The hidden object it stands on.</summary> */
        public GameObject Holder { get; }

        /** <summary>What draws it.</summary> */
        public MeshRenderer Renderer { get; }

        /** <summary>Its tufts, for the field to destroy.</summary> */
        public Mesh Mesh { get; }

        /** <summary>How many tufts it holds, drawn or not.</summary> */
        public int Tufts => _tufts.Draws.Count;

        /** <summary>The bytes of its vertices and indices.</summary> */
        public long Bytes { get; }

        #endregion

        #region Public API

        /** <summary>A chunk drawing all of <paramref name="mesh" />, its holder standing at <paramref name="corner" />.</summary> */
        public GrassChunk(GameObject holder, MeshRenderer renderer, Mesh mesh, GrassTufts tufts, Vector3 corner)
        {
            Holder = holder;
            Renderer = renderer;
            Mesh = mesh;
            _tufts = tufts;
            _bounds = mesh.bounds;
            _drawn = tufts.Draws.Count;
            Bytes = (long)mesh.vertexCount * GrassMeshBuilder.VertexBytes + (long)mesh.GetIndexCount(0) * (mesh.indexFormat == IndexFormat.UInt32 ? sizeof(uint) : sizeof(ushort));
            _roots = new Bounds(corner + tufts.Roots[0], Vector3.zero);
            foreach (Vector3 root in tufts.Roots)
                _roots.Encapsulate(corner + root);
        }

        /** <summary>Draws what can stand for a camera at <paramref name="eye" />; nothing, and no draw call, where none can.</summary> */
        public void Stand(in GrassStanding standing, Vector3 eye)
        {
            Draw(standing.Drawn(_tufts.Draws, Mathf.Max(0f, Mathf.Sqrt(_roots.SqrDistance(eye)) - Slack)));
        }

        /** <summary>Draws every tuft.</summary> */
        public void DrawAll()
        {
            Draw(_tufts.Draws.Count);
        }

        #endregion

        #region Helpers

        private void Draw(int tufts)
        {
            Renderer.forceRenderingOff = tufts == 0;
            if (tufts == 0 || tufts == _drawn)
                return;
            _drawn = tufts;
            int indices = _tufts.IndexEnds[tufts - 1];
            var part = new SubMeshDescriptor(0, indices)
            {
                bounds = _bounds,
                vertexCount = indices / GrassMeshBuilder.BladeIndices * GrassMeshBuilder.BladeVertices,
            };
            Mesh.SetSubMesh(0, part, Unchecked);
        }

        #endregion
    }
}
