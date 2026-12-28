using System.Collections.Generic;
using System.Linq;
using AnimeShaders.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Ids = AnimeShaders.AnimeShaderIds.LightShaft;
using Object = UnityEngine.Object;

namespace AnimeShaders.Tests
{
    /**
     * <summary>The light shaft on made data, judged by how much light it lays on the frame: it follows the sun's angle,
     * fades as the sun goes low or dim and when seen along its length; the shaft and the dust box in it build one
     * renderer each.</summary>
     */
    public class LightShaftTests
    {
        #region Private Fields

        private const int Pixels = 96;
        private const float Length = 1f;

        private readonly List<Object> _made = new();
        private LitStage _stage;
        private Material _material;
        private Light _sunBefore;
        private AmbienceGlobals _ambience;

        #endregion

        #region Helpers

        private float Strength() => _stage.Render().Sum(pixel => pixel.a);

        private float MeanColumn()
        {
            Color[] frame = _stage.Render();
            float weight = frame.Sum(pixel => pixel.a);
            Assert.Greater(weight, 0f, "the shaft is in view");
            return frame.Select((pixel, i) => pixel.a * (i % Pixels)).Sum() / weight;
        }

        private T Component<T>() where T : Component
        {
            var made = new GameObject(typeof(T).Name);
            _made.Add(made);
            return made.AddComponent<T>();
        }

        #endregion

        [SetUp]
        public void SetUp()
        {
            _sunBefore = RenderSettings.sun;
            _ambience = new AmbienceGlobals();
            _stage = new LitStage(Pixels);
            _material = new Material(Shader.Find(AnimeShaderIds.LightShaftShader));
            _made.Add(_material);
            _material.SetTexture(AnimeShaderIds.Sky.NoiseTex, AssetDatabase.LoadAssetAtPath<Texture2D>(AnimeNoiseBaker.PackPath()));
            _material.SetColor(Ids.ShaftColor, Color.white);
            _material.SetFloat(Ids.ShaftVeil, 1f);
            _material.SetFloat(Ids.ShaftSpread, 1f);
            _material.SetFloat(Ids.ShaftStreakStrength, 0f);
            _material.SetFloat(Ids.ShaftTopFade, 0.05f);
            _material.SetFloat(Ids.ShaftEndFade, 0.05f);
            _material.SetFloat(Ids.ShaftEdgeOnFade, 0.5f);
            _material.SetFloat(Ids.ShaftDepthFade, 0f);
            _material.SetFloat(Ids.ShaftNearFade, 0f);
            _material.SetVector(Ids.ShaftSunHeight, new Vector4(0.1f, 0.4f));
            _material.SetVector(Ids.ShaftSunBright, new Vector4(0.2f, 0.6f));
            _material.SetVector(Ids.ShaftShape, new Vector4(0.5f, Length));
        }

        [TearDown]
        public void TearDown()
        {
            _stage?.Dispose();
            foreach (Object made in _made)
                if (made != null)
                    Object.DestroyImmediate(made);
            _made.Clear();
            RenderSettings.sun = _sunBefore;
            _ambience.Dispose();
        }

        private void Draw()
        {
            Mesh mesh = RibbonMeshBuilder.Build(1, 8, 1);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20f);
            _made.Add(mesh);
            _stage.Add(mesh, _material, Vector3.zero, Quaternion.identity, Vector3.one);
        }

        [Test]
        public void TheShaft_FallsAwayFromTheSun()
        {
            Draw();
            _stage.LightFrom(new Vector3(-1f, 1f, 0f));
            float fromLeft = MeanColumn();
            _stage.LightFrom(new Vector3(1f, 1f, 0f));
            Assert.Less(MeanColumn(), fromLeft - 5f, "a sun on the right throws it left");
        }

        [Test]
        public void ALowSun_FadesIt_AndASetSunRemovesIt()
        {
            Draw();
            _stage.LightFrom(new Vector3(-1f, 1f, 0f));
            float high = Strength();
            Assert.Greater(high, 0f);
            _stage.LightFrom(new Vector3(-1f, 0.25f, 0f));
            Assert.That(Strength(), Is.GreaterThan(0f).And.LessThan(high * 0.8f), "a low sun");
            _stage.LightFrom(new Vector3(-1f, -0.2f, 0f));
            Assert.AreEqual(0f, Strength(), 1e-3f, "a set sun");
        }

        [Test]
        public void ADimLight_GivesNoShaft()
        {
            Draw();
            _stage.LightFrom(new Vector3(-1f, 1f, 0f));
            Assert.Greater(Strength(), 0f);
            _stage.Light.intensity = 0.05f;
            Assert.AreEqual(0f, Strength(), 1e-3f);
        }

        [Test]
        public void SeenNearlyAlongItsLength_ItFades()
        {
            Draw();
            _material.SetVector(Ids.ShaftSunHeight, new Vector4(-1f, -0.9f));
            _stage.LightFrom(new Vector3(-0.3f, 0.2f, -1f));
            _material.SetFloat(Ids.ShaftEdgeOnFade, 0f);
            float whole = Strength();
            Assert.Greater(whole, 0f, "a slanted shaft with no edge-on fade shows");
            _material.SetFloat(Ids.ShaftEdgeOnFade, 1f);
            Assert.Less(Strength(), whole * 0.5f);
        }

        [Test]
        public void TheAmbiencesShaftShare_QuietensIt()
        {
            Draw();
            _stage.LightFrom(new Vector3(-1f, 1f, 0f));
            float whole = Strength();
            Shader.SetGlobalVector(AnimeShaderIds.Ambience.AnimeAmbience, new Vector4(0f, 0f, 0f, 0.5f));
            Assert.AreEqual(whole * 0.5f, Strength(), whole * 0.05f);
        }

        [Test]
        public void TheShaft_AndTheDustInIt_BuildOneRendererEach_AndTheDustStandsInItsMiddle()
        {
            _stage.LightFrom(new Vector3(-1f, 1f, 0f));
            RenderSettings.sun = _stage.Light;
            var shaft = Component<LightShaft>();
            SerializedFields.Set(shaft, "material", property => property.objectReferenceValue = _material);
            shaft.Build();
            var motes = new Material(Shader.Find(AnimeShaderIds.MoteShader));
            _made.Add(motes);
            var box = Component<MoteBox>();
            SerializedFields.Set(box, "motes.material", property => property.objectReferenceValue = motes);
            SerializedFields.Set(box, "shaft", property => property.objectReferenceValue = shaft);
            box.Build();

            Assert.AreEqual(1, shaft.Renderers.Count);
            Assert.AreEqual(1, box.Renderers.Count);
            Assert.Less(shaft.Middle.y, shaft.transform.position.y, "the middle is down the light");
            Assert.Less(Vector3.Distance(shaft.Middle, box.Renderers[0].transform.position), 1e-4f);
            var block = new MaterialPropertyBlock();
            box.Renderers[0].GetPropertyBlock(block);
            Assert.AreEqual(0f, block.GetFloat(AnimeShaderIds.Motes.MoteFollowCamera), "the dust stays with the shaft, whatever the camera does");
            CollectionAssert.IsSubsetOf(new[] { shaft.Renderers[0], box.Renderers[0] }, AmbienceRenderers.All);
            shaft.enabled = false;
            box.Advance(0f);
            Assert.IsFalse(box.Renderers[0].enabled, "no shaft, no dust hanging in the air");
            shaft.enabled = true;
            box.Advance(0f);
            Assert.IsTrue(box.Renderers[0].enabled, "back with it");
            box.enabled = false;
            shaft.enabled = false;
            box.Build();
            Assert.IsEmpty(box.Renderers, "switched off, a build makes nothing");
            Assert.IsEmpty(box.Renderers);
            Assert.IsEmpty(shaft.Renderers);
        }
    }
}
