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

        /** <summary>The chunk's first tuft's place in its field's baked ground map: how many tufts the chunks before it hold.</summary> */
        public int FirstSlot { get; }

        #endregion

        #region Public API

        /** <summary>A chunk of <paramref name="size" /> from <paramref name="corner" />.</summary> */
        public GrassBuild(GrassSettings settings, Vector2Int chunk, Vector2 corner, Vector2 size,
            Func<Vector2, float> heightAt = null, Func<Vector2, float> densityAt = null, int firstSlot = 0)
        {
            Settings = settings;
            Chunk = chunk;
            Corner = corner;
            Size = size;
            HeightAt = heightAt;
            DensityAt = densityAt;
            FirstSlot = firstSlot;
        }

        #endregion
    }

    /** <summary>What a built chunk's tufts are, in the mesh's order: where each roots, its draw, and where its indices end.</summary> */
    internal sealed class GrassTufts
    {
        #region Properties

        /** <summary>Each tuft's root in the chunk's space, rounded as the mesh holds it.</summary> */
        public List<Vector3> Roots { get; } = new();

        /** <summary>Each tuft's random, rounded as the mesh holds it; never falling along the list.</summary> */
        public List<float> Draws { get; } = new();

        /** <summary>For each tuft, how many of the mesh's indices it and the tufts before it take.</summary> */
        public List<int> IndexEnds { get; } = new();

        #endregion
    }

    /**
     * <summary>Builds a chunk of grass as one mesh of seeded blade tufts, the same every time for the same build. The
     * mesh is in the chunk's own space: x and z from its corner, y the world height, so it sits at (corner x, 0, corner
     * z).<para>Per vertex (32 bytes, no normal: the shader takes up): the position in full floats; uv0, in half floats, is (height share 0 at the root to 1 at the tip, side -1 or 1 and 0 at
     * the tip, the tuft's random, the blade's random); uv1, in half floats, is (the tuft's root, the blade's height in metres); uv2, in half floats, is the tuft's texel in
     * its field's baked ground map (<see cref="SlotColumns" /> a row). Tufts are in the order of their own random, which
     * has nothing to do with where they stand, so any leading run of them is spread over the whole chunk, and the tufts a
     * thinned chunk still shows are always such a run.</para></summary>
     */
    public static class GrassMeshBuilder
    {
        #region Properties

        /** <summary>Vertices in one blade: two at the root, two halfway, one at the tip.</summary> */
        public const int BladeVertices = 5;

        /** <summary>Indices in one blade: three triangles.</summary> */
        public const int BladeIndices = 9;

        /** <summary>The bytes of one vertex: a full-float position, two half-float four-part uvs and a half-float two-part one.</summary> */
        public const int VertexBytes = 32;

        /** <summary>Tufts in one row of a field's baked ground map.</summary> */
        public const int SlotColumns = 512;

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
            return Build(build, new GrassTufts());
        }

        #endregion

        #region Helpers

        /** <summary>As <see cref="Build(GrassBuild)" />, also filling <paramref name="tufts" /> with what was built.</summary> */
        internal static Mesh Build(GrassBuild build, GrassTufts tufts)
        {
            if (build.Settings == null)
                throw new ArgumentNullException(nameof(build), "A grass build needs settings.");
            var blades = new Blades();
            int chunkSeed = Mix(Mix(build.Settings.Seed, build.Chunk.x), build.Chunk.y);
            AddTufts(build, PlaceTufts(build, chunkSeed), blades, tufts);
            return blades.Positions.Count == 0 ? null : ToMesh(build, blades);
        }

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

        private static List<Tuft> PlaceTufts(GrassBuild build, int chunkSeed)
        {
            var tufts = new List<Tuft>();
            float wanted = build.Settings.Density * Mathf.Max(0f, build.Size.x) * Mathf.Max(0f, build.Size.y);
            var random = new GrassRandom(chunkSeed);
            int count = Mathf.FloorToInt(wanted);
            if (random.Value() < wanted - count)
                count++;
            if (count == 0)
                return tufts;

            int columns = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(count * build.Size.x / build.Size.y)));
            int rows = Mathf.CeilToInt(count / (float)columns);
            int[] cells = Shuffled(columns * rows, ref random);
            var cellSize = new Vector2(build.Size.x / columns, build.Size.y / rows);
            for (int tuft = 0; tuft < count; tuft++)
            {
                var own = new GrassRandom(Mix(chunkSeed, cells[tuft]));
                var local = new Vector2((cells[tuft] % columns + own.Value()) * cellSize.x, (cells[tuft] / columns + own.Value()) * cellSize.y);
                Vector2 world = build.Corner + local;
                if (own.Value() >= (build.DensityAt?.Invoke(world) ?? 1f))
                    continue;
                var root = new Vector3(local.x, build.HeightAt?.Invoke(world) ?? 0f, local.y);
                float draw = own.Value();
                tufts.Add(new Tuft(root, draw, tuft, own));
            }
            tufts.Sort(ByDraw);
            return tufts;
        }

        /** <summary>By the draw as the mesh holds it, then by placing, so the order is the same every build.</summary> */
        private static int ByDraw(Tuft first, Tuft second)
        {
            int byDraw = AsHeld(first.Draw).CompareTo(AsHeld(second.Draw));
            return byDraw != 0 ? byDraw : first.Placed.CompareTo(second.Placed);
        }

        /** <summary>A number as a half float holds it.</summary> */
        private static float AsHeld(float value)
        {
            return Mathf.HalfToFloat(Mathf.FloatToHalf(value));
        }

        private static void AddTufts(GrassBuild build, List<Tuft> placed, Blades blades, GrassTufts built)
        {
            for (int i = 0; i < placed.Count; i++)
            {
                Tuft tuft = placed[i];
                int slot = build.FirstSlot + i;
                AddTuft(build, tuft, new Vector2(slot % SlotColumns, slot / SlotColumns), blades);
                built.Roots.Add(new Vector3(AsHeld(tuft.Root.x), AsHeld(tuft.Root.y), AsHeld(tuft.Root.z)));
                built.Draws.Add(AsHeld(tuft.Draw));
                built.IndexEnds.Add(blades.Indices.Count);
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

        private static void AddTuft(GrassBuild build, Tuft tuft, Vector2 slot, Blades blades)
        {
            GrassRandom random = tuft.Random;
            Vector2Int range = build.Settings.BladesPerTuft;
            int count = random.Whole(range.x, range.y);
            float turn = random.Value() * 360f;
            for (int blade = 0; blade < count; blade++)
                AddBlade(build.Settings, tuft.Root, tuft.Draw, turn + 360f * blade / count, slot, ref random, blades);
        }

        private static void AddBlade(GrassSettings settings, Vector3 root, float tuftRandom, float around, Vector2 slot, ref GrassRandom random, Blades blades)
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
            blades.Add(foot - side * halfWidth, new Vector4(0f, -1f, tuftRandom, bladeRandom), shape, slot);
            blades.Add(foot + side * halfWidth, new Vector4(0f, 1f, tuftRandom, bladeRandom), shape, slot);
            blades.Add(middle - side * (halfWidth * MidWidth), new Vector4(MidShare, -1f, tuftRandom, bladeRandom), shape, slot);
            blades.Add(middle + side * (halfWidth * MidWidth), new Vector4(MidShare, 1f, tuftRandom, bladeRandom), shape, slot);
            blades.Add(foot + Vector3.up * height + outward * lean, new Vector4(1f, 0f, tuftRandom, bladeRandom), shape, slot);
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
                vertices[i] = new GrassVertex(blades.Positions[i], blades.Blade[i], blades.Root[i], blades.Slot[i]);
            mesh.SetVertexBufferData(vertices, 0, 0, count);
            mesh.SetIndices(blades.Indices, MeshTopology.Triangles, 0, false);

            var bounds = new Bounds(blades.Positions[0], Vector3.zero);
            foreach (Vector3 position in blades.Positions)
                bounds.Encapsulate(position);
            bounds.Expand(BoundsPadding(build.Settings) * 2f);
            mesh.bounds = bounds;
            return mesh;
        }

        /** <summary>The vertex layout: position, then the three uvs at half precision.</summary> */
        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 4),
            new(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 4),
            new(VertexAttribute.TexCoord2, VertexAttributeFormat.Float16, 2),
        };

        /** <summary>One vertex as the layout packs it.</summary> */
        private readonly struct GrassVertex
        {
            private readonly Vector3 _position;
            private readonly ushort _bladeX, _bladeY, _bladeZ, _bladeW;
            private readonly ushort _rootX, _rootY, _rootZ, _rootW;
            private readonly ushort _slotX, _slotY;

            public GrassVertex(Vector3 position, Vector4 blade, Vector4 root, Vector2 slot)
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
                _slotX = Mathf.FloatToHalf(slot.x);
                _slotY = Mathf.FloatToHalf(slot.y);
            }
        }

        /** <summary>The vertex and index lists of a chunk as it is built.</summary> */
        private sealed class Blades
        {
            #region Properties

            public List<Vector3> Positions { get; } = new();

            public List<Vector4> Blade { get; } = new();

            public List<Vector4> Root { get; } = new();

            public List<Vector2> Slot { get; } = new();

            public List<int> Indices { get; } = new();

            #endregion

            #region Public API

            public void Add(Vector3 position, Vector4 blade, Vector4 root, Vector2 slot)
            {
                Positions.Add(position);
                Blade.Add(blade);
                Root.Add(root);
                Slot.Add(slot);
            }

            public void Triangle(int a, int b, int c)
            {
                Indices.Add(a);
                Indices.Add(b);
                Indices.Add(c);
            }

            #endregion
        }

        /** <summary>A tuft that grows, before its blades: its root, its random, its place in the placing and its stream as it stands.</summary> */
        private readonly struct Tuft
        {
            #region Properties

            public Vector3 Root { get; }

            public float Draw { get; }

            public int Placed { get; }

            public GrassRandom Random { get; }

            #endregion

            #region Public API

            public Tuft(Vector3 root, float draw, int placed, GrassRandom random)
            {
                Root = root;
                Draw = draw;
                Placed = placed;
                Random = random;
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
