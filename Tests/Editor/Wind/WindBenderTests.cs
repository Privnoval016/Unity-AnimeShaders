using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Ids = AnimeShaders.AnimeShaderIds.WindBenders;
using Allocating = UnityEngine.TestTools.Constraints.ConstraintExtensions;

namespace AnimeShaders.Tests
{
    /**
     * <summary>The benders, on made bodies and cameras: bodies fill their slots, the nearest the main camera when there
     * are too many; pushes keep to their own slots, fade and free them; whatever leaves is zeroed; the wind that writes
     * publishes and clears them; and nothing is allocated.</summary>
     */
    public class WindBenderTests
    {
        #region Private Fields

        private const float Radius = 0.5f;
        private const float Tolerance = 1e-4f;

        private readonly List<GameObject> _made = new();
        private readonly List<Camera> _cameras = new();
        private BenderGlobals _benders;
        private WorldWind _windBefore;
        private Vector4 _windGlobal;
        private Vector4 _motionGlobal;

        #endregion

        #region Helpers

        private static Vector4[] Places => Shader.GetGlobalVectorArray(Ids.AnimeBenders);

        private static Vector4[] Strengths => Shader.GetGlobalVectorArray(Ids.AnimeBenderStrengths);

        private static Vector4 Use => Shader.GetGlobalVector(Ids.AnimeBenderUse);

        private GameObject Holder(string name, Vector3 position)
        {
            var holder = new GameObject(name);
            holder.transform.position = position;
            _made.Add(holder);
            return holder;
        }

        /** <summary>A body whose sphere's centre stands at x = <paramref name="x" />.</summary> */
        private WindBender Body(float x, float radius = Radius)
        {
            GameObject holder = Holder("Body", new Vector3(x, 0f, 0f));
            holder.SetActive(false);
            var bender = holder.AddComponent<WindBender>();
            SerializedFields.Set(bender, "radius", property => property.floatValue = radius);
            SerializedFields.Set(bender, "offset", property => property.vector3Value = Vector3.zero);
            holder.SetActive(true);
            return bender;
        }

        private void MainCamera(Vector3 position)
        {
            GameObject holder = Holder("Camera", position);
            holder.tag = "MainCamera";
            holder.AddComponent<Camera>();
            Assert.AreSame(holder.GetComponent<Camera>(), Camera.main, "the made camera is the main one");
        }

        private static List<float> BodyColumns()
        {
            var columns = new List<float>();
            for (int i = 0; i < (int)Use.x; i++)
                columns.Add(Places[i].x);
            return columns;
        }

        private static void AssertEmptyFrom(int from, int to)
        {
            for (int i = from; i < to; i++)
            {
                Assert.AreEqual(Vector4.zero, Places[i], $"slot {i}'s sphere");
                Assert.AreEqual(Vector4.zero, Strengths[i], $"slot {i}'s strength");
            }
        }

        #endregion

        [SetUp]
        public void SetUp()
        {
            _windBefore = WorldWind.Current;
            _windGlobal = Shader.GetGlobalVector(AnimeShaderIds.Wind.AnimeWind);
            _motionGlobal = Shader.GetGlobalVector(AnimeShaderIds.Wind.AnimeWindMotion);
            _benders = new BenderGlobals();
            for (Camera camera = Camera.main; camera != null; camera = Camera.main)
            {
                camera.enabled = false;
                _cameras.Add(camera);
            }
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
                if (_made[i] != null)
                    Object.DestroyImmediate(_made[i]);
            _made.Clear();
            foreach (Camera camera in _cameras)
                camera.enabled = true;
            _cameras.Clear();
            _benders.Dispose();
            Shader.SetGlobalVector(AnimeShaderIds.Wind.AnimeWind, _windGlobal);
            Shader.SetGlobalVector(AnimeShaderIds.Wind.AnimeWindMotion, _motionGlobal);
            if (_windBefore != null)
            {
                _windBefore.enabled = false;
                _windBefore.enabled = true;
            }
        }

        [Test]
        public void NothingRegistered_WritesNothing()
        {
            var untouched = new Vector4(7f, 7f, 7f, 7f);
            Shader.SetGlobalVector(Ids.AnimeBenderUse, untouched);
            WindBenders.Write(0.1f);
            Assert.AreEqual(untouched, Use);
        }

        [Test]
        public void OneBody_TakesTheFirstSlot_AndTheRestAreZero()
        {
            Body(3f);
            WindBenders.Write(0f);
            Assert.AreEqual(new Vector4(1f, 0f, 0f, 0f), Use);
            Assert.AreEqual(new Vector4(3f, 0f, 0f, Radius), Places[0]);
            Assert.AreEqual(1f, Strengths[0].x, Tolerance);
            AssertEmptyFrom(1, WindBenders.Slots);
        }

        [Test]
        public void ABodysOffset_TurnsWithIt()
        {
            WindBender body = Body(3f);
            SerializedFields.Set(body, "offset", property => property.vector3Value = new Vector3(0f, 0.5f, 2f));
            body.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            WindBenders.Write(0f);
            Assert.Less(Vector3.Distance(Places[0], new Vector3(5f, 0.5f, 0f)), Tolerance);
        }

        [Test]
        public void ABodyInAPrefabOpenedAlone_PartsNothing()
        {
            UnityEngine.SceneManagement.Scene alone = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(Body(1f).gameObject, alone);
                Body(2f);
                WindBenders.Write(0f);
                CollectionAssert.AreEqual(new[] { 2f }, BodyColumns());
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(alone);
            }
        }

        [Test]
        public void APushMadeWithNoWind_IsForgottenAsOneComes_AndASecondWindForgetsNone()
        {
            if (_windBefore != null)
                _windBefore.enabled = false;
            Assume.That(WorldWind.Current, Is.Null, "one wind in the open scenes");
            WindBenders.Push(Vector3.zero, 1f, 1f, 1f);
            var wind = Holder("Wind", Vector3.zero).AddComponent<WorldWind>();
            wind.Tick(0f);
            Assert.AreEqual(0f, Use.y, "it would have played late");

            WindBenders.Push(Vector3.zero, 1f, 1f, 1f);
            var second = Holder("Second", Vector3.zero).AddComponent<WorldWind>();
            second.Tick(0f);
            Assert.AreEqual(1f, Use.y);

            Object.DestroyImmediate(second.gameObject);
            Assert.AreSame(wind, WorldWind.Current, "the one before writes again");
        }

        [Test]
        public void TwelveBodies_AllTakeASlot()
        {
            var expected = new List<float>();
            for (int i = 0; i < WindBenders.BodySlots; i++)
            {
                Body(i);
                expected.Add(i);
            }
            WindBenders.Write(0f);
            CollectionAssert.AreEquivalent(expected, BodyColumns());
            AssertEmptyFrom(WindBenders.BodySlots, WindBenders.Slots);
        }

        [Test]
        public void ThirteenBodies_TheTwelveNearestTheCameraAreWritten()
        {
            MainCamera(new Vector3(0f, 0f, -1f));
            var expected = new List<float>();
            for (int i = WindBenders.BodySlots; i >= 0; i--)
                Body(i);
            for (int i = 0; i < WindBenders.BodySlots; i++)
                expected.Add(i);
            WindBenders.Write(0f);
            CollectionAssert.AreEquivalent(expected, BodyColumns(), "the farthest, registered first, is left out");
        }

        [Test]
        public void WithNoMainCamera_TheFirstRegisteredAreWritten()
        {
            var expected = new List<float>();
            for (int i = WindBenders.BodySlots; i >= 0; i--)
            {
                Body(i);
                if (i > 0)
                    expected.Add(i);
            }
            WindBenders.Write(0f);
            CollectionAssert.AreEqual(expected, BodyColumns());
        }

        [Test]
        public void Pushes_NeverTakeABodySlot_AndTheOldestIsReplaced()
        {
            for (int i = 0; i < WindBenders.BodySlots; i++)
                Body(i);
            const int Pushed = WindBenders.PushSlots * 2 + 1;
            for (int i = 0; i < Pushed; i++)
                WindBenders.Push(new Vector3(100f + i, 0f, 0f), 1f, 1f, 1f);
            WindBenders.Write(0f);

            Assert.AreEqual(new Vector4(WindBenders.BodySlots, WindBenders.PushSlots, 0f, 0f), Use);
            for (int i = 0; i < WindBenders.BodySlots; i++)
                Assert.Less(Places[i].x, 100f, $"slot {i} keeps its body");
            var pushes = new List<float>();
            var latest = new List<float>();
            for (int i = 0; i < WindBenders.PushSlots; i++)
            {
                pushes.Add(Places[WindBenders.BodySlots + i].x);
                latest.Add(100f + Pushed - 1 - i);
            }
            CollectionAssert.AreEquivalent(latest, pushes, "the latest pushes hold the slots");
        }

        [Test]
        public void APush_FadesToNothing_AndFreesItsSlot()
        {
            WindBenders.Push(Vector3.one, 2f, 0.8f, 1f);
            WindBenders.Write(0f);
            int slot = WindBenders.BodySlots;
            Assert.AreEqual(new Vector4(1f, 1f, 1f, 2f), Places[slot]);
            Assert.AreEqual(0.8f, Strengths[slot].x, Tolerance);
            WindBenders.Write(0.5f);
            Assert.AreEqual(0.4f, Strengths[slot].x, Tolerance, "half its time left, half its strength");
            Assert.AreEqual(0.5f, Strengths[slot].y, Tolerance, "its age, which motes ease in by");

            WindBenders.Write(0.6f);
            Assert.AreEqual(Vector4.zero, Use);
            AssertEmptyFrom(0, WindBenders.Slots);
            WindBenders.Push(Vector3.zero, 1f, 1f, 1f);
            WindBenders.Write(0f);
            Assert.AreEqual(1f, Places[slot].w, "the freed first push slot is taken again");
        }

        [Test]
        public void APushWithARise_ComesOnFromNothing_ThenFadesAsOneWithout()
        {
            const float Rise = 0.4f;
            WindBenders.Push(Vector3.zero, 1f, 1f, 1f, Rise);
            WindBenders.Push(Vector3.right * 5f, 1f, 1f, 1f);
            int eased = WindBenders.BodySlots;
            WindBenders.Write(0f);
            Assert.AreEqual(0f, Strengths[eased].x, Tolerance, "nothing as it starts");
            Assert.AreEqual(1f, Strengths[eased + 1].x, Tolerance, "one without a rise is whole at once");

            float last = 0f;
            for (int i = 0; i < 3; i++)
            {
                WindBenders.Write(Rise / 4f);
                Assert.Greater(Strengths[eased].x, last, "coming on");
                Assert.Less(Strengths[eased].x, Strengths[eased + 1].x, "not whole before its rise is over");
                last = Strengths[eased].x;
            }

            WindBenders.Write(Rise / 2f);
            Assert.AreEqual(Strengths[eased + 1].x, Strengths[eased].x, Tolerance, "past its rise, the same fade");
            Assert.Greater(Strengths[eased].x, 0f);
        }

        [Test]
        public void PushesOnOneSpot_RenewOne_WithNoJump_AndNoOtherLost()
        {
            const float Rise = 0.4f;
            int slot = WindBenders.BodySlots;
            for (int i = 1; i < WindBenders.PushSlots; i++)
                WindBenders.Push(Vector3.right * (10f * i), 1f, 1f, 10f);
            WindBenders.Push(Vector3.zero, 2f, 1f, 1f, Rise);
            int renewed = slot + WindBenders.PushSlots - 1;
            WindBenders.Write(Rise);
            float before = Strengths[renewed].x;
            Assert.Greater(before, 0f, "it stands");

            for (int i = 0; i < WindBenders.PushSlots * 2; i++)
                WindBenders.Push(Vector3.forward * 0.5f, 1f, 1f, 1f, Rise);
            WindBenders.Write(0f);
            Assert.AreEqual(WindBenders.PushSlots, Use.y, Tolerance, "still one slot for the spot");
            for (int i = 1; i < WindBenders.PushSlots; i++)
                Assert.AreEqual(10f * i, Places[slot + i - 1].x, "the others keep theirs");
            Assert.AreEqual(before, Strengths[renewed].x, Tolerance, "from the level it was at");
            Assert.AreEqual(2f, Places[renewed].w, "a smaller one never draws it in");
            Assert.AreEqual(Rise, Strengths[renewed].y, Tolerance, "its spot has been pushed all this while");

            WindBenders.Write(Rise);
            Assert.AreEqual(Rise * 2f, Strengths[renewed].y, Tolerance);
            WindBenders.Write(1f - Rise - 0.05f);
            Assert.Greater(Strengths[renewed].x, 0f, "it lasts the new push's time");
            WindBenders.Write(0.1f);
            Assert.AreEqual(Vector4.zero, Strengths[renewed], "and no longer");
        }

        [Test]
        public void AWeakerPushOnTheSpot_NeverLowersIt()
        {
            WindBenders.Push(Vector3.zero, 1f, 0.8f, 1f);
            WindBenders.Push(Vector3.zero, 1f, 0.2f, 1f);
            WindBenders.Write(0f);
            Assert.AreEqual(0.8f, Strengths[WindBenders.BodySlots].x, Tolerance);
        }

        [Test]
        public void AShortPushOnALongOnesSpot_NeverEndsItSooner()
        {
            WindBenders.Push(Vector3.zero, 1f, 1f, 4f);
            WindBenders.Push(Vector3.zero, 1f, 0.1f, 0.5f);
            WindBenders.Write(3.9f);
            Assert.Greater(Strengths[WindBenders.BodySlots].x, 0f, "the long one's time stands");
        }

        [Test]
        public void APushRenewedWhileItRises_StillReachesItsStrength()
        {
            const float Rise = 0.4f;
            int slot = WindBenders.BodySlots;
            WindBenders.Push(Vector3.zero, 1f, 1f, 10f, Rise);
            WindBenders.Push(Vector3.zero, 1f, 0.1f, 1f, Rise);
            WindBenders.Push(Vector3.right * 5f, 1f, 1f, 10f, Rise);
            WindBenders.Write(Rise);
            Assert.Greater(Strengths[slot + 1].x, 0f, "one never renewed, to compare with");
            Assert.AreEqual(Strengths[slot + 1].x, Strengths[slot].x, Tolerance, "a weak one on its first frame takes nothing from it");
        }

        [Test]
        public void ASlowerRiseOnARisingPush_NeverHoldsItBack()
        {
            const float Rise = 0.4f;
            WindBenders.Push(Vector3.zero, 1f, 1f, 1f, Rise);
            WindBenders.Push(Vector3.zero, 1f, 0.1f, 1f, 10f);
            WindBenders.Push(Vector3.right * 5f, 1f, 1f, 1f, Rise);
            WindBenders.Write(Rise);
            Assert.AreEqual(Strengths[WindBenders.BodySlots + 1].x, Strengths[WindBenders.BodySlots].x, Tolerance);
        }

        [Test]
        public void ARenewedPush_CountsAsTheYoungest()
        {
            for (int i = 0; i < WindBenders.PushSlots; i++)
                WindBenders.Push(Vector3.right * (10f * i), 1f, 1f, 10f);
            WindBenders.Push(Vector3.zero, 1f, 1f, 10f);
            WindBenders.Push(Vector3.forward * 50f, 1f, 1f, 10f);
            WindBenders.Write(0f);
            Assert.AreEqual(new Vector4(0f, 0f, 0f, 1f), Places[WindBenders.BodySlots], "the renewed one stays");
            Assert.AreEqual(50f, Places[WindBenders.BodySlots + 1].z, "the oldest left is the one replaced");
        }

        [TestCase(0f, 2.5f)]
        [TestCase(2.5f, 0f)]
        public void APushOnTwoSpots_RenewsTheNearer_WhicheverCameFirst(float first, float second)
        {
            WindBenders.Push(Vector3.right * first, 4f, 1f, 1f);
            WindBenders.Push(Vector3.right * second, 4f, 1f, 1f);
            WindBenders.Push(Vector3.right * 1.9f, 4f, 1f, 5f);
            WindBenders.Write(2f);
            int nearer = first > second ? 0 : 1;
            Assert.AreEqual(2.5f, Places[WindBenders.BodySlots + nearer].x, "the nearer one lasts on");
            Assert.AreEqual(0f, Places[WindBenders.BodySlots + 1 - nearer].w, "the farther one ran out");
        }

        [Test]
        public void APushPastHalfTheRadius_IsAnother()
        {
            WindBenders.Push(Vector3.zero, 2f, 1f, 1f);
            WindBenders.Push(Vector3.right * 1.1f, 2f, 1f, 1f);
            WindBenders.Write(0f);
            Assert.AreEqual(2f, Use.y);
        }

        [Test]
        public void APushOfNothing_IsIgnored()
        {
            WindBenders.Push(Vector3.zero, 0f, 1f, 1f);
            WindBenders.Push(Vector3.zero, 1f, 0f, 1f);
            WindBenders.Push(Vector3.zero, 1f, 1f, 0f);
            WindBenders.Write(0f);
            Assert.AreEqual(Vector4.zero, Use);
        }

        [Test]
        public void DisabledAndDestroyedBodies_Leave_AndTheirSlotsAreZeroedOnce()
        {
            WindBender first = Body(1f);
            WindBender second = Body(2f);
            WindBenders.Write(0f);
            Assert.AreEqual(2f, Use.x, "both written first");

            first.enabled = false;
            WindBenders.Write(0f);
            CollectionAssert.AreEqual(new[] { 2f }, BodyColumns());
            AssertEmptyFrom(1, WindBenders.Slots);

            Object.DestroyImmediate(second.gameObject);
            WindBenders.Write(0f);
            Assert.AreEqual(Vector4.zero, Use);
            AssertEmptyFrom(0, WindBenders.Slots);

            var untouched = new Vector4(7f, 7f, 7f, 7f);
            Shader.SetGlobalVector(Ids.AnimeBenderUse, untouched);
            WindBenders.Write(0f);
            Assert.AreEqual(untouched, Use, "once emptied, nothing more is written");
        }

        [Test]
        public void ABodyWithNoRadius_Warns_AndTakesNothing()
        {
            LogAssert.Expect(LogType.Warning, "Body: a wind bender with no radius parts nothing.");
            Body(1f, 0f);
            Body(2f);
            WindBenders.Write(0f);
            CollectionAssert.AreEqual(new[] { 2f }, BodyColumns());
        }

        [Test]
        public void AReset_DropsPushes_AndEmptiesTheSlots()
        {
            WindBenders.Push(Vector3.zero, 1f, 1f, 10f);
            WindBenders.Write(0f);
            Assert.AreEqual(1f, Use.y, "written first");
            WindBenders.Reset();
            Assert.AreEqual(Vector4.zero, Use);
            AssertEmptyFrom(0, WindBenders.Slots);
            WindBenders.Write(0f);
            Assert.AreEqual(Vector4.zero, Use, "the push does not come back");
        }

        [Test]
        public void TheWind_PublishesThemAsItSteps_AndClearsThemAsItGoes()
        {
            var wind = Holder("Wind", Vector3.zero).AddComponent<WorldWind>();
            Body(3f);
            WindBenders.Push(Vector3.zero, 1f, 1f, 1f);
            wind.Tick(0.25f);
            Assert.AreEqual(new Vector4(1f, 1f, 0f, 0f), Use);
            Assert.AreEqual(0.75f, Strengths[WindBenders.BodySlots].x, Tolerance, "the wind's step ages the push");

            wind.enabled = false;
            Assert.AreEqual(Vector4.zero, Use);
            AssertEmptyFrom(0, WindBenders.Slots);
        }

        [Test]
        public void AWrite_AllocatesNothing()
        {
            MainCamera(Vector3.zero);
            for (int i = 0; i <= WindBenders.BodySlots; i++)
                Body(i);
            WindBenders.Push(Vector3.zero, 1f, 1f, 100f);
            WindBenders.Write(0.01f);
            Assert.That(() => WindBenders.Write(0.01f), Allocating.AllocatingGCMemory(Is.Not));
        }

        [Test]
        public void TheInclude_NamesTheGlobals_AndHoldsAsManySlots()
        {
            string text = PackSources.IncludeText(Shader.Find(TestMaterials.CharacterShader), "AnimeWindBenders.hlsl");
            foreach (string name in PackSources.NameTable(typeof(Ids)))
                StringAssert.Contains(name, text);
            Assert.AreEqual(WindBenders.BodySlots.ToString(), PackSources.Capture(text, @"#define ANIME_BENDER_BODIES (\d+)"));
            Assert.AreEqual(WindBenders.PushSlots.ToString(), PackSources.Capture(text, @"#define ANIME_BENDER_PUSHES (\d+)"));
            Assert.AreEqual(WindBenders.Slots.ToString(), PackSources.Capture(text, @"#define ANIME_BENDER_SLOTS (\d+)"));
        }
    }
}
