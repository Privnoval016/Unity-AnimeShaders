using UnityEngine;
using Random = System.Random;

namespace AnimeShaders
{
    /**
     * <summary>Builds the cards of a ribbon (smoke, a light shaft): narrow strips standing along their height, which the
     * shader bends and turns to the camera. The same for the same counts and seed.<para>Per vertex: the position is
     * (side -1 or 1, height 0 to 1, 0); uv0 is the card's four draws, 0 to 1.</para></summary>
     */
    internal static class RibbonMeshBuilder
    {
        #region Public API

        /**
         * <summary>A mesh of <paramref name="cards" /> strips of <paramref name="segments" /> quads each, marked not to be
         * saved, for the caller to destroy and to give its bounds; null for no cards or no segments.</summary>
         */
        public static Mesh Build(int cards, int segments, int seed)
        {
            if (cards <= 0 || segments <= 0)
                return null;
            var random = new Random(seed);
            int perCard = (segments + 1) * 2;
            var positions = new Vector3[cards * perCard];
            var draws = new Vector4[cards * perCard];
            var indices = new int[cards * segments * 6];
            for (int card = 0; card < cards; card++)
            {
                var draw = new Vector4(Next(random), Next(random), Next(random), Next(random));
                for (int row = 0; row <= segments; row++)
                {
                    int first = card * perCard + row * 2;
                    float height = (float)row / segments;
                    positions[first] = new Vector3(-1f, height, 0f);
                    positions[first + 1] = new Vector3(1f, height, 0f);
                    draws[first] = draw;
                    draws[first + 1] = draw;
                }
                for (int quad = 0; quad < segments; quad++)
                    AddQuad(indices, (card * segments + quad) * 6, card * perCard + quad * 2);
            }
            var mesh = new Mesh { name = $"Ribbon {cards}x{segments}", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(positions);
            mesh.SetUVs(0, draws);
            mesh.SetTriangles(indices, 0, false);
            return mesh;
        }

        #endregion

        #region Helpers

        private static float Next(Random random)
        {
            return (float)random.NextDouble();
        }

        private static void AddQuad(int[] indices, int at, int first)
        {
            indices[at] = first;
            indices[at + 1] = first + 2;
            indices[at + 2] = first + 1;
            indices[at + 3] = first + 1;
            indices[at + 4] = first + 2;
            indices[at + 5] = first + 3;
        }

        #endregion
    }
}
