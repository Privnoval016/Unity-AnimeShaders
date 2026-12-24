using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Ids = AnimeShaders.AnimeShaderIds.MaterialProperties;

namespace AnimeShaders.Tests
{
    /**
     * <summary>An entry shader's own clip (ANIME_CUSTOM_CLIP) and the extra UV sets its surface hook can take
     * (ANIME_EXTRA_UVS), through the test probe: what the clip drops is gone from the body and from its line, every
     * pass calls it, and the hook is handed the mesh's own second and third sets.</summary>
     */
    public class CustomClipTests
    {
        #region Private Fields

        private static readonly int Top = Shader.PropertyToID("_ProbeTop");
        private static readonly int Show = Shader.PropertyToID("_ProbeShow");

        private LitStage _stage;
        private Material _material;
        private Mesh _quad;

        #endregion

        #region Helpers

        /** <summary>Stands the quad in the middle of the stage, 2 m a side, turned <paramref name="yaw" /> degrees.</summary> */
        private void Stand(float yaw)
        {
            _stage.Add(_quad, _material, Vector3.zero, Quaternion.Euler(0f, yaw, 0f), Vector3.one * 2f);
        }

        private int Covered()
        {
            return FrameReads.Count(_stage.Render(), FrameReads.Covered);
        }

        private void AssertHalfIsClipped(string what)
        {
            int whole = Covered();
            Assert.Greater(whole, 0, $"{what} draws unclipped");
            _material.SetFloat(Top, 0.5f);
            Color[] frame = _stage.Render();
            Assert.AreEqual(whole * 0.5f, FrameReads.Count(frame, FrameReads.Covered), whole * 0.05f, $"{what}: half of it is left");
            int middle = _stage.Size / 2;
            int step = _stage.Size / 8;
            Assert.IsTrue(FrameReads.Covered(FrameReads.At(frame, middle, middle - step)), $"{what}: under the clip it is drawn");
            Assert.IsFalse(FrameReads.Covered(FrameReads.At(frame, middle, middle + step)), $"{what}: over the clip it is gone");
        }

        #endregion

        [SetUp]
        public void SetUp()
        {
            _stage = new LitStage();
            _material = new Material(Shader.Find("Hidden/AnimeShaders/Tests/ClipProbe"));
            TestMaterials.SetLinear(_material, Ids.BaseColor, Color.white);
            _material.SetFloat(Ids.LightInfluence, 0f);
            _material.SetFloat(Ids.AmbientStrength, 0f);
            _material.SetFloat(Ids.CastShadowStrength, 0f);
            _material.SetFloat(Ids.ShadowThreshold, 0.5f);
            _material.SetFloat(Ids.ShadowSoftness, 0.004f);
            _quad = TestMeshes.Quad();
            _quad.SetUVs(1, new[] { new Vector2(0.2f, 0f), new Vector2(0.2f, 1f), new Vector2(0.2f, 1f), new Vector2(0.2f, 0f) });
            _quad.SetUVs(2, new[] { new Vector2(0.9f, 0.4f), new Vector2(0.9f, 0.4f), new Vector2(0.9f, 0.4f), new Vector2(0.9f, 0.4f) });
        }

        [TearDown]
        public void TearDown()
        {
            _stage.Dispose();
            Object.DestroyImmediate(_material);
            Object.DestroyImmediate(_quad);
        }

        [Test]
        public void TheProbe_CompilesAndKeepsTheBatcher()
        {
            ShaderMessage[] messages = ShaderUtil.GetShaderMessages(_material.shader);
            Assert.IsEmpty(messages, messages.Length > 0 ? messages[0].message : string.Empty);
            Assert.IsNull(ShaderChecks.SrpBatcherProblem(_material.shader));
        }

        [Test]
        public void WhatTheClipDrops_IsGoneFromTheBody()
        {
            _material.SetShaderPassEnabled("SRPDefaultUnlit", false);
            Stand(0f);
            AssertHalfIsClipped("the body");
        }

        [Test]
        public void WhatTheClipDrops_IsGoneFromTheLine()
        {
            _material.SetShaderPassEnabled("UniversalForward", false);
            _material.SetFloat("_OutlineWidth", 0f);
            Stand(180f);
            AssertHalfIsClipped("the line");
        }

        [Test]
        public void TheHook_IsHandedTheMeshsSecondAndThirdUvSets()
        {
            _material.SetShaderPassEnabled("SRPDefaultUnlit", false);
            _material.SetFloat(Show, 1f);
            Stand(0f);
            Color centre = FrameReads.Centre(_stage.Render());
            Assert.IsTrue(FrameReads.Near(centre, new Color(0.2f, 0.9f, 0.4f), 0.02f), $"(second U, third U, third V) reads {centre}");
        }

        [TestCase(TestMaterials.CharacterShader)]
        [TestCase(AnimeShaderIds.HairShader)]
        [TestCase(AnimeShaderIds.EyesShader)]
        public void EveryPass_CarriesTheClipsUvAndCallsIt(string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            List<string> passes = PackSources.PassIncludes(PackSources.ShaderText(shader));
            int drawing = 0;
            foreach (string pass in passes)
            {
                string text = PackSources.IncludeText(shader, pass);
                if (!text.Contains("SV_POSITION"))
                    continue;

                drawing++;
                StringAssert.IsMatch(@"ANIME_CLIP\(input\)|AnimeCustomClip\(", text, $"{pass} would still draw what an entry shader clips");
                if (!pass.Contains("Forward"))
                    StringAssert.Contains("ANIME_CLIP_COPY(input, output)", text, $"{pass} would clip by an unset UV");
            }

            Assert.Greater(drawing, 1, $"{shaderName}: no passes were found to check");
        }
    }
}
