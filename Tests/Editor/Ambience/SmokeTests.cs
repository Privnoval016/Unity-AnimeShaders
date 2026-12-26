using System.Collections.Generic;
using System.Linq;
using AnimeShaders.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Ids = AnimeShaders.AnimeShaderIds.Smoke;
using Object = UnityEngine.Object;
using Allocating = UnityEngine.TestTools.Constraints.ConstraintExtensions;

namespace AnimeShaders.Tests
{
    /**
     * <summary>The smoke on made data, judged by where it covers the frame: the builder makes the cards asked; the ribbon
     * leans with the wind, thins at its top, and is the same frame a whole rise on; and a source builds one renderer,
     * climbs on the seconds it is given and allocates nothing.</summary>
     */
    public class SmokeTests
    {
        #region Private Fields

        private const int Pixels = 128;
        private const float Height = 2f;
        private const float Seen = 0.02f;

        private readonly List<Object> _made = new();
        private LitStage _stage;
        private Material _material;
        private Vector4 _windBefore;
        private Vector4 _motionBefore;
        private AmbienceGlobals _ambience;

        #endregion

        #region Helpers

        private void Draw()
        {
            Mesh mesh = RibbonMeshBuilder.Build(2, 16, 5);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20f);
            _made.Add(mesh);
            _stage.Add(mesh, _material, new Vector3(0f, -Height * 0.5f, 0f), Quaternion.identity, Vector3.one);
        }

        private float Cover(Color[] frame, int fromRow, int toRow) =>
            Enumerable.Range(fromRow * Pixels, (toRow - fromRow) * Pixels).Sum(i => frame[i].a);

        private static float MeanColumn(Color[] frame)
        {
            float weight = frame.Sum(pixel => pixel.a);
            Assert.Greater(weight, 0f, "the smoke is in view");
            return frame.Select((pixel, i) => pixel.a * (i % Pixels)).Sum() / weight;
        }

        private static float Difference(Color[] a, Color[] b) => a.Zip(b, (x, y) => Mathf.Abs(x.a - y.a)).Max();

        private Color[] AtRise(float rise)
        {
            _material.SetFloat(Ids.SmokeRise, rise);
            return _stage.Render();
        }

        private SmokeSource Source(Material material)
        {
            var made = new GameObject("Smoke");
            _made.Add(made);
            var source = made.AddComponent<SmokeSource>();
            SerializedFields.Set(source, "material", property => property.objectReferenceValue = material);
            SerializedFields.Set(source, "riseSpeed", property => property.floatValue = 0.5f);
            source.Build();
            return source;
        }

        private static float Rise(SmokeSource source)
        {
            var block = new MaterialPropertyBlock();
            source.Renderers[0].GetPropertyBlock(block);
            return block.GetFloat(Ids.SmokeRise);
        }

        #endregion

        [SetUp]
        public void SetUp()
        {
            _windBefore = Shader.GetGlobalVector(AnimeShaderIds.Wind.AnimeWind);
            _motionBefore = Shader.GetGlobalVector(AnimeShaderIds.Wind.AnimeWindMotion);
            Shader.SetGlobalVector(AnimeShaderIds.Wind.AnimeWind, Vector4.zero);
            Shader.SetGlobalVector(AnimeShaderIds.Wind.AnimeWindMotion, Vector4.zero);
            _ambience = new AmbienceGlobals();
            _stage = new LitStage(Pixels);
            _material = new Material(Shader.Find(AnimeShaderIds.SmokeShader));
            _made.Add(_material);
            _material.SetTexture(AnimeShaderIds.Sky.NoiseTex, AssetDatabase.LoadAssetAtPath<Texture2D>(AnimeNoiseBaker.PackPath()));
            _material.SetColor(Ids.SmokeColor, Color.white);
            _material.SetColor(Ids.SmokeShade, Color.grey);
            _material.SetVector(Ids.SmokeShape, new Vector4(Height, 0.5f, 0.5f, Height));
            _material.SetFloat(Ids.SmokeBreakUp, 0.4f);
            _material.SetFloat(Ids.SmokeThinFrom, 0.4f);
            _material.SetFloat(Ids.SmokeNoiseSize, 1f);
            _material.SetFloat(Ids.SmokeLean, 1f);
            _material.SetFloat(Ids.SmokeCurl, 0.1f);
            _material.SetFloat(Ids.SmokeSpread, 0f);
            _material.SetFloat(Ids.SmokeDepthFade, 0f);
            _material.SetFloat(Ids.SmokeNearFade, 0f);
        }

        [TearDown]
        public void TearDown()
        {
            _stage?.Dispose();
            foreach (Object made in _made)
                if (made != null)
                    Object.DestroyImmediate(made);
            _made.Clear();
            Shader.SetGlobalVector(AnimeShaderIds.Wind.AnimeWind, _windBefore);
            Shader.SetGlobalVector(AnimeShaderIds.Wind.AnimeWindMotion, _motionBefore);
            _ambience.Dispose();
        }

        [TestCase(1, 4)]
        [TestCase(3, 24)]
        public void TheMesh_HoldsTheCardsAsked(int cards, int segments)
        {
            Mesh mesh = RibbonMeshBuilder.Build(cards, segments, 1);
            _made.Add(mesh);
            Assert.AreEqual(cards * (segments + 1) * 2, mesh.vertexCount);
            Assert.AreEqual(cards * segments * 6, (int)mesh.GetIndexCount(0));
            Assert.AreEqual(HideFlags.DontSave, mesh.hideFlags);
        }

        [Test]
        public void NoCards_NoMesh()
        {
            Assert.IsNull(RibbonMeshBuilder.Build(0, 4, 1));
        }

        [Test]
        public void TheWind_LeansTheRibbonItsOwnWay()
        {
            Draw();
            float still = MeanColumn(_stage.Render());
            Shader.SetGlobalVector(AnimeShaderIds.Wind.AnimeWind, new Vector4(1f, 0f, 2f, 0f));
            Assert.Greater(MeanColumn(_stage.Render()), still + 3f, "leans toward +x");
        }

        [Test]
        public void TheTop_IsThinnerThanTheMiddle()
        {
            Draw();
            Color[] frame = _stage.Render();
            float metre = Pixels / (_stage.Camera.orthographicSize * 2f);
            int foot = Mathf.RoundToInt(Pixels * 0.5f - Height * 0.5f * metre);
            int third = Mathf.RoundToInt(Height * metre / 3f);
            Assert.Greater(Cover(frame, foot, foot + third), Cover(frame, foot + 2 * third, foot + 3 * third) * 2f);
        }

        [Test]
        public void TheRise_MovesIt_AndAWholeTurnIsTheSameFrame()
        {
            Draw();
            Color[] first = AtRise(0f);
            Assert.Greater(first.Count(pixel => pixel.a > Seen), 0);
            Assert.Greater(Difference(first, AtRise(0.37f)), 0.05f, "the rise moves it");
            Assert.Less(Difference(first, AtRise(1f)), 0.02f, "where the rise wraps nothing jumps");
        }

        [Test]
        public void TheAmbiencesSmokeShare_QuietensIt()
        {
            Draw();
            float whole = Cover(_stage.Render(), 0, Pixels);
            Shader.SetGlobalVector(AnimeShaderIds.Ambience.AnimeAmbience, new Vector4(0f, 0f, 0.5f, 0f));
            Assert.That(Cover(_stage.Render(), 0, Pixels), Is.GreaterThan(whole * 0.25f).And.LessThan(whole * 0.75f));
        }

        [Test]
        public void ASource_BuildsOneUnsavedRenderer_AndTakesItDown()
        {
            SmokeSource source = Source(_material);
            Assert.AreEqual(1, source.Renderers.Count);
            Renderer renderer = source.Renderers[0];
            Assert.AreEqual(HideFlags.HideAndDontSave, renderer.gameObject.hideFlags);
            source.enabled = false;
            Assert.IsEmpty(source.Renderers);
            Assert.IsTrue(renderer == null, "what it made is destroyed");
            source.enabled = true;
            Assert.AreEqual(1, source.Renderers.Count, "switched on again, built once");
        }

        [Test]
        public void ASourceWithNoMaterial_DrawsNothing_AndSaysSo()
        {
            SmokeSource source = Source(null);
            Assert.IsEmpty(source.Renderers);
            Assert.IsNotNull(source.Warning);
        }

        [Test]
        public void ASource_ClimbsOnTheSecondsGiven_Wrapped_AndAllocatesNothing()
        {
            SmokeSource source = Source(_material);
            float start = Rise(source);
            source.Advance(0.5f);
            Assert.AreNotEqual(start, Rise(source));
            source.Advance(10000f);
            Assert.That(Rise(source), Is.InRange(0f, 1f));
            source.Advance(0.1f);
            Assert.That(() => source.Advance(0.1f), Allocating.AllocatingGCMemory(Is.Not));
        }
    }
}
