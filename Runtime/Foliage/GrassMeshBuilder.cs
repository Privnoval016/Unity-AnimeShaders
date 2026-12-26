using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AnimeShaders
{
    /** <summary>One chunk of grass to build: where it is, what it is made of and what the ground under it is like.</summary> */
    public readonly struct GrassBuild
    {
        #region Properties

        /** <summary>What the grass is made of.</summary> */
        public GrassSettings Settings { get; }

        /** <summary>The chunk's whole-number place in its field; with the settings' seed it decides the layout.</summary> */
        public Vector2Int Chunk { get; }

        /** <summary>The chunk's lowest corner in the world, across x and z.</summary> */
        public Vector2 Corner { get; }

        /** <summary>The chunk's size across x and z, in metres.</summary> */
        public Vector2 Size { get; }

        /** <summary>The ground's world height at a world (x, z); null is flat ground at 0.</summary> */
        public Func<Vector2, float> HeightAt { get; }

        /** <summary>The chance, 0 to 1, that a tuft grows at a world (x, z); null is 1 everywhere.</summary> */
        public Func<Vector2, float> DensityAt { get; }

        #endregion

        #region Public API

        /** <summary>A chunk of <paramref name="size" /> from <paramref name="corner" />.</summary> */
        public GrassBuild(GrassSettings settings, Vector2Int chunk, Vector2 corner, Vector2 size,
            Func<Vector2, float> heightAt = null, Func<Vector2, float> densityAt = null)
        {
            Settings = settings;
            Chunk = chunk;
            Corner = corner;
            Size = size;
            HeightAt = heightAt;
            DensityAt = densityAt;
        }

        #endregion
    }

    /**
     * <summary>Builds a chunk of grass as one mesh of seeded blade tufts, the same every time for the same build. The
     * mesh is in the chunk's own space: x and z from its corner, y the world height, so it sits at (corner x, 0, corner
     * z).<para>Per vertex (28 bytes, no normal: the shader takes up): the position in full floats; uv0, in half floats, is (height share 0 at the root to 1 at the tip, side -1 or 1 and 0 at
     * the tip, the tuft's random, the blade's random); uv1, in half floats, is (the tuft's root, the blade's height in metres). Tufts are
     * in shuffled order, so any leading run of them is spread over the whole chunk.</para></summary>
     */
    public static class GrassMeshBuilder
    {
        #region Properties

        /** <summary>Vertices in one blade: two at the root, two halfway, one at the tip.</summary> */
        public const int BladeVertices = 5;

        /** <summary>Indices in one blade: three triangles.</summary> */
        public const int BladeIndices = 9;

        /** <summary>The bytes of one vertex: a full-float position and two half-float four-part uvs.</summary> */
        public const int VertexBytes = 28;

        /** <summary>Metres the bounds reach past the tallest blade, for what sway and bending move.</summary> */
        public const float SwayMargin = 0.25f;

        #endregion

        #region Private Fields

        private const float MidShare = 0.5f;
        private const float MidWidth = 0.7f;
        private const float Twist = 45f;

        #endregion

        #region Public API

        /** <summary>How far the built bounds reach past the blades on every side, in metres.</summary> */
        public static float BoundsPadding(GrassSettings settings)
        {
            return settings.HeightRange.y + SwayMargin;
        }

        /**
         * <summary>The chunk's mesh, marked not to be saved, for the caller to destroy; null where no tuft grows.</summary>
         * <exception cref="ArgumentNullException">The build has no settings.</exception>
         */
        public static Mesh Build(GrassBuild build)
        {
            if (build.Settings == null)
                throw new ArgumentNullException(nameof(build), "A grass build needs settings.");
            var blades = new Blades();
            int chunkSeed = Mix(Mix(build.Settings.Seed, build.Chunk.x), build.Chunk.y);
            PlaceTufts(build, chunkSeed, blades);
            return blades.Positions.Count == 0 ? null : ToMesh(build, blades);
        }

        #endregion

        #region Helpers

        private static int Mix(int seed, int value)
        {
            unchecked
            {
                uint mixed = (uint)seed * 0x9E3779B1u + (uint)value;
                mixed = (mixed ^ (mixed >> 16)) * 0x85EBCA6Bu;
                mixed = (mixed ^ (mixed >> 13)) * 0xC2B2AE35u;
                return (int)(mixed ^ (mixed >> 16));
            }
        }

        private static void PlaceTufts(GrassBuild build, int chunkSeed, Blades blades)
        {
            float wanted = build.Settings.Density * Mathf.Max(0f, build.Size.x) * Mathf.Max(0f, build.Size.y);
            var random = new GrassRandom(chunkSeed);
            int count = Mathf.FloorToInt(wanted);
            if (random.Value() < wanted - count)
                count++;
            if (count == 0)
                return;

            int columns = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(count * build.Size.x / build.Size.y)));
            int rows = Mathf.CeilToInt(count / (float)columns);
            int[] cells = Shuffled(columns * rows, ref random);
            var cellSize = new Vector2(build.Size.x / columns, build.Size.y / rows);
            for (int tuft = 0; tuft < count; tuft++)
            {
                var own = new GrassRandom(Mix(chunkSeed, cells[tuft]));
                var local = new Vector2((cells[tuft] % columns + own.Value()) * cellSize.x, (cells[tuft] / columns + own.Value()) * cellSize.y);
                AddTuft(build, local, own, blades);
            }
        }

        private static int[] Shuffled(int length, ref GrassRandom random)
        {
            var order = new int[length];
            for (int i = 0; i < length; i++)
                order[i] = i;
            for (int i = length - 1; i > 0; i--)
            {
                int other = random.Whole(0, i);
                (order[i], order[other]) = (order[other], order[i]);
            }
            return order;
        }

        private static void AddTuft(GrassBuild build, Vector2 local, GrassRandom random, Blades blades)
        {
            Vector2 world = build.Corner + local;
            float chance = build.DensityAt?.Invoke(world) ?? 1f;
            if (random.Value() >= chance)
                return;

            var root = new Vector3(local.x, build.HeightAt?.Invoke(world) ?? 0f, local.y);
            float tuftRandom = random.Value();
            Vector2Int range = build.Settings.BladesPerTuft;
            int count = random.Whole(range.x, range.y);
            float turn = random.Value() * 360f;
            for (int blade = 0; blade < count; blade++)
                AddBlade(build.Settings, root, tuftRandom, turn + 360f * blade / count, ref random, blades);
        }

        private static void AddBlade(GrassSettings settings, Vector3 root, float tuftRandom, float around, ref GrassRandom random, Blades blades)
        {
            Vector3 outward = Quaternion.Euler(0f, around, 0f) * Vector3.forward;
            Vector3 foot = root + outward * (settings.TuftRadius * Mathf.Sqrt(random.Value()));
            float height = random.Between(settings.HeightRange);
            float halfWidth = random.Between(settings.WidthRange) * 0.5f;
            float lean = Mathf.Tan(random.Value() * settings.MaxLean * Mathf.Deg2Rad) * height;
            Vector3 side = Quaternion.Euler(0f, around + (random.Value() * 2f - 1f) * Twist, 0f) * Vector3.right;
            float bladeRandom = random.Value();

            int first = blades.Positions.Count;
            var shape = new Vector4(root.x, root.y, root.z, height);
            Vector3 middle = foot + Vector3.up * (height * MidShare) + outward * (lean * MidShare * MidShare);
            blades.Add(foot - side * halfWidth, new Vector4(0f, -1f, tuftRandom, bladeRandom), shape);
            blades.Add(foot + side * halfWidth, new Vector4(0f, 1f, tuftRandom, bladeRandom), shape);
            blades.Add(middle - side * (halfWidth * MidWidth), new Vector4(MidShare, -1f, tuftRandom, bladeRandom), shape);
            blades.Add(middle + side * (halfWidth * MidWidth), new Vector4(MidShare, 1f, tuftRandom, bladeRandom), shape);
            blades.Add(foot + Vector3.up * height + outward * lean, new Vector4(1f, 0f, tuftRandom, bladeRandom), shape);
            blades.Triangle(first, first + 2, first + 1);
            blades.Triangle(first + 1, first + 2, first + 3);
            blades.Triangle(first + 2, first + 4, first + 3);
        }

        private static Mesh ToMesh(GrassBuild build, Blades blades)
        {
            var mesh = new Mesh
            {
                name = $"Grass {build.Chunk.x},{build.Chunk.y}",
                hideFlags = HideFlags.DontSave,
                indexFormat = blades.Positions.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16,
            };
            int count = blades.Positions.Count;
            mesh.SetVertexBufferParams(count, Layout);
            var vertices = new GrassVertex[count];
            for (int i = 0; i < count; i++)
                vertices[i] = new GrassVertex(blades.Positions[i], blades.Blade[i], blades.Root[i]);
            mesh.SetVertexBufferData(vertices, 0, 0, count);
            mesh.SetIndices(blades.Indices, MeshTopology.Triangles, 0, false);

            var bounds = new Bounds(blades.Positions[0], Vector3.zero);
            foreach (Vector3 position in blades.Positions)
                bounds.Encapsulate(position);
            bounds.Expand(BoundsPadding(build.Settings) * 2f);
            mesh.bounds = bounds;
            return mesh;
        }

        /** <summary>The vertex layout: position, then the two uvs at half precision.</summary> */
        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 4),
            new(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 4),
        };

        /** <summary>One vertex as the layout packs it.</summary> */
        private readonly struct GrassVertex
        {
            private readonly Vector3 _position;
            private readonly ushort _bladeX, _bladeY, _bladeZ, _bladeW;
            private readonly ushort _rootX, _rootY, _rootZ, _rootW;

            public GrassVertex(Vector3 position, Vector4 blade, Vector4 root)
            {
                _position = position;
                _bladeX = Mathf.FloatToHalf(blade.x);
                _bladeY = Mathf.FloatToHalf(blade.y);
                _bladeZ = Mathf.FloatToHalf(blade.z);
                _bladeW = Mathf.FloatToHalf(blade.w);
                _rootX = Mathf.FloatToHalf(root.x);
                _rootY = Mathf.FloatToHalf(root.y);
                _rootZ = Mathf.FloatToHalf(root.z);
                _rootW = Mathf.FloatToHalf(root.w);
            }
        }

        /** <summary>The vertex and index lists of a chunk as it is built.</summary> */
        private sealed class Blades
        {
            #region Properties

            public List<Vector3> Positions { get; } = new();

            public List<Vector4> Blade { get; } = new();

            public List<Vector4> Root { get; } = new();

            public List<int> Indices { get; } = new();

            #endregion

            #region Public API

            public void Add(Vector3 position, Vector4 blade, Vector4 root)
            {
                Positions.Add(position);
                Blade.Add(blade);
                Root.Add(root);
            }

            public void Triangle(int a, int b, int c)
            {
                Indices.Add(a);
                Indices.Add(b);
                Indices.Add(c);
            }

            #endregion
        }

        /** <summary>A small seeded random stream, cheap enough to give every tuft its own.</summary> */
        private struct GrassRandom
        {
            #region Private Fields

            private uint _state;

            #endregion

            #region Public API

            public GrassRandom(int seed)
            {
                _state = unchecked((uint)seed);
            }

            /** <summary>The next number, 0 up to (not including) 1.</summary> */
            public float Value()
            {
                unchecked
                {
                    _state += 0x6D2B79F5u;
                    uint mixed = (_state ^ (_state >> 15)) * (_state | 1u);
                    mixed ^= mixed + (mixed ^ (mixed >> 7)) * (mixed | 61u);
                    return ((mixed ^ (mixed >> 14)) >> 8) * (1f / 16777216f);
                }
            }

            /** <summary>A whole number from <paramref name="from" /> to <paramref name="to" />, both included.</summary> */
            public int Whole(int from, int to)
            {
                return from + Mathf.Min((int)(Value() * (to - from + 1)), to - from);
            }

            /** <summary>A number between the range's x and y.</summary> */
            public float Between(Vector2 range)
            {
                return Mathf.Lerp(range.x, range.y, Value());
            }

            #endregion
        }

        #endregion
    }
}
