using System;
using UnityEngine;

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
}
