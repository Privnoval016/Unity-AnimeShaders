using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace AnimeShaders
{
    /**
     * <summary>Builds a mesh of seeded quads for <c>Anime/Motes</c>, the same for the same count and seed. The shader
     * places each quad, so the mesh holds only what tells one mote from the next.<para>Per vertex (24 bytes): the
     * position is the mote's place in its box, 0 to 1 on each axis, the same for its four corners; uv0, in half floats,
     * is (corner x, corner y, the mote's draw for the share, its draw for size); uv1, in bytes, is (three wander phases,
     * the wander rate's draw). The share draws are spread evenly over 0 to 1.</para></summary>
     */
    internal static class MoteMeshBuilder
    {
        #region Properties

        /** <summary>Vertices in one mote.</summary> */
        public const int MoteVertices = 4;

        /** <summary>Indices in one mote: two triangles.</summary> */
        public const int MoteIndices = 6;

        /** <summary>The bytes of one vertex: a full-float position, a half-float four-part uv and a byte one.</summary> */
        public const int VertexBytes = 24;

        /** <summary>The side of the built bounds, in metres: the shader moves the quads anywhere round the camera, so they are never culled.</summary> */
        public const float NeverCulled = 100000f;

        #endregion

        #region Private Fields

        /** <summary>The vertex layout: position, then the two uvs.</summary> */
        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 4),
            new(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4),
        };

        #endregion

        #region Public API

        /**
         * <summary>A mesh of <paramref name="count" /> motes, marked not to be saved, for the caller to destroy; null for
         * a count of 0 or less. Its bounds are <see cref="NeverCulled" /> a side.</summary>
         */
        public static Mesh Build(int count, int seed)
        {
            if (count <= 0)
                return null;
            var random = new Random(seed);
            var vertices = new MoteVertex[count * MoteVertices];
            var indices = new List<int>(count * MoteIndices);
            for (int mote = 0; mote < count; mote++)
            {
                AddMote(vertices, mote, count, random);
                AddQuad(indices, mote * MoteVertices);
            }
            return ToMesh(vertices, indices);
        }

        #endregion

        #region Helpers

        private static void AddMote(MoteVertex[] vertices, int mote, int count, Random random)
        {
            var place = new Vector3(Next(random), Next(random), Next(random));
            float share = (mote + 0.5f) / count;
            float size = Next(random);
            var phases = new Color(Next(random), Next(random), Next(random), Next(random));
            for (int corner = 0; corner < MoteVertices; corner++)
            {
                var uv = new Vector4((corner & 1) == 0 ? -1f : 1f, corner < 2 ? -1f : 1f, share, size);
                vertices[mote * MoteVertices + corner] = new MoteVertex(place, uv, phases);
            }
        }

        private static float Next(Random random)
        {
            return (float)random.NextDouble();
        }

        private static void AddQuad(List<int> indices, int first)
        {
            indices.Add(first);
            indices.Add(first + 2);
            indices.Add(first + 1);
            indices.Add(first + 1);
            indices.Add(first + 2);
            indices.Add(first + 3);
        }

        private static Mesh ToMesh(MoteVertex[] vertices, List<int> indices)
        {
            var mesh = new Mesh
            {
                name = $"Motes {vertices.Length / MoteVertices}",
                hideFlags = HideFlags.DontSave,
                indexFormat = vertices.Length > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16,
            };
            mesh.SetVertexBufferParams(vertices.Length, Layout);
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Length);
            mesh.SetTriangles(indices, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * NeverCulled);
            return mesh;
        }

        /** <summary>One vertex as the layout packs it.</summary> */
        private readonly struct MoteVertex
        {
            private readonly Vector3 _place;
            private readonly ushort _cornerX, _cornerY, _share, _size;
            private readonly Color32 _phases;

            public MoteVertex(Vector3 place, Vector4 uv, Color phases)
            {
                _place = place;
                _cornerX = Mathf.FloatToHalf(uv.x);
                _cornerY = Mathf.FloatToHalf(uv.y);
                _share = Mathf.FloatToHalf(uv.z);
                _size = Mathf.FloatToHalf(uv.w);
                _phases = phases;
            }
        }

        #endregion
    }
}
