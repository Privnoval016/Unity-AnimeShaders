using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using AnimeShaders.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.TestTools;
using Ids = AnimeShaders.AnimeShaderIds.Wind;
using Object = UnityEngine.Object;
using Allocating = UnityEngine.TestTools.Constraints.ConstraintExtensions;

namespace AnimeShaders.Tests
{
    /**
     * <summary>The wind, on made settings and skies: it travels direction times strength times time, each consumer's
     * offset wraps at its own period without a jump, it takes the sky's direction over its own, keeps moving with the
     * game's time stopped, only the one enabled last writes, gust holds multiply and let go in any order, nothing is
     * allocated as it moves, and its include compiles for every graphics API.</summary>
     */
    public class WindTests
    {
        #region Private Fields

        private const float Strength = 2.5f;
        private const float Gust = 0.8f;
        private const float GustSize = 6f;
        private const float SwayRate = 0.7f;
        private const float Step = 0.05f;
        private const float Tolerance = 1e-3f;

        private readonly List<Object> _made = new();

        private WorldWind _windBefore;
        private SkyPresetApplier _skyBefore;
        private SceneSkySettings _scene;
        private WorldGlobals _world;
        private Vector4 _windGlobal;
        private Vector4 _motionGlobal;
        private float _timeScale;
        private WindSettings _settings;

        #endregion

        #region Helpers

        private static Vector4 Wind => Shader.GetGlobalVector(Ids.AnimeWind);

        private static Vector4 Motion => Shader.GetGlobalVector(Ids.AnimeWindMotion);

        private static Vector2 Direction => new(Wind.x, Wind.y);

        private static void Set(Object target, string field, Action<SerializedProperty> write)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            Assert.IsNotNull(property, $"{target.GetType().Name} has no field {field}");
            write(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Near(Vector2 expected, Vector2 actual, string why)
        {
            Assert.Less(Vector2.Distance(expected, actual), Tolerance, $"{why}: expected {expected:F4}, read {actual:F4}");
        }

        /** <summary>The movement from <paramref name="before" /> to <paramref name="after" /> the short way round a loop of <paramref name="period" />.</summary> */
        private static float Around(float before, float after, float period)
        {
            return Mathf.Repeat(after - before + period * 0.5f, period) - period * 0.5f;
        }

        private GameObject Holder(string name)
        {
            var holder = new GameObject(name);
            holder.SetActive(false);
            _made.Add(holder);
            return holder;
        }

        private WorldWind Made(WindSettings settings)
        {
            GameObject holder = Holder("Wind");
            var wind = holder.AddComponent<WorldWind>();
            Set(wind, "settings", property => property.objectReferenceValue = settings);
            holder.SetActive(true);
            return wind;
        }

        private WindSettings Settings(float strength, Vector2 direction)
        {
            var settings = ScriptableObject.CreateInstance<WindSettings>();
            _made.Add(settings);
            Set(settings, "strength", property => property.floatValue = strength);
            Set(settings, "gustStrength", property => property.floatValue = Gust);
            Set(settings, "gustSize", property => property.floatValue = GustSize);
            Set(settings, "swayRate", property => property.floatValue = SwayRate);
            Set(settings, "direction", property => property.vector2Value = direction);
            return settings;
        }

        private SkyPresetApplier Sky(Vector2 wind)
        {
            var made = new MadeSky().Set("wind", wind);
            _made.Add(made.Preset);
            GameObject holder = Holder("Sky");
            var applier = holder.AddComponent<SkyPresetApplier>();
            Set(applier, "_preset", property => property.objectReferenceValue = made.Preset);
            holder.SetActive(true);
            return applier;
        }

        /** <summary>Steps the wind across many wraps, holding every consumer's offset to the same small movement each step.</summary> */
        private static void AssertContinuous(WorldWind wind)
        {
            float gustPeriod = WindMath.GustPeriod(GustSize);
            float[] periods = { gustPeriod, 13f, 3.5f };
            const float Share = 0.6f;
            Vector2 way = new Vector2(3f, 4f).normalized;
            const float Seconds = 0.25f;
            Vector2 moved = way * (Strength * Seconds);
            wind.Tick(Seconds);
            var before = new Vector2[periods.Length];
            var shared = new Vector2[periods.Length];
            for (int i = 0; i < periods.Length; i++)
            {
                before[i] = wind.Offset(periods[i]);
                shared[i] = wind.Offset(periods[i], Share);
            }
            Vector4 motion = Motion;
            int steps = Mathf.CeilToInt(gustPeriod * 3f / Mathf.Min(moved.x, moved.y));
            for (int step = 0; step < steps; step++)
            {
                wind.Tick(Seconds);
                for (int i = 0; i < periods.Length; i++)
                {
                    float period = periods[i];
                    Vector2 now = wind.Offset(period);
                    Near(moved, new Vector2(Around(before[i].x, now.x, period), Around(before[i].y, now.y, period)), $"the {period} m consumer, step {step}");
                    before[i] = now;
                    now = wind.Offset(period, Share);
                    Near(moved * Share, new Vector2(Around(shared[i].x, now.x, period), Around(shared[i].y, now.y, period)), $"the {period} m consumer at a share, step {step}");
                    shared[i] = now;
                }
                Vector4 next = Motion;
                Near(moved, new Vector2(Around(motion.x, next.x, gustPeriod), Around(motion.y, next.y, gustPeriod)), $"the gust scroll, step {step}");
                Assert.AreEqual(SwayRate * Seconds, Around(motion.w, next.w, 1f), Tolerance, $"the sway phase, step {step}");
                Assert.That(next.w, Is.InRange(0f, 1f));
                motion = next;
            }
        }

        #endregion

        [SetUp]
        public void SetUp()
        {
            _windBefore = WorldWind.Current;
            _skyBefore = SkyPresetApplier.Current;
            if (_skyBefore != null)
                _skyBefore.enabled = false;
            _scene = new SceneSkySettings();
            _world = new WorldGlobals();
            _windGlobal = Wind;
            _motionGlobal = Motion;
            _timeScale = Time.timeScale;
            _settings = Settings(Strength, new Vector2(3f, 4f));
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = _timeScale;
            for (int i = _made.Count - 1; i >= 0; i--)
                if (_made[i] != null)
                    Object.DestroyImmediate(_made[i]);
            _made.Clear();
            Shader.SetGlobalVector(Ids.AnimeWind, _windGlobal);
            Shader.SetGlobalVector(Ids.AnimeWindMotion, _motionGlobal);
            _world.Dispose();
            _scene.Dispose();
            if (_windBefore != null)
            {
                _windBefore.enabled = false;
                _windBefore.enabled = true;
            }
            if (_skyBefore != null)
                _skyBefore.enabled = true;
        }

        [Test]
        public void StrengthZero_LeavesTheScrollUnmoved()
        {
            WorldWind wind = Made(Settings(0f, Vector2.right));
            wind.Tick(Step);
            wind.Tick(100f);
            Near(Vector2.zero, new Vector2(Motion.x, Motion.y), "no strength, no travel");
            Near(Vector2.zero, wind.Offset(13f), "nor for a consumer");
        }

        [Test]
        public void GustZero_GivesASteadyField()
        {
            Set(_settings, "gustStrength", property => property.floatValue = 0f);
            WorldWind wind = Made(_settings);
            using WindGust hold = wind.PushGust(5f);
            wind.Tick(Step);
            Assert.AreEqual(0f, Wind.w);
            Assert.AreEqual(Strength, Wind.z, Tolerance);
        }

        [Test]
        public void TheScroll_IntegratesDirectionStrengthAndTime_AndAStrengthChangeNeverJumpsIt()
        {
            WorldWind wind = Made(_settings);
            Vector2 way = new Vector2(3f, 4f).normalized;
            wind.Tick(1f);
            wind.Tick(0.5f);
            Near(way * (Strength * 1.5f), new Vector2(Motion.x, Motion.y), "direction x strength x time");
            Assert.AreEqual(1f / WindMath.GustPeriod(GustSize), Motion.z, 1e-6f);

            Set(_settings, "strength", property => property.floatValue = Strength * 2f);
            wind.Tick(0f);
            Near(way * (Strength * 1.5f), new Vector2(Motion.x, Motion.y), "a change of strength alone moves nothing");
            wind.Tick(0.5f);
            Near(way * (Strength * 2.5f), new Vector2(Motion.x, Motion.y), "and counts only from then on");
        }

        [TestCase(0f)]
        [TestCase(18000f)]
        public void EveryConsumersWrap_IsContinuous(float secondsBlown)
        {
            WorldWind wind = Made(_settings);
            wind.Tick(secondsBlown);
            AssertContinuous(wind);
        }

        [Test]
        public void Direction_IsTheCurrentSkys_ElseTheSettings()
        {
            WorldWind wind = Made(_settings);
            wind.Tick(Step);
            Near(new Vector2(3f, 4f).normalized, Direction, "no sky: the settings' own");

            SkyPresetApplier sky = Sky(new Vector2(0f, -2f));
            wind.Tick(Step);
            Near(Vector2.down, Direction, "the sky's cloud wind");

            sky.enabled = false;
            wind.Tick(Step);
            Near(new Vector2(3f, 4f).normalized, Direction, "no sky again");
        }

        [Test]
        public void AZeroDirection_GivesNoNaN()
        {
            WorldWind wind = Made(Settings(Strength, Vector2.zero));
            wind.Tick(Step);
            Near(Vector2.zero, Direction, "the settings' zero");
            Sky(Vector2.zero);
            wind.Tick(Step);
            Near(Vector2.zero, Direction, "a sky's zero");
            Near(Vector2.zero, new Vector2(Motion.x, Motion.y), "nothing travelled");
        }

        [UnityTest]
        public IEnumerator TheClock_AdvancesWithGameTimeStopped()
        {
            WorldWind wind = Made(_settings);
            Time.timeScale = 0f;
            for (int i = 0; i < 3; i++)
                yield return null;
            Assert.AreEqual(0f, Time.deltaTime, "the game's time is stopped");
            Assume.That(Time.unscaledDeltaTime, Is.GreaterThan(0f), "the Editor reports no unscaled step to move on");
            Vector2 start = wind.Offset(1000f);
            typeof(WorldWind).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(wind, null);
            Assert.AreNotEqual(start, wind.Offset(1000f), "Update moves the wind on unscaled time while the game's time is stopped");
        }

        [Test]
        public void AHugeDelta_IsClamped_AndACapturesStepWins()
        {
            Assert.AreEqual(0.1f, WindMath.Step(0f, 30f, 0.1f), "a load stall moves one step");
            Assert.AreEqual(0.02f, WindMath.Step(0f, 0.02f, 0.1f), "an ordinary frame as it is");
            Assert.AreEqual(0.04f, WindMath.Step(0.04f, 30f, 0.1f), "a capture's own step");
        }

        [Test]
        public void TheSteadyWind_IsItsDirectionTimesItsStrength_GustsOut_AndNoneIsNothing()
        {
            WorldWind wind = Made(_settings);
            Sky(Vector2.up * 3f);
            using WindGust hold = wind.PushGust(4f);
            Near(Vector2.up * Strength, WorldWind.Steady, "the sky's way, at the settings' strength");
            wind.enabled = false;
            if (_windBefore != null)
                _windBefore.enabled = false;
            Assert.That(WorldWind.Current == null, Is.True, "no wind blows");
            Near(Vector2.zero, WorldWind.Steady, "no wind");
        }

        [Test]
        public void PresetSwitch_ChangesWindAndShares()
        {
            WorldWind wind = Made(_settings);
            using WindGust hold = wind.PushGust(0.5f);
            SkyPresetApplier first = Sky(Vector2.right);
            wind.Tick(1f);
            Near(Vector2.right * Strength, new Vector2(Motion.x, Motion.y), "under the first sky");

            Sky(Vector2.up);
            wind.Tick(1f);
            Near(Vector2.up, Direction, "the second sky's way");
            Near(new Vector2(Strength, Strength), new Vector2(Motion.x, Motion.y), "travel carries on from where it was");
            Assert.AreEqual(Gust * 0.5f, Wind.w, Tolerance, "a gust hold holds across the switch");

            first.enabled = false;
            wind.Tick(0f);
            Near(Vector2.up, Direction, "the sky taken over from changes nothing as it goes");
        }

        [Test]
        public void AWindSwitchedOffAfterAnotherTookOver_LeavesTheGlobals()
        {
            WorldWind first = Made(_settings);
            WorldWind second = Made(Settings(Strength * 2f, Vector2.up));
            second.Tick(Step);
            Vector4 wind = Wind;
            Vector4 motion = Motion;

            first.Tick(1f);
            Assert.AreEqual(wind, Wind, "only the one enabled last writes");
            first.enabled = false;
            Assert.AreEqual(wind, Wind);
            Assert.AreEqual(motion, Motion);
        }

        [Test]
        public void TheOwnerSwitchedOff_ClearsTheGlobals()
        {
            WorldWind wind = Made(_settings);
            wind.Tick(1f);
            Assert.AreNotEqual(Vector4.zero, Wind, "written first");
            Assert.AreNotEqual(Vector4.zero, Motion, "written first");
            wind.enabled = false;
            Assert.AreEqual(Vector4.zero, Wind);
            Assert.AreEqual(Vector4.zero, Motion);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void GustHolds_Multiply_AndReleasedInAnyOrderRestoreOne(bool firstOut)
        {
            WorldWind wind = Made(_settings);
            WindGust first = wind.PushGust(0.5f);
            WindGust second = wind.PushGust();
            second.Multiplier = 0.25f;
            wind.Tick(Step);
            Assert.AreEqual(Gust * 0.125f, Wind.w, Tolerance, "the holds multiply, a set value counting");

            (firstOut ? first : second).Dispose();
            wind.Tick(Step);
            Assert.AreEqual(Gust * (firstOut ? 0.25f : 0.5f), Wind.w, Tolerance);
            (firstOut ? second : first).Dispose();
            first.Dispose();
            wind.Tick(Step);
            Assert.AreEqual(Gust, Wind.w, Tolerance);
        }

        [Test]
        public void ATick_AllocatesNothing()
        {
            Sky(Vector2.right);
            WorldWind wind = Made(_settings);
            using WindGust hold = wind.PushGust(0.5f);
            wind.Tick(Step);
            Assert.That(() => wind.Tick(Step), Allocating.AllocatingGCMemory(Is.Not));
        }

        [Test]
        public void TheWindTable_MatchesTheWindBuffer()
        {
            string text = PackSources.IncludeText(Shader.Find(TestMaterials.CharacterShader), "AnimeWind.hlsl");
            CollectionAssert.AreEquivalent(PackSources.BufferNames(text, "AnimeWind"), PackSources.NameTable(typeof(Ids)));
        }

        [Test]
        public void TheGustPeriod_IsTheNoisesOwn()
        {
            Assert.AreEqual(AnimeNoiseBaker.FbmCells, WindMath.GustCells, "the gust scroll wraps where the noise's G channel repeats");
        }

        [TestCase(ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64)]
        [TestCase(ShaderCompilerPlatform.Vulkan, BuildTarget.StandaloneWindows64)]
        [TestCase(ShaderCompilerPlatform.OpenGLCore, BuildTarget.StandaloneLinux64)]
        [TestCase(ShaderCompilerPlatform.Metal, BuildTarget.StandaloneOSX)]
        [TestCase(ShaderCompilerPlatform.GLES3x, BuildTarget.Android)]
        public void TheInclude_Compiles(ShaderCompilerPlatform platform, BuildTarget target)
        {
            Shader probe = Shader.Find("Hidden/AnimeShaders/Tests/WindProbe");
            Assert.IsNotNull(probe);
            List<string> failures = new List<string>(ShaderCompileCheck.Failures(probe, new[] { new string[0] }, platform, target));
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}
