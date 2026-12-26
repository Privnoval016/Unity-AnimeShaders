using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Ids = AnimeShaders.AnimeShaderIds.Wind;
using Props = AnimeShaders.AnimeShaderIds.MaterialProperties;

namespace AnimeShaders.Tests
{
    /**
     * <summary>The grass shader drawn on one made blade, judged by where it covers the frame: the wind moves its tip and
     * never its root, it thins to nothing past its thinning distances, nothing grows inside the ground's circle, and a bender beside it pushes its tip aside.</summary>
     */
    public class GrassRenderTests
    {
        #region Private Fields

        private const int Pixels = 96;
        private const float BladeHeight = 1.5f;
        private const float BladeWidth = 0.3f;
        private const float Root = -1f;

        private readonly List<Object> _made = new();
        private LitStage _stage;
        private Material _material;
        private Vector4 _windBefore;
        private Vector4 _motionBefore;
        private BenderGlobals _benders;

        #endregion

        #region Helpers

        /** <summary>One upright blade facing the camera: root corners, tip; the grass mesh's layout (uv0 share, side, randoms; uv1 root, height).</summary> */
        private Mesh Blade()
        {
            var mesh = new Mesh { name = "Blade" };
            mesh.SetVertices(new List<Vector3> { new(-BladeWidth * 0.5f, 0f, 0f), new(BladeWidth * 0.5f, 0f, 0f), new(0f, BladeHeight, 0f) });
            mesh.SetUVs(0, new List<Vector4> { new(0f, -1f, 0.5f, 0.5f), new(0f, 1f, 0.5f, 0.5f), new(1f, 0f, 0.5f, 0.5f) });
            var root = new Vector4(0f, 0f, 0f, BladeHeight);
            mesh.SetUVs(1, new List<Vector4> { root, root, root });
            mesh.SetTriangles(new[] { 0, 2, 1 }, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10f);
            _made.Add(mesh);
            return mesh;
        }

        /** <summary>The covered pixels' mean column in rows <paramref name="from" /> to <paramref name="to" />, and how many there are.</summary> */
        private static (float column, int count) Coverage(Color[] frame, int from, int to)
        {
            float sum = 0f;
            int count = 0;
            for (int y = from; y < to; y++)
            for (int x = 0; x < Pixels; x++)
                if (frame[y * Pixels + x].a > 0.5f)
                {
                    sum += x;
                    count++;
                }
            return (count > 0 ? sum / count : float.NaN, count);
        }

        private static int Covered(Color[] frame) => Coverage(frame, 0, Pixels).count;

        private void Wind(float strength) => Shader.SetGlobalVector(Ids.AnimeWind, new Vector4(1f, 0f, strength, 0f));

        private void Bender(Vector3 centre, float radius)
        {
            var holder = new GameObject("Bender");
            _made.Add(holder);
            holder.transform.position = centre;
            var bender = holder.AddComponent<WindBender>();
            SerializedFields.Set(bender, "radius", property => property.floatValue = radius);
            SerializedFields.Set(bender, "offset", property => property.vector3Value = Vector3.zero);
            WindBenders.Write(0f);
        }

        /** <summary>The rows of the blade's two lowest and of its upper part.</summary> */
        private (int root, int tip) Rows()
        {
            float frameHeight = _stage.Camera.orthographicSize * 2f;
            int rootRow = Mathf.CeilToInt((Root + _stage.Camera.orthographicSize) / frameHeight * _stage.Size);
            int tipRows = Mathf.RoundToInt((Root + BladeHeight * 0.8f + _stage.Camera.orthographicSize) / frameHeight * _stage.Size);
            return (rootRow, tipRows);
        }

        #endregion

        [SetUp]
        public void SetUp()
        {
            _windBefore = Shader.GetGlobalVector(Ids.AnimeWind);
            _motionBefore = Shader.GetGlobalVector(Ids.AnimeWindMotion);
            Shader.SetGlobalVector(Ids.AnimeWindMotion, Vector4.zero);
            Wind(0f);
            _benders = new BenderGlobals();
            _stage = new LitStage(Pixels);
            _material = new Material(Shader.Find("Anime/Grass"));
            _made.Add(_material);
            _material.SetVector(Props.GroundCircle, Vector4.zero);
            _material.SetFloat(Props.EarthAmount, 0f);
            _material.SetFloat(Props.GrassNearDistance, 0f);
            _material.SetFloat(Props.GrassSway, 0f);
            _material.SetFloat(Props.GrassBend, 0.3f);
            _material.SetFloat(Props.GrassThinEnd, 0f);
            _stage.Add(Blade(), _material, new Vector3(0f, Root, 0f), Quaternion.identity, Vector3.one);
        }

        [TearDown]
        public void TearDown()
        {
            _stage?.Dispose();
            foreach (Object made in _made)
                if (made != null)
                    Object.DestroyImmediate(made);
            _made.Clear();
            _benders?.Dispose();
            Shader.SetGlobalVector(Ids.AnimeWind, _windBefore);
            Shader.SetGlobalVector(Ids.AnimeWindMotion, _motionBefore);
        }

        [Test]
        public void TheWind_MovesTheTip_AndNeverTheRoot()
        {
            (int rootRow, int tipRows) = Rows();
            Color[] still = _stage.Render();
            var stillRoot = Coverage(still, rootRow, rootRow + 2);
            var stillTop = Coverage(still, rootRow + 10, tipRows);
            Assert.Greater(stillRoot.count, 0, "the blade's root is drawn");
            Assert.Greater(stillTop.count, 0, "the blade's upper part is drawn");

            Wind(2f);
            Color[] blown = _stage.Render();
            var blownRoot = Coverage(blown, rootRow, rootRow + 2);
            var blownTop = Coverage(blown, rootRow + 10, tipRows);
            Assert.Greater(blownTop.column - stillTop.column, 2f, $"the wind along +x leans the upper blade right: {stillTop.column:F1} to {blownTop.column:F1}");
            Assert.AreEqual(stillRoot.column, blownRoot.column, 1f, "the root (its lowest two rows, about a centimetre up) stays where it stands");
        }

        [Test]
        public void ABenderBeside_PushesTheTipAway_AndNeverTheRoot()
        {
            (int rootRow, int tipRows) = Rows();
            Color[] still = _stage.Render();
            var stillRoot = Coverage(still, rootRow, rootRow + 2);
            var stillTop = Coverage(still, rootRow + 10, tipRows);
            Assert.Greater(stillRoot.count, 0, "the blade's root is drawn");
            Assert.Greater(stillTop.count, 0, "the blade's upper part is drawn");

            Bender(new Vector3(-0.6f, 0f, 0f), 1f);
            Color[] parted = _stage.Render();
            var partedRoot = Coverage(parted, rootRow, rootRow + 2);
            var partedTop = Coverage(parted, rootRow + 10, tipRows);
            Assert.Greater(partedTop.column - stillTop.column, 2f, $"a bender on the left pushes the upper blade right: {stillTop.column:F1} to {partedTop.column:F1}");
            Assert.AreEqual(stillRoot.column, partedRoot.column, 1f, "the root stays where it stands");
        }

        [Test]
        public void ABenderHighAbove_MovesNothing()
        {
            (int rootRow, int tipRows) = Rows();
            var still = Coverage(_stage.Render(), rootRow + 10, tipRows);
            Assert.Greater(still.count, 0, "the blade's upper part is drawn");

            Bender(new Vector3(-0.6f, 5f, 0f), 1f);
            var under = Coverage(_stage.Render(), rootRow + 10, tipRows);
            Assert.AreEqual(still.column, under.column, 0.01f, "the same bender 5 m up parts nothing under it");
            Assert.AreEqual(still.count, under.count);
        }

        [Test]
        public void PastItsThinning_TheGrassIsGone()
        {
            Assert.Greater(Covered(_stage.Render()), 0, "no thinning: the blade is drawn");
            _material.SetFloat(Props.GrassThinStart, 1f);
            _material.SetFloat(Props.GrassThinEnd, 2f);
            Assert.AreEqual(0, Covered(_stage.Render()), "the camera stands 5 m off, past the thinning's end");
            _material.SetFloat(Props.GrassThinStart, 20f);
            _material.SetFloat(Props.GrassThinEnd, 40f);
            Assert.Greater(Covered(_stage.Render()), 0, "before the thinning starts, it stands");
        }

        [Test]
        public void InsideTheGroundsCircle_NothingGrows()
        {
            Assert.Greater(Covered(_stage.Render()), 0, "no circle: the blade is drawn");
            _material.SetFloat(Props.EdgeSoftness, 0.01f);
            _material.SetVector(Props.GroundCircle, new Vector4(0f, 0f, 5f, 0f));
            Assert.AreEqual(0, Covered(_stage.Render()), "the root stands inside a 5 m circle");
            _material.SetVector(Props.GroundCircle, new Vector4(50f, 0f, 5f, 0f));
            Assert.Greater(Covered(_stage.Render()), 0, "a circle elsewhere leaves it standing");
        }
    }
}
