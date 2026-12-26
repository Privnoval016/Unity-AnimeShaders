using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AnimeShaders.Tests
{
    /**
     * <summary>A chunk of grass, on made settings: the same build gives the same mesh, tufts follow density and area,
     * roots stay in the chunk and out of cleared ground, each blade carries its shares, root and height, the bounds hold
     * it with room to sway, tufts are in shuffled order, and the mesh is never saved.</summary>
     */
    public class GrassMeshTests
    {
        #region Private Fields

        private const float Density = 20f;
        private const int Blades = 3;
        private const float TuftRadius = 0.08f;
        private const float MinHeight = 0.3f;
        private const float MaxHeight = 0.5f;
        private const float MinWidth = 0.02f;
        private const float MaxWidth = 0.04f;
        private const float Lean = 40f;
        private const float Tolerance = 1e-4f;

        /** <summary>How far a value packed at half precision may read off: under 1/1024 of a chunk-sized number, with room.</summary> */
        private const float HalfTolerance = 0.01f;

        private static readonly Vector2 Corner = new(-12f, 5f);
        private static readonly Vector2 Size = new(8f, 6f);

        private readonly List<Object> _made = new();

        private GrassSettings _settings;

        #endregion

        #region Helpers

        private static float Slope(Vector2 world)
        {
            return world.x * 0.1f + world.y * 0.05f;
        }

        private static void Whole(Object target, string field, int value)
        {
            SerializedFields.Set(target, field, property => property.intValue = value);
        }

        private static void Number(Object target, string field, float value)
        {
            SerializedFields.Set(target, field, property => property.floatValue = value);
        }

        private Mesh Build(Vector2Int chunk = default, Func<Vector2, float> heightAt = null, Func<Vector2, float> densityAt = null)
        {
            Mesh mesh = GrassMeshBuilder.Build(new GrassBuild(_settings, chunk, Corner, Size, heightAt, densityAt));
            if (mesh != null)
                _made.Add(mesh);
            return mesh;
        }

        private static List<Vector4> Uvs(Mesh mesh, int channel)
        {
            var uvs = new List<Vector4>();
            mesh.GetUVs(channel, uvs);
            return uvs;
        }

        /** <summary>Each tuft's root, in the order the mesh holds them.</summary> */
        private static List<Vector3> Roots(Mesh mesh)
        {
            var roots = new List<Vector3>();
            foreach (Vector4 uv in Uvs(mesh, 1))
                if (roots.Count == 0 || roots[^1] != (Vector3)uv)
                    roots.Add(uv);
            return roots;
        }

        /** <summary>How closely the values follow their place in the list, -1 to 1.</summary> */
        private static float Correlation(IReadOnlyList<float> values)
        {
            float meanPlace = (values.Count - 1) * 0.5f;
            float mean = 0f;
            foreach (float value in values)
                mean += value / values.Count;
            float together = 0f;
            float places = 0f;
            float spread = 0f;
            for (int i = 0; i < values.Count; i++)
            {
                together += (i - meanPlace) * (values[i] - mean);
                places += (i - meanPlace) * (i - meanPlace);
                spread += (values[i] - mean) * (values[i] - mean);
            }
            return together / Mathf.Sqrt(places * spread);
        }

        #endregion

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<GrassSettings>();
            _made.Add(_settings);
            Number(_settings, "density", Density);
            Whole(_settings, "minBlades", Blades);
            Whole(_settings, "maxBlades", Blades);
            Number(_settings, "tuftRadius", TuftRadius);
            Number(_settings, "minHeight", MinHeight);
            Number(_settings, "maxHeight", MaxHeight);
            Number(_settings, "minWidth", MinWidth);
            Number(_settings, "maxWidth", MaxWidth);
            Number(_settings, "maxLean", Lean);
            Whole(_settings, "seed", 7);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
                if (made != null)
                    Object.DestroyImmediate(made);
            _made.Clear();
        }

        [Test]
        public void TheSameBuild_GivesTheSameMesh_AnotherChunkOrSeedDoesNot()
        {
            Mesh first = Build(new Vector2Int(2, -1));
            Mesh again = Build(new Vector2Int(2, -1));
            CollectionAssert.AreEqual(first.vertices, again.vertices);
            CollectionAssert.AreEqual(first.triangles, again.triangles);
            CollectionAssert.AreEqual(Uvs(first, 0), Uvs(again, 0));
            CollectionAssert.AreEqual(Uvs(first, 1), Uvs(again, 1));

            CollectionAssert.AreNotEqual(first.vertices, Build(new Vector2Int(-1, 2)).vertices, "another chunk");
            Whole(_settings, "seed", 8);
            CollectionAssert.AreNotEqual(first.vertices, Build(new Vector2Int(2, -1)).vertices, "another seed");
        }

        [Test]
        public void Tufts_FollowDensityTimesArea()
        {
            int expected = Mathf.RoundToInt(Density * Size.x * Size.y);
            Mesh mesh = Build();
            Assert.AreEqual(expected, Roots(mesh).Count);
            Assert.AreEqual(expected * Blades * GrassMeshBuilder.BladeVertices, mesh.vertexCount);
            Assert.AreEqual(expected * Blades * GrassMeshBuilder.BladeIndices, mesh.triangles.Length);

            Assert.AreEqual(expected * 0.25f, Roots(Build(densityAt: _ => 0.25f)).Count, expected * 0.05f, "a quarter chance keeps about a quarter");
        }

        [Test]
        public void NoTufts_GiveNoMesh()
        {
            Assert.IsNull(Build(densityAt: _ => 0f), "cleared everywhere");
            Number(_settings, "density", 0f);
            Assert.IsNull(Build(), "no density");
        }

        [Test]
        public void ClearedGround_HoldsNoRoot_AndTheRestIsUnmoved()
        {
            float middle = Corner.x + Size.x * 0.5f;
            List<Vector3> whole = Roots(Build());
            List<Vector3> half = Roots(Build(densityAt: world => world.x < middle ? 0f : 1f));
            Assert.IsFalse(half.Exists(root => Corner.x + root.x < middle - HalfTolerance), "no root on the cleared half");
            List<Vector3> expected = whole.FindAll(root => Corner.x + root.x >= middle + HalfTolerance);
            Assert.That(expected.Count, Is.InRange(1, whole.Count - 1));
            CollectionAssert.AreEqual(expected, half.FindAll(root => Corner.x + root.x >= middle + HalfTolerance), "the rest stand where they did (roots read at half precision, so the edge's own are left out)");
        }

        [Test]
        public void EveryRoot_IsInTheChunk_AtTheGroundsHeight()
        {
            List<Vector3> roots = Roots(Build(heightAt: Slope));
            Assert.IsNotEmpty(roots);
            foreach (Vector3 root in roots)
            {
                Assert.That(root.x, Is.InRange(0f, Size.x));
                Assert.That(root.z, Is.InRange(0f, Size.y));
                Assert.AreEqual(Slope(Corner + new Vector2(root.x, root.z)), root.y, HalfTolerance);
            }
        }

        [Test]
        public void EachBlade_CarriesItsSharesRootAndHeight()
        {
            Mesh mesh = Build(heightAt: Slope);
            Vector3[] positions = mesh.vertices;
            List<Vector4> blade = Uvs(mesh, 0);
            List<Vector4> root = Uvs(mesh, 1);
            float[] shares = { 0f, 0f, 0.5f, 0.5f, 1f };
            float[] sides = { -1f, 1f, -1f, 1f, 0f };
            Assert.Greater(positions.Length, 0);
            for (int first = 0; first < positions.Length; first += GrassMeshBuilder.BladeVertices)
            {
                float height = root[first].w;
                Assert.That(height, Is.InRange(MinHeight - HalfTolerance, MaxHeight + HalfTolerance));
                Assert.That(Vector3.Distance(positions[first], positions[first + 1]), Is.InRange(MinWidth - Tolerance, MaxWidth + Tolerance));
                Vector3 foot = (positions[first] + positions[first + 1]) * 0.5f;
                Vector3 tuft = root[first];
                Assert.LessOrEqual(Vector3.Distance(foot, tuft), TuftRadius + HalfTolerance, "a blade takes root within its tuft");
                Vector3 tip = positions[first + 4];
                Assert.LessOrEqual(new Vector2(tip.x - foot.x, tip.z - foot.z).magnitude, height * Mathf.Tan(Lean * Mathf.Deg2Rad) + HalfTolerance);
                for (int i = 0; i < GrassMeshBuilder.BladeVertices; i++)
                {
                    Vector4 uv = blade[first + i];
                    Assert.AreEqual(shares[i], uv.x, Tolerance, "height share");
                    Assert.AreEqual(sides[i], uv.y, "side");
                    Assert.That(uv.z, Is.InRange(0f, 1f));
                    Assert.That(uv.w, Is.InRange(0f, 1f));
                    Assert.AreEqual(root[first], root[first + i]);
                    Assert.AreEqual(tuft.y + height * shares[i], positions[first + i].y, HalfTolerance, "as high as its share");
                }
            }
        }

        [Test]
        public void AVertex_TakesThirtyTwoBytes_WithNoNormal()
        {
            Mesh mesh = Build();
            Assert.AreEqual(GrassMeshBuilder.VertexBytes, mesh.GetVertexBufferStride(0), "position, two four-part half-float uvs and the two-part one");
            Assert.IsFalse(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal), "the shader takes up; no normal is stored");
        }

        [Test]
        public void TheBounds_HoldEveryVertexWithRoomToSway()
        {
            Mesh mesh = Build(heightAt: Slope);
            float padding = MaxHeight + GrassMeshBuilder.SwayMargin;
            Bounds inner = mesh.bounds;
            inner.Expand(-2f * padding + Tolerance);
            foreach (Vector3 position in mesh.vertices)
                Assert.IsTrue(inner.Contains(position), $"{position:F4} is not {padding} m inside {mesh.bounds}");
        }

        [Test]
        public void Tufts_AreInShuffledOrder()
        {
            List<Vector3> roots = Roots(Build());
            Assert.Greater(roots.Count, 500);
            Assert.Less(Mathf.Abs(Correlation(roots.ConvertAll(root => root.x))), 0.15f, "x follows the order");
            Assert.Less(Mathf.Abs(Correlation(roots.ConvertAll(root => root.z))), 0.15f, "z follows the order");
        }

        [Test]
        public void Tufts_AreOrderedByTheirDraw_AndCarryTheirSlot()
        {
            const int First = GrassMeshBuilder.SlotColumns - 3;
            var tufts = new GrassTufts();
            Mesh mesh = GrassMeshBuilder.Build(new GrassBuild(_settings, default, Corner, Size, firstSlot: First), tufts);
            _made.Add(mesh);
            var slots = new List<Vector2>();
            mesh.GetUVs(2, slots);
            List<Vector4> blade = Uvs(mesh, 0);
            int[] triangles = mesh.triangles;
            Assert.Greater(tufts.Draws.Count, 500);
            Assert.AreEqual(triangles.Length, tufts.IndexEnds[^1]);

            int start = 0;
            float before = 0f;
            for (int tuft = 0; tuft < tufts.Draws.Count; tuft++)
            {
                Assert.GreaterOrEqual(tufts.Draws[tuft], before, "a leading run of tufts is the lowest draws");
                before = tufts.Draws[tuft];
                int slot = First + tuft;
                var texel = new Vector2(slot % GrassMeshBuilder.SlotColumns, slot / GrassMeshBuilder.SlotColumns);
                for (int i = start; i < tufts.IndexEnds[tuft]; i++)
                {
                    Assert.AreEqual(tufts.Draws[tuft], blade[triangles[i]].z, "the tuft's indices reach only its own vertices");
                    Assert.AreEqual(texel, slots[triangles[i]]);
                }
                start = tufts.IndexEnds[tuft];
            }
        }

        [Test]
        public void ALargeChunk_UsesWideIndices()
        {
            Mesh small = Build();
            Assert.LessOrEqual(small.vertexCount, ushort.MaxValue);
            Assert.AreEqual(IndexFormat.UInt16, small.indexFormat);

            Number(_settings, "density", ushort.MaxValue * 1.5f / (Size.x * Size.y * Blades * GrassMeshBuilder.BladeVertices));
            Mesh large = Build();
            Assert.Greater(large.vertexCount, ushort.MaxValue);
            Assert.AreEqual(IndexFormat.UInt32, large.indexFormat);
            Assert.AreEqual(large.vertexCount - 1, Mathf.Max(large.triangles));
        }

        [Test]
        public void TheCeiling_IsWhatAFullChunkHolds()
        {
            const float Side = 8f;
            Mesh mesh = GrassMeshBuilder.Build(new GrassBuild(_settings, default, Corner, new Vector2(Side, Side)));
            _made.Add(mesh);
            GrassSettings.ChunkCeiling(Density, Side, Blades, out int tufts, out long bytes);
            Assert.AreEqual(Roots(mesh).Count, tufts);
            int indexBytes = mesh.indexFormat == IndexFormat.UInt32 ? sizeof(uint) : sizeof(ushort);
            Assert.AreEqual((long)mesh.vertexCount * mesh.GetVertexBufferStride(0) + (long)mesh.GetIndexCount(0) * indexBytes, bytes);
        }

        [Test]
        public void TheMesh_IsNeverSaved()
        {
            Assert.AreEqual(HideFlags.DontSave, Build().hideFlags);
        }
    }
}
