using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Props = AnimeShaders.AnimeShaderIds.MaterialProperties;

namespace AnimeShaders.Tests
{
    /**
     * <summary>A field of grass and its clearings, on made settings and ground: the chunks are hidden, never saved and in
     * the field's own scene, gone with their meshes and material when it is switched off; they stand at the field's height
     * whatever its scale and turn; nothing takes root in the ground's circle, a clearing or the mask's black; and however
     * often a rebuild is asked for, one is waiting.</summary>
     */
    public class GrassFieldTests
    {
        #region Private Fields

        private const float Side = 12f;
        private const float HalfTolerance = 0.01f;

        private readonly List<Object> _made = new();

        private GrassSettings _settings;
        private Material _ground;

        #endregion

        #region Helpers

        private GameObject Holder(string name)
        {
            var holder = new GameObject(name);
            holder.SetActive(false);
            _made.Add(holder);
            return holder;
        }

        private GrassField Field(Action<GrassField> before = null)
        {
            var field = Holder("Field").AddComponent<GrassField>();
            SerializedFields.Set(field, "settings", property => property.objectReferenceValue = _settings);
            SerializedFields.Set(field, "groundMaterial", property => property.objectReferenceValue = _ground);
            SerializedFields.Set(field, "size", property => property.vector2Value = new Vector2(Side, Side));
            before?.Invoke(field);
            field.gameObject.SetActive(true);
            return field;
        }

        private GrassClearing Clearing(GrassClearingShape shape, float radius, Vector2 size, float softEdge)
        {
            var clearing = Holder("Clearing").AddComponent<GrassClearing>();
            SerializedFields.Set(clearing, "shape", property => property.enumValueIndex = (int)shape);
            SerializedFields.Set(clearing, "radius", property => property.floatValue = radius);
            SerializedFields.Set(clearing, "size", property => property.vector2Value = size);
            SerializedFields.Set(clearing, "softEdge", property => property.floatValue = softEdge);
            return clearing;
        }

        private static List<MeshRenderer> Chunks(GrassField field)
        {
            var chunks = new List<MeshRenderer>();
            foreach (MeshRenderer renderer in Resources.FindObjectsOfTypeAll<MeshRenderer>())
                if (renderer.sharedMaterial != null && renderer.sharedMaterial == field.Material)
                    chunks.Add(renderer);
            return chunks;
        }

        /** <summary>Every blade's root in the world.</summary> */
        private static List<Vector3> Roots(GrassField field)
        {
            var roots = new List<Vector3>();
            var uvs = new List<Vector4>();
            foreach (MeshRenderer chunk in Chunks(field))
            {
                chunk.GetComponent<MeshFilter>().sharedMesh.GetUVs(1, uvs);
                for (int i = 0; i < uvs.Count; i += GrassMeshBuilder.BladeVertices)
                    roots.Add(chunk.transform.TransformPoint(uvs[i]));
            }
            return roots;
        }

        /** <summary>How many builds of <paramref name="field" /> wait for the Editor.</summary> */
        private static int Waiting(GrassField field)
        {
            int count = 0;
            foreach (Delegate call in EditorApplication.delayCall?.GetInvocationList() ?? Array.Empty<Delegate>())
                if (ReferenceEquals(call.Target, field))
                    count++;
            return count;
        }

        private static float FromCentre(Vector3 root) => new Vector2(root.x, root.z).magnitude;

        #endregion

        [SetUp]
        public void SetUp()
        {
            var template = new Material(Shader.Find(AnimeShaderIds.GrassShader));
            _made.Add(template);
            _ground = new Material(Shader.Find(AnimeShaderIds.GroundShader));
            _made.Add(_ground);
            _ground.SetVector(Props.GroundCircle, Vector4.zero);
            _settings = ScriptableObject.CreateInstance<GrassSettings>();
            _made.Add(_settings);
            SerializedFields.Set(_settings, "templateMaterial", property => property.objectReferenceValue = template);
            SerializedFields.Set(_settings, "density", property => property.floatValue = 20f);
            SerializedFields.Set(_settings, "chunkSize", property => property.floatValue = 5f);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
                if (_made[i] != null)
                    Object.DestroyImmediate(_made[i]);
            _made.Clear();
        }

        [Test]
        public void TheChunks_AreHiddenUnsavedAndInTheFieldsScene_AndGoWithIt()
        {
            const int Layer = 4;
            GrassField field = Field(made => made.gameObject.layer = Layer);
            List<MeshRenderer> chunks = Chunks(field);
            Assert.AreEqual(9, chunks.Count, "12 m of 5 m chunks is three a side");
            Assert.AreEqual(chunks.Count, field.ChunkCount);
            (int tufts, long bytes) = field.Held;
            Assert.Greater(tufts, 0);
            Assert.Greater(bytes, tufts, "a tuft is more than a byte");
            var meshes = new List<Mesh>();
            foreach (MeshRenderer chunk in chunks)
            {
                Assert.AreEqual(HideFlags.HideAndDontSave, chunk.gameObject.hideFlags);
                Assert.AreEqual(field.gameObject.scene, chunk.gameObject.scene);
                Assert.AreEqual(Layer, chunk.gameObject.layer, "on the field's layer");
                meshes.Add(chunk.GetComponent<MeshFilter>().sharedMesh);
            }

            Material material = field.Material;
            field.enabled = false;
            Assert.AreEqual(0, field.ChunkCount);
            Assert.IsTrue(material == null, "the runtime material is destroyed");
            foreach (MeshRenderer chunk in chunks)
                Assert.IsTrue(chunk == null, "each chunk is destroyed");
            foreach (Mesh mesh in meshes)
                Assert.IsTrue(mesh == null, "and its mesh");
        }

        [Test]
        public void ARaisedScaledTurnedField_StandsUprightAtItsHeight()
        {
            const float Height = 100.3f;
            GrassField field = Field(made =>
            {
                made.transform.SetPositionAndRotation(new Vector3(0f, Height, 0f), Quaternion.Euler(0f, 40f, 20f));
                made.transform.localScale = new Vector3(3f, 2f, 0.5f);
            });
            List<Vector3> roots = Roots(field);
            Assert.IsNotEmpty(roots);
            foreach (Vector3 root in roots)
            {
                Assert.AreEqual(Height, root.y, HalfTolerance, "a half-precision height stays exact far up, stored from the field's own");
                Assert.LessOrEqual(Mathf.Max(Mathf.Abs(root.x), Mathf.Abs(root.z)), Side * 0.5f + HalfTolerance, "neither the scale nor the turn reaches the chunks");
            }
        }

        [Test]
        public void TheGroundsCircle_HoldsNoRoot()
        {
            _ground.SetFloat(Props.EdgeSoftness, 0.5f);
            _ground.SetVector(Props.GroundCircle, new Vector4(0f, 0f, 4f, 0.5f));
            List<Vector3> roots = Roots(Field());
            Assert.IsNotEmpty(roots, "grass grows outside it");
            foreach (Vector3 root in roots)
                Assert.GreaterOrEqual(FromCentre(root), 3f - HalfTolerance, "none inside the radius less its edge and wobble");
            Assert.IsTrue(roots.Exists(root => FromCentre(root) < 4f), "what the edge may still show is left to the shader");
        }

        [Test]
        public void AClearing_HoldsNoRoot_AndLeavesTheRest()
        {
            GrassField field = Field();
            int whole = Roots(field).Count;
            Clearing(GrassClearingShape.Disc, 3f, Vector2.one, 0f).gameObject.SetActive(true);
            field.Build();
            List<Vector3> roots = Roots(field);
            Assert.That(roots.Count, Is.InRange(1, whole - 1));
            foreach (Vector3 root in roots)
                Assert.GreaterOrEqual(FromCentre(root), 3f - HalfTolerance);
        }

        [Test]
        public void AClearingsDensity_RisesOverItsSoftEdge()
        {
            GrassClearing disc = Clearing(GrassClearingShape.Disc, 2f, Vector2.one, 1f);
            disc.transform.position = new Vector3(10f, 3f, 0f);
            Assert.AreEqual(0f, disc.Density(new Vector2(10f, 0f)));
            Assert.AreEqual(0f, disc.Density(new Vector2(11.9f, 0f)));
            Assert.AreEqual(0.5f, disc.Density(new Vector2(12.5f, 0f)), 1e-3f);
            Assert.AreEqual(1f, disc.Density(new Vector2(13.5f, 0f)));

            GrassClearing box = Clearing(GrassClearingShape.Box, 0f, new Vector2(6f, 2f), 0f);
            box.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            Assert.AreEqual(0f, box.Density(new Vector2(0f, 2.5f)), "turned a quarter, its long side runs along z");
            Assert.AreEqual(1f, box.Density(new Vector2(2.5f, 0f)));
        }

        [Test]
        public void TheMasksBlack_HoldsNoRoot()
        {
            const int Texels = 16;
            var mask = new Texture2D(Texels, 1, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp };
            _made.Add(mask);
            var texels = new Color[Texels];
            for (int i = 0; i < Texels; i++)
                texels[i] = i < Texels / 2 ? Color.black : Color.white;
            mask.SetPixels(texels);
            mask.Apply();
            List<Vector3> roots = Roots(Field(made => SerializedFields.Set(made, "densityMask", property => property.objectReferenceValue = mask)));
            Assert.IsNotEmpty(roots);
            Assert.IsFalse(roots.Exists(root => root.x < -Side / Texels), "none over the black half, a texel off its edge");
            Assert.IsTrue(roots.Exists(root => root.x > Side / Texels), "the white half grows");
        }

        [Test]
        public void ManyAsks_WaitAsOneBuild_AndSwitchingOffForgetsThem()
        {
            GrassField field = Field();
            int before = Waiting(field);
            GrassField.RebuildAll();
            GrassField.RebuildAll();
            field.RequestBuild();
            Assert.AreEqual(before + 1, Waiting(field), "three asks, one build waiting");
            field.enabled = false;
            field.enabled = true;
            field.RequestBuild();
            Assert.AreEqual(before + 2, Waiting(field), "switched off and on, it can be asked again");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AnEditToTheGroundOrTheTemplate_AsksForOneBuild(bool ground)
        {
            GrassField field = Field();
            int before = Waiting(field);
            field.BuildAfterMaterialEdits();
            Assert.AreEqual(before, Waiting(field), "nothing edited, nothing asked");
            EditorUtility.SetDirty(ground ? _ground : _settings.TemplateMaterial);
            field.BuildAfterMaterialEdits();
            field.BuildAfterMaterialEdits();
            Assert.AreEqual(before + 1, Waiting(field));
        }

        [Test]
        public void WithNoTemplate_NothingIsBuilt()
        {
            SerializedFields.Set(_settings, "templateMaterial", property => property.objectReferenceValue = null);
            GrassField field = Field();
            Assert.AreEqual(0, field.ChunkCount);
            Assert.IsTrue(field.Material == null);
        }

        [Test]
        public void AThinningEndOfZero_NeverThins()
        {
            SerializedFields.Set(_settings, "thinningStart", property => property.floatValue = 15f);
            SerializedFields.Set(_settings, "thinningEnd", property => property.floatValue = 0f);
            Assert.AreEqual(0f, Field().Material.GetFloat(Props.GrassThinEnd), "the shader reads 0 as never");
            SerializedFields.Set(_settings, "thinningEnd", property => property.floatValue = 10f);
            Assert.AreEqual(15f, Field().Material.GetFloat(Props.GrassThinEnd), "an end before the start waits for it");
        }
    }
}
