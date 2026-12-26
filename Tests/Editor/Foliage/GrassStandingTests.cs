using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Allocating = UnityEngine.TestTools.Constraints.ConstraintExtensions;
using Props = AnimeShaders.AnimeShaderIds.MaterialProperties;

namespace AnimeShaders.Tests
{
    /**
     * <summary>A built field drawn through a made camera: leaving out the tufts that can't stand changes no pixel at any
     * distance, after a cut in the same frame and on a thinning tier; the baked ground map draws what asking the ground
     * at every vertex draws, survives being lost and grows nothing in the circle; and moving the camera allocates
     * nothing.</summary>
     */
    public class GrassStandingTests
    {
        #region Private Fields

        private const int Pixels = 192;
        private const float Side = 24f;
        private const float ThinStart = 6f;
        private const float ThinEnd = 14f;

        /** <summary>The most a channel may differ between the baked map and the ground asked directly (half-float steps).</summary> */
        private const float BakeTolerance = 0.01f;

        private static readonly Vector3 Near = new(0f, 3f, -4f);
        private static readonly Vector3 Middle = new(0f, 3f, -17f);
        private static readonly Vector3 Far = new(0f, 3f, -60f);

        private readonly List<Object> _made = new();

        private LitStage _stage;
        private GrassSettings _settings;
        private Material _ground;
        private float _dropsBefore;

        #endregion

        #region Helpers

        private GrassField Field()
        {
            var holder = new GameObject("Field");
            holder.SetActive(false);
            _stage.Adopt(holder);
            var field = holder.AddComponent<GrassField>();
            SerializedFields.Set(field, "settings", property => property.objectReferenceValue = _settings);
            SerializedFields.Set(field, "groundMaterial", property => property.objectReferenceValue = _ground);
            SerializedFields.Set(field, "size", property => property.vector2Value = new Vector2(Side, Side));
            holder.SetActive(true);
            return field;
        }

        private Color[] From(Vector3 eye)
        {
            _stage.Camera.transform.SetPositionAndRotation(eye, Quaternion.Euler(25f, 0f, 0f));
            return _stage.Render();
        }

        private static int Covered(Color[] frame)
        {
            int count = 0;
            foreach (Color pixel in frame)
                if (pixel.a > 0.5f)
                    count++;
            return count;
        }

        private static float Furthest(Color[] first, Color[] second)
        {
            float furthest = 0f;
            for (int i = 0; i < first.Length; i++)
            {
                Color apart = first[i] - second[i];
                furthest = Mathf.Max(furthest, Mathf.Abs(apart.r), Mathf.Abs(apart.g), Mathf.Abs(apart.b), Mathf.Abs(apart.a));
            }
            return furthest;
        }

        private static long IndicesDrawn(GrassField field)
        {
            long indices = 0;
            foreach (MeshRenderer chunk in Resources.FindObjectsOfTypeAll<MeshRenderer>())
                if (chunk.sharedMaterial == field.Material && !chunk.forceRenderingOff)
                    indices += chunk.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0);
            return indices;
        }

        private Color[] Read(RenderTexture map)
        {
            var copy = new Texture2D(map.width, map.height, TextureFormat.RGBAHalf, false, true);
            _made.Add(copy);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = map;
            copy.ReadPixels(new Rect(0, 0, map.width, map.height), 0, 0);
            copy.Apply(false);
            RenderTexture.active = previous;
            return copy.GetPixels();
        }

        private void AssertSameAsEverything(GrassField field, Vector3 eye, string where)
        {
            field.DrawsEverything = false;
            Color[] culled = From(eye);
            field.DrawsEverything = true;
            Color[] whole = From(eye);
            field.DrawsEverything = false;
            Assert.AreEqual(0f, Furthest(culled, whole), 1e-4f, $"{where}: a tuft that should stand was left undrawn");
        }

        #endregion

        private static void AssertBaked(GrassField field)
        {
            Assume.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null), "there is a device to bake on");
            Assert.IsNotNull(field.GroundMap, "the field baked its ground");
            Assert.AreEqual(1f, field.Material.GetFloat(Props.GrassBaked), "and its material reads the map");
        }

        private static void Clear(RenderTexture map)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = map;
            GL.Clear(false, true, UnityEngine.Color.clear);
            RenderTexture.active = previous;
        }

        [SetUp]
        public void SetUp()
        {
            _dropsBefore = Shader.GetGlobalFloat(AnimeShaderIds.Director.TierDrops);
            Shader.SetGlobalFloat(AnimeShaderIds.Director.TierDrops, 0f);
            _stage = new LitStage(Pixels);
            _stage.Perspective(50f, 5f);
            _stage.Camera.farClipPlane = 200f;
            _stage.LightFrom(new Vector3(0.3f, 1f, -0.4f));

            var detail = new Texture2D(32, 32, TextureFormat.RGBA32, false, true);
            _made.Add(detail);
            var random = new System.Random(3);
            var texels = new Color32[32 * 32];
            for (int i = 0; i < texels.Length; i++)
                texels[i] = new Color32((byte)random.Next(256), (byte)random.Next(256), 128, 128);
            detail.SetPixels32(texels);
            detail.Apply();

            var template = new Material(Shader.Find(AnimeShaderIds.GrassShader));
            _made.Add(template);
            _ground = new Material(Shader.Find("Anime/Ground"));
            _made.Add(_ground);
            _ground.SetTexture(Props.FieldDetail, detail);
            _ground.SetColor(Props.FieldDark, new Color(0.1f, 0.2f, 0.6f));
            _ground.SetColor(Props.FieldLight, new Color(0.9f, 0.8f, 0.2f));
            _ground.SetVector(Props.GroundCircle, Vector4.zero);
            _ground.SetFloat(Props.EarthAmount, 0.2f);
            _ground.SetFloat(Props.PatchScale, 0.07f);
            _ground.SetColor(Props.PatchTint, new Color(0.8f, 0.3f, 0.3f, 0.8f));
            _ground.SetFloat(Props.PatchTintScale, 0.05f);

            _settings = ScriptableObject.CreateInstance<GrassSettings>();
            _made.Add(_settings);
            SerializedFields.Set(_settings, "templateMaterial", property => property.objectReferenceValue = template);
            SerializedFields.Set(_settings, "density", property => property.floatValue = 12f);
            SerializedFields.Set(_settings, "chunkSize", property => property.floatValue = 4f);
            SerializedFields.Set(_settings, "minHeight", property => property.floatValue = 0.3f);
            SerializedFields.Set(_settings, "maxHeight", property => property.floatValue = 0.5f);
            SerializedFields.Set(_settings, "minWidth", property => property.floatValue = 0.05f);
            SerializedFields.Set(_settings, "maxWidth", property => property.floatValue = 0.08f);
            SerializedFields.Set(_settings, "thinningStart", property => property.floatValue = ThinStart);
            SerializedFields.Set(_settings, "thinningEnd", property => property.floatValue = ThinEnd);
            SerializedFields.Set(_settings, "shareKept", property => property.floatValue = 0.35f);
            SerializedFields.Set(_settings, "lowTierShare", property => property.floatValue = 0.5f);
        }

        [TearDown]
        public void TearDown()
        {
            _stage?.Dispose();
            foreach (Object made in _made)
                if (made != null)
                    Object.DestroyImmediate(made);
            _made.Clear();
            Shader.SetGlobalFloat(AnimeShaderIds.Director.TierDrops, _dropsBefore);
        }

        [Test]
        public void DrawingOnlyWhatStands_ChangesNoPixel_AndACutIsRightInItsOwnFrame()
        {
            GrassField field = Field();
            field.DrawsEverything = true;
            From(Near);
            long whole = IndicesDrawn(field);

            field.DrawsEverything = false;
            Assert.Greater(Covered(From(Near)), Pixels, "grass is in the frame");
            long near = IndicesDrawn(field);
            Assert.Greater(Covered(From(Middle)), 0, "grass still shows from the middle distance");
            long middle = IndicesDrawn(field);
            From(Far);
            long far = IndicesDrawn(field);
            Assert.Less(near, whole, "the far end of the field is already thinned from near");
            Assert.That(middle, Is.LessThan(near).And.GreaterThan(0L));
            Assert.AreEqual(0L, far, "past the thinning's end nothing is drawn");

            AssertSameAsEverything(field, Near, "a cut from far to near");
            From(Near);
            AssertSameAsEverything(field, Middle, "a cut to the middle distance");
            for (float z = -2f; z > -30f; z -= 1.7f)
                AssertSameAsEverything(field, new Vector3(1.3f, 2f, z), $"walking back, z {z}");
        }

        [Test]
        public void OnAThinningTier_FewerAreDrawn_AndNoPixelChanges()
        {
            GrassField field = Field();
            From(Near);
            long whole = IndicesDrawn(field);
            Shader.SetGlobalFloat(AnimeShaderIds.Director.TierDrops, AnimeTiers.AsValue(AnimeTierDrop.ThinScatter));
            From(Near);
            Assert.Less(IndicesDrawn(field), whole);
            AssertSameAsEverything(field, Near, "the thinning tier");
        }

        [Test]
        public void TheBakedMap_DrawsWhatAskingTheGroundDraws_AndSurvivesBeingLost()
        {
            GrassField field = Field();
            AssertBaked(field);
            Color[] baked = From(Near);
            Assert.Greater(Covered(baked), Pixels);

            Clear(field.GroundMap);
            Assert.Greater(Furthest(baked, From(Near)), 0.1f, "the grass reads the map: emptied, it changes");
            field.GroundMap.Release();

            field.Material.SetFloat(Props.GrassBaked, 0f);
            Color[] asked = From(Near);
            field.Material.SetFloat(Props.GrassBaked, 1f);
            Assert.AreEqual(0f, Furthest(baked, asked), BakeTolerance, "the map holds the ground's own colour at each root");

            field.GroundMap.Release();
            Assert.AreEqual(0f, Furthest(baked, From(Near)), BakeTolerance, "a lost map is baked again before it is read");

            _ground.SetColor(Props.FieldLight, Color.red);
            field.Build();
            Assert.Greater(Furthest(baked, From(Near)), 0.1f, "building again bakes the ground as it now is");
        }

        [Test]
        public void TheBakedMap_GrowsNothingInTheCircle()
        {
            const float Radius = 6f;
            const float Softness = 0.5f;
            _ground.SetFloat(Props.EarthAmount, 0f);
            GrassField field = Field();
            AssertBaked(field);
            field.Material.SetFloat(Props.EdgeSoftness, Softness);
            field.Material.SetVector(Props.GroundCircle, new Vector4(0f, 0f, Radius, 0f));
            field.GroundMap.Release();
            From(Near);

            Color[] map = Read(field.GroundMap);
            var slots = new List<Vector2>();
            var roots = new List<Vector4>();
            int inside = 0;
            int outside = 0;
            foreach (MeshRenderer chunk in Resources.FindObjectsOfTypeAll<MeshRenderer>())
            {
                if (chunk.sharedMaterial != field.Material)
                    continue;
                Mesh mesh = chunk.GetComponent<MeshFilter>().sharedMesh;
                mesh.GetUVs(1, roots);
                mesh.GetUVs(2, slots);
                for (int i = 0; i < roots.Count; i += GrassMeshBuilder.BladeVertices)
                {
                    Vector3 world = chunk.transform.TransformPoint(roots[i]);
                    float away = new Vector2(world.x, world.z).magnitude;
                    float grows = map[(int)slots[i].y * GrassMeshBuilder.SlotColumns + (int)slots[i].x].a;
                    if (away < Radius - Softness - 0.02f)
                    {
                        inside++;
                        Assert.AreEqual(0f, grows, 0.01f, $"inside the circle at {world}");
                    }
                    else if (away > Radius + Softness + 0.02f)
                    {
                        outside++;
                        Assert.AreEqual(1f, grows, 0.01f, $"open field at {world}");
                    }
                }
            }
            Assert.Greater(inside, 0);
            Assert.Greater(outside, 0);
        }

        [Test]
        public void MovingTheCamera_AllocatesNothing()
        {
            GrassField field = Field();
            field.Stand(Near);
            field.Stand(Middle);
            field.Stand(Far);
            Assert.That(() =>
            {
                field.Stand(Near);
                field.Stand(Middle);
                field.Stand(Far);
            }, Allocating.AllocatingGCMemory(Is.Not));
        }
    }
}
