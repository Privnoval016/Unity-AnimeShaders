using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Ids = AnimeShaders.AnimeShaderIds.Motes;
using Object = UnityEngine.Object;
using Allocating = UnityEngine.TestTools.Constraints.ConstraintExtensions;

namespace AnimeShaders.Tests
{
    /**
     * <summary>The motes on made data, judged by where they cover the frame: the builder makes the count asked from its
     * seed; the drift moves them; the near fade, the share and a thinned tier hide them; a box repeats as the camera
     * moves and follows it anywhere; the ambience's globals thin lit and glowing motes apart and recolour the glow; a mote is
     * cut to its shape, tinted and tumbled; and the layers are a renderer a row, written the wind, allocating nothing.</summary>
     */
    public class MoteTests
    {
        #region Private Fields

        private const int Pixels = 96;
        private const float Box = 2f;
        private const float CameraDistance = 5f;
        private const float Seen = 0.02f;
        private const float LargeMote = 0.6f;
        private const int CellPixels = 8;

        private readonly List<Object> _made = new();
        private LitStage _stage;
        private Material _material;
        private Vector4 _windBefore;
        private Vector4 _motionBefore;
        private float _dropsBefore;
        private WorldWind _wasBlowing;
        private AmbienceGlobals _ambience;
        private BenderGlobals _benders;

        #endregion

        #region Helpers

        private Mesh Made(int count, int seed = 7)
        {
            Mesh mesh = MoteMeshBuilder.Build(count, seed);
            if (mesh != null)
                _made.Add(mesh);
            return mesh;
        }

        /** <summary>Motes at the given places in the box (0..1 an axis), in the order given.</summary> */
        private Mesh At(params Vector3[] places)
        {
            Mesh mesh = Made(places.Length);
            mesh.SetVertices(places.SelectMany(place => Enumerable.Repeat(place, MoteMeshBuilder.MoteVertices)).ToList());
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * MoteMeshBuilder.NeverCulled);
            return mesh;
        }

        private void Draw(Mesh mesh)
        {
            _stage.Add(mesh, _material, Vector3.zero, Quaternion.identity, Vector3.one);
        }

        private static bool[] Covered(Color[] frame) => frame.Select(pixel => pixel.a > Seen).ToArray();

        private int Count() => Covered(_stage.Render()).Count(covered => covered);

        private static float MeanColumn(bool[] covered) =>
            (float)Enumerable.Range(0, covered.Length).Where(i => covered[i]).Average(i => i % Pixels);

        /** <summary>Which quarters of the frame hold anything.</summary> */
        private int QuartersCovered()
        {
            bool[] covered = Covered(_stage.Render());
            return Enumerable.Range(0, covered.Length).Where(i => covered[i])
                .Select(i => (i % Pixels < Pixels / 2 ? 0 : 1) + (i / Pixels < Pixels / 2 ? 0 : 2)).Distinct().Count();
        }

        /** <summary>One mote in each quarter of the view, at the box's middle depth.</summary> */
        private Mesh Quarters() => At(new Vector3(0.3f, 0.3f, 0.5f), new Vector3(0.7f, 0.3f, 0.5f),
            new Vector3(0.3f, 0.7f, 0.5f), new Vector3(0.7f, 0.7f, 0.5f));

        private Color Strongest() => _stage.Render().OrderByDescending(pixel => pixel.a).First();

        /** <summary>Gives the material a row of shapes, each cell one value all over: 1 a square of the mote's whole size, 0 nothing.</summary> */
        private void Shapes(params float[] cells)
        {
            var row = new Texture2D(cells.Length * CellPixels, CellPixels, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
            _made.Add(row);
            row.SetPixels(Enumerable.Range(0, row.width * row.height).Select(i => new Color(cells[i % row.width / CellPixels], 0f, 0f)).ToArray());
            row.Apply();
            _material.SetTexture(Ids.MoteShapes, row);
            _material.SetFloat(Ids.MoteShapeCount, cells.Length);
        }

        /** <summary>The pixels covered at eight moments of one sway of the wind.</summary> */
        private int[] CountsThroughASway()
        {
            var counts = new int[8];
            for (int i = 0; i < counts.Length; i++)
            {
                Shader.SetGlobalVector(AnimeShaderIds.Wind.AnimeWindMotion, new Vector4(0f, 0f, 0f, i / (float)counts.Length));
                counts[i] = Count();
            }
            return counts;
        }

        private void MoveCamera(float x) => _stage.Camera.transform.position = new Vector3(x, 0f, -CameraDistance);

        #endregion

        [SetUp]
        public void SetUp()
        {
            _windBefore = Shader.GetGlobalVector(AnimeShaderIds.Wind.AnimeWind);
            _motionBefore = Shader.GetGlobalVector(AnimeShaderIds.Wind.AnimeWindMotion);
            _dropsBefore = Shader.GetGlobalFloat(AnimeShaderIds.Director.TierDrops);
            _wasBlowing = WorldWind.Current;
            _ambience = new AmbienceGlobals();
            _benders = new BenderGlobals();
            Shader.SetGlobalVector(AnimeShaderIds.Wind.AnimeWind, Vector4.zero);
            Shader.SetGlobalVector(AnimeShaderIds.Wind.AnimeWindMotion, Vector4.zero);
            Shader.SetGlobalFloat(AnimeShaderIds.Director.TierDrops, 0f);
            _stage = new LitStage(Pixels);
            _material = new Material(Shader.Find(AnimeShaderIds.MoteShader));
            _made.Add(_material);
            _material.SetColor(Ids.MoteColor, Color.white);
            _material.SetFloat(Ids.MoteGlow, 1f);
            _material.SetFloat(Ids.MoteSoftness, 0f);
            _material.SetFloat(Ids.MoteShare, 1f);
            _material.SetVector(Ids.MoteSize, new Vector4(0.2f, 0.2f));
            _material.SetFloat(Ids.MoteLeastSize, 0f);
            _material.SetFloat(Ids.MoteFollowCamera, 1f);
            _material.SetVector(Ids.MoteBox, new Vector4(Box, Box, Box, CameraDistance));
            _material.SetFloat(Ids.MoteBoxFade, 0.05f);
            _material.SetFloat(Ids.MoteNearFade, 0f);
            _material.SetFloat(Ids.MoteDepthFade, 0f);
            _material.SetFloat(Ids.MoteWander, 0f);
        }

        [TearDown]
        public void TearDown()
        {
            _stage?.Dispose();
            foreach (Object made in _made)
                if (made != null)
                    Object.DestroyImmediate(made);
            _made.Clear();
            if (_wasBlowing != null && WorldWind.Current != _wasBlowing)
            {
                _wasBlowing.enabled = false;
                _wasBlowing.enabled = true;
            }
            Shader.SetGlobalVector(AnimeShaderIds.Wind.AnimeWind, _windBefore);
            Shader.SetGlobalVector(AnimeShaderIds.Wind.AnimeWindMotion, _motionBefore);
            Shader.SetGlobalFloat(AnimeShaderIds.Director.TierDrops, _dropsBefore);
            _ambience.Dispose();
            _benders.Dispose();
        }

        [TestCase(1)]
        [TestCase(500)]
        public void TheMesh_HoldsTheCountAsked(int count)
        {
            Mesh mesh = Made(count);
            Assert.AreEqual(count * MoteMeshBuilder.MoteVertices, mesh.vertexCount);
            Assert.AreEqual(count * MoteMeshBuilder.MoteIndices, (int)mesh.GetIndexCount(0));
            Assert.AreEqual(MoteMeshBuilder.VertexBytes, mesh.GetVertexBufferStride(0));
            Assert.AreEqual(HideFlags.DontSave, mesh.hideFlags);
        }

        [Test]
        public void NoMotes_NoMesh()
        {
            Assert.IsNull(MoteMeshBuilder.Build(0, 1));
        }

        [Test]
        public void TheSameSeed_LaysTheSameMotes_AnotherDoesNot()
        {
            CollectionAssert.AreEqual(Made(20, 3).vertices, Made(20, 3).vertices);
            CollectionAssert.AreNotEqual(Made(20, 3).vertices, Made(20, 4).vertices);
        }

        [Test]
        public void TheDrift_MovesTheMotes()
        {
            Draw(At(new Vector3(0.5f, 0.5f, 0.5f)));
            float still = MeanColumn(Covered(_stage.Render()));
            _material.SetVector(Ids.MoteDrift, new Vector4(0.5f, 0f));
            float blown = MeanColumn(Covered(_stage.Render()));
            float metrePixels = Pixels / (_stage.Camera.orthographicSize * 2f);
            Assert.AreEqual(0.5f * metrePixels, blown - still, 2f, "half a metre of drift along +x");
        }

        [Test]
        public void NearerThanTheNearFade_AMoteIsGone()
        {
            Draw(At(new Vector3(0.5f, 0.5f, 0.5f)));
            _material.SetFloat(Ids.MoteNearFade, CameraDistance * 0.4f);
            Assert.Greater(Count(), 0, "past twice the near fade it is whole");
            _material.SetFloat(Ids.MoteNearFade, CameraDistance * 1.2f);
            Assert.AreEqual(0, Count(), "nearer than the near fade it is gone");
        }

        [Test]
        public void TheShare_HidesEvenly_FromNoneToAll()
        {
            Draw(Quarters());
            Assert.AreEqual(4, QuartersCovered(), "a share of 1 draws every mote");
            _material.SetFloat(Ids.MoteShare, 0.5f);
            Assert.AreEqual(2, QuartersCovered(), "half the share, half the motes");
            _material.SetFloat(Ids.MoteShare, 0f);
            Assert.AreEqual(0, Count());
        }

        [Test]
        public void AThinnedTier_DrawsFewer()
        {
            Draw(Quarters());
            _material.SetFloat(Ids.MoteLowTierShare, 0.5f);
            Assert.AreEqual(4, QuartersCovered(), "no drop: the low share is unused");
            Shader.SetGlobalFloat(AnimeShaderIds.Director.TierDrops, (float)AnimeTierDrop.ThinScatter);
            Assert.AreEqual(2, QuartersCovered());
        }

        [Test]
        public void AWholeBoxOn_TheCameraSeesTheSameFrame()
        {
            Draw(Made(12));
            bool[] first = Covered(_stage.Render());
            Assert.IsTrue(first.Any(covered => covered), "motes are in view");
            MoveCamera(Box * 0.5f);
            CollectionAssert.AreNotEqual(first, Covered(_stage.Render()), "half a box on, the motes stand elsewhere in the frame");
            MoveCamera(Box);
            int differing = Covered(_stage.Render()).Zip(first, (now, before) => now != before).Count(differs => differs);
            Assert.LessOrEqual(differing, 4, "a whole box on, the same frame but for a pixel's rounding");
        }

        [Test]
        public void FollowingMotes_AreDrawnFarFromWhereTheyWereMade()
        {
            Draw(Made(12));
            MoveCamera(200f);
            Assert.Greater(Count(), 0);
        }

        [Test]
        public void AFixedBox_StaysAtItsObject()
        {
            Draw(Made(12));
            _material.SetFloat(Ids.MoteFollowCamera, 0f);
            Assert.Greater(Count(), 0, "in view at the object");
            MoveCamera(200f);
            Assert.AreEqual(0, Count(), "left behind");
        }

        [Test]
        public void TheLitShare_ThinsLitMotesOnly_TheGlowShareGlowingOnesOnly()
        {
            Draw(Quarters());
            Shader.SetGlobalVector(AnimeShaderIds.Ambience.AnimeAmbience, new Vector4(0.5f, 0f));
            Assert.AreEqual(4, QuartersCovered(), "the lit share leaves glowing motes alone");
            Shader.SetGlobalVector(AnimeShaderIds.Ambience.AnimeAmbience, new Vector4(0f, 0.5f));
            Assert.AreEqual(2, QuartersCovered(), "the glow share thins them");
            _material.SetFloat(Ids.MoteGlow, 0f);
            _stage.LightFrom(Vector3.back);
            Assert.AreEqual(4, QuartersCovered(), "the glow share leaves lit motes alone");
            Shader.SetGlobalVector(AnimeShaderIds.Ambience.AnimeAmbience, new Vector4(0.5f, 0f));
            Assert.AreEqual(2, QuartersCovered(), "the lit share thins them");
        }

        [Test]
        public void TheGlowColour_ReplacesTheMaterialsByItsAlpha()
        {
            Draw(At(new Vector3(0.5f, 0.5f, 0.5f)));
            Assert.AreEqual(1f, Strongest().g, 0.1f, "white material, no glow colour");
            Shader.SetGlobalVector(AnimeShaderIds.Ambience.AnimeAmbienceGlow, new Vector4(1f, 0f, 0f, 1f));
            Color red = Strongest();
            Assert.Greater(red.r, 0.5f);
            Assert.Less(red.g, 0.1f, "replaced by the glow colour");
            Shader.SetGlobalVector(AnimeShaderIds.Ambience.AnimeAmbienceGlow, new Vector4(1f, 0f, 0f, 0f));
            Assert.AreEqual(1f, Strongest().g, 0.1f, "alpha 0 keeps the material's");
        }

        [Test]
        public void AMote_IsCutToItsShape_AndIsRoundWithNone()
        {
            _material.SetVector(Ids.MoteSize, Vector4.one * LargeMote);
            Draw(At(new Vector3(0.5f, 0.5f, 0.5f)));
            int round = Count();
            Shapes(1f);
            Assert.Greater(Count(), round * 1.15f, "a cell filled to its corners covers more than the dot");
            Shapes(0f);
            Assert.AreEqual(0, Count(), "an empty cell draws nothing");
            _material.SetFloat(Ids.MoteShapeCount, 0f);
            Assert.AreEqual(round, Count(), "no shapes counted: the texture is not read");
        }

        [Test]
        public void EachMote_TakesOneShapeOfTheRow()
        {
            _material.SetVector(Ids.MoteSize, Vector4.one * LargeMote);
            Draw(Made(12));
            Shapes(1f, 1f);
            int all = Count();
            Shapes(1f, 0f);
            int first = Count();
            Shapes(0f, 1f);
            int second = Count();
            Assert.Greater(first, 0, "some motes take the first shape");
            Assert.Greater(second, 0, "others the second");
            Assert.Less(first, all);
            Assert.Less(second, all);
        }

        [Test]
        public void AMoteTooSmallToShowAShape_StaysADot()
        {
            float pixel = _stage.Camera.orthographicSize * 2f / Pixels;
            Draw(At(new Vector3(0.5f, 0.5f, 0.5f)));
            Shapes(0f);
            _material.SetVector(Ids.MoteSize, Vector4.one * (pixel * 2.5f));
            Assert.Greater(Count(), 0, "a few pixels across, it is still a dot");
            _material.SetVector(Ids.MoteSize, Vector4.one * (pixel * 12f));
            Assert.AreEqual(0, Count(), "large enough, it is its empty shape");
        }

        [Test]
        public void TheTints_SpreadTheMotesBetweenThem_WhiteOnesLeaveThem()
        {
            Draw(Made(12));
            Color[] plain = _stage.Render().Where(pixel => pixel.a > Seen).ToArray();
            Assert.IsNotEmpty(plain);
            Assert.IsTrue(plain.All(pixel => Mathf.Abs(pixel.r - pixel.g) < 0.01f), "white tints: every mote is the material's colour");
            _material.SetColor(Ids.MoteTintLow, Color.red);
            _material.SetColor(Ids.MoteTintHigh, Color.green);
            Color[] tinted = _stage.Render().Where(pixel => pixel.a > Seen).ToArray();
            Assert.IsTrue(tinted.Any(pixel => pixel.r > pixel.g + 0.05f), "some motes lean to one tint");
            Assert.IsTrue(tinted.Any(pixel => pixel.g > pixel.r + 0.05f), "others to the other");
        }

        [Test]
        public void ATumblingMote_NarrowsAsItTurns_AStillOneKeepsItsShape()
        {
            _material.SetVector(Ids.MoteSize, Vector4.one * LargeMote);
            Draw(At(new Vector3(0.5f, 0.5f, 0.5f)));
            Shapes(1f);
            int[] still = CountsThroughASway();
            Assert.AreEqual(still.Min(), still.Max(), "no tumble, no turning");
            _material.SetFloat(Ids.MoteTumble, 1f);
            int[] tumbling = CountsThroughASway();
            Assert.Greater(tumbling.Min(), 0, "it never vanishes edge on");
            Assert.Less(tumbling.Min(), tumbling.Max() * 0.7f);
        }

        [Test]
        public void APush_ShiftsAMoteAwayFromIt_EasingIn_AndNotPastItsReach()
        {
            Draw(At(new Vector3(0.5f, 0.5f, 0.5f)));
            _material.SetFloat(Ids.MotePush, 0.5f);
            float still = MeanColumn(Covered(_stage.Render()));

            WindBenders.Push(new Vector3(-0.3f, 0f, 0f), 1f, 1f, 100f);
            WindBenders.Write(0f);
            Assert.AreEqual(still, MeanColumn(Covered(_stage.Render())), 0.5f, "nothing jumps as it lands");
            WindBenders.Write(1f);
            Assert.Greater(MeanColumn(Covered(_stage.Render())), still + 3f, "pushed toward +x, away from the centre");
            _material.SetFloat(Ids.MotePush, 0f);
            Assert.AreEqual(still, MeanColumn(Covered(_stage.Render())), 0.5f, "no push distance, no push");

            _material.SetFloat(Ids.MotePush, 0.5f);
            WindBenders.Reset();
            WindBenders.Push(new Vector3(-0.8f, 0f, 0f), 0.4f, 1f, 100f);
            WindBenders.Write(1f);
            Assert.AreEqual(still, MeanColumn(Covered(_stage.Render())), 0.5f, "out of its reach");
        }

        [Test]
        public void Layers_AreARendererARow_AndAreDestroyedOnDispose()
        {
            var owner = new GameObject("Owner");
            _made.Add(owner);
            var layers = new MoteLayers(new[] { new MoteRow(_material, 5, Vector3.one * Box), new MoteRow(_material, 0, Vector3.one), new MoteRow(null, 5, Vector3.one) }, owner);
            Assert.AreEqual(1, layers.Renderers.Count, "no motes, no material: no layer");
            Renderer renderer = layers.Renderers[0];
            Assert.AreSame(_material, renderer.sharedMaterial, "the row's own material, so an edit to it shows");
            Assert.AreEqual(HideFlags.HideAndDontSave, renderer.gameObject.hideFlags);
            layers.Dispose();
            Assert.IsEmpty(layers.Renderers);
            Assert.IsTrue(renderer == null, "what it made is destroyed");
            Assert.IsTrue(_material != null, "and the shared material is not");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ALayer_IsWrittenWhetherItsBoxFollowsTheCamera_OverTheMaterials(bool follows)
        {
            _material.SetFloat(Ids.MoteFollowCamera, follows ? 0f : 1f);
            var owner = new GameObject("Owner");
            _made.Add(owner);
            using MoteLayer layer = MoteLayer.Make(owner, new MoteRow(_material, 5, Vector3.one * Box), follows);
            var block = new MaterialPropertyBlock();
            layer.Renderer.GetPropertyBlock(block);
            Assert.AreEqual(follows ? 1f : 0f, block.GetFloat(Ids.MoteFollowCamera));
        }

        [Test]
        public void Layers_AreWrittenTheWindsTravel_AndAllocateNothing()
        {
            WorldWind wind = Wind();
            var owner = new GameObject("Owner");
            _made.Add(owner);
            var size = new Vector3(3f, 5f, 0.7f);
            using var layers = new MoteLayers(new[] { new MoteRow(_material, 5, size, 1f), new MoteRow(_material, 5, size, 0f) }, owner);
            var block = new MaterialPropertyBlock();
            wind.Tick(2f);
            layers.Drift(wind);
            layers.Renderers[0].GetPropertyBlock(block);
            var carried = new Vector2(wind.Offset(size.x).x, wind.Offset(size.z).y);
            Assert.That(carried.x, Is.Not.Zero, "the wind blows across x");
            Assert.That(carried.y, Is.Not.Zero, "and z");
            Assert.Less(Vector2.Distance(carried, block.GetVector(Ids.MoteDrift)), 1e-4f, "each axis wrapped at its own side of the box");
            Assert.AreEqual(size, (Vector3)block.GetVector(Ids.MoteBox), "the row's box is the renderer's");
            layers.Renderers[1].GetPropertyBlock(block);
            Assert.AreEqual(Vector4.zero, block.GetVector(Ids.MoteDrift), "a row with no drift share stays");
            Assert.That(() => layers.Drift(wind), Allocating.AllocatingGCMemory(Is.Not));
        }

        [Test]
        public void ABoxOfMotes_DriftsWithTheWind_AsItIsMovedOn()
        {
            WorldWind wind = Wind();
            var holder = new GameObject("Box");
            _made.Add(holder);
            holder.SetActive(false);
            var box = holder.AddComponent<MoteBox>();
            SerializedFields.Set(box, "motes.material", property => property.objectReferenceValue = _material);
            SerializedFields.Set(box, "motes.driftShare", property => property.floatValue = 1f);
            holder.SetActive(true);
            box.Build();
            var block = new MaterialPropertyBlock();
            box.Renderers[0].GetPropertyBlock(block);
            Vector4 still = block.GetVector(Ids.MoteDrift);
            wind.Tick(0.1f);
            box.Advance(0.1f);
            box.Renderers[0].GetPropertyBlock(block);
            Assert.AreNotEqual(still, block.GetVector(Ids.MoteDrift));
        }

        private WorldWind Wind()
        {
            var settings = ScriptableObject.CreateInstance<WindSettings>();
            var made = new GameObject("Wind");
            _made.Add(made);
            _made.Add(settings);
            var wind = made.AddComponent<WorldWind>();
            SerializedFields.Set(settings, "direction", property => property.vector2Value = new Vector2(0.6f, 0.8f));
            SerializedFields.Set(wind, "settings", property => property.objectReferenceValue = settings);
            return wind;
        }
    }
}
