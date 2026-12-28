using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Director = AnimeShaders.AnimeShaderIds.Director;
using Object = UnityEngine.Object;

namespace AnimeShaders.Tests
{
    /**
     * <summary>The sky under the light director, read from the globals it writes: a pushed cover raises the world's cover
     * and a set left at its defaults changes nothing; with Rolls Over a change eases in and out between the two, never
     * overshooting, and 0 snaps; a release and a push mid-ease carry on from where the sky is; a higher level's sky wins;
     * a tint reaches the sky's tint and an unset one leaves a lower light's; clearing and isolating put the sky at rest
     * at once.</summary>
     */
    public class SkyEaseTests
    {
        #region Private Fields

        private const float Close = 1e-4f;

        private readonly List<Object> _made = new();
        private DirectorGlobals _director;
        private IDisposable _isolated;
        private Func<double> _clock;
        private double _now;

        #endregion

        #region Helpers

        private LightSet Sky(float cover, float rollsOver, Color? tint = null)
        {
            var set = ScriptableObject.CreateInstance<LightSet>();
            set.World.Sky.Overrides = true;
            set.World.Sky.Cover = cover;
            set.World.Sky.RollsOver = rollsOver;
            if (tint != null)
                set.World.Sky.Tint = tint.Value;
            _made.Add(set);
            return set;
        }

        private static float Cover => Shader.GetGlobalVector(Director.WorldScalars).z;

        private static Vector4 Tint => Shader.GetGlobalVector(Director.SkyTint);

        /** <summary>Moves the clock <paramref name="seconds" /> on and lets the ease catch up.</summary> */
        private void Wait(double seconds)
        {
            _now += seconds;
            SkyEase.Tick();
        }

        #endregion

        [SetUp]
        public void SetUp()
        {
            _director = new DirectorGlobals();
            _clock = SkyEase.Clock;
            _now = 100f;
            SkyEase.Clock = () => _now;
            _isolated = AnimeLightDirector.Isolate();
        }

        [TearDown]
        public void TearDown()
        {
            _isolated.Dispose();
            SkyEase.Clock = _clock;
            _director.Dispose();
            foreach (Object made in _made)
                Object.DestroyImmediate(made);
            _made.Clear();
        }

        [Test]
        public void APushedCover_RaisesTheWorldsCover_AndASetAtItsDefaultsChangesNoGlobal()
        {
            using (AnimeLightDirector.Push(Sky(0.8f, 0f), LightLevel.Shot))
                Assert.AreEqual(0.8f, Cover, Close, "the pushed cover reaches the world's");

            var plain = ScriptableObject.CreateInstance<LightSet>();
            _made.Add(plain);
            plain.World.Sky.Overrides = true;
            using (AnimeLightDirector.Push(plain, LightLevel.Shot))
            {
                Assert.AreEqual(0f, Cover, Close, "a sky left at its defaults raises no cover");
                Assert.AreEqual(Vector4.zero, Tint, "and tints nothing");
            }
        }

        [Test]
        public void WithRollsOver_ACoverEasesInAndOut_BetweenTheTwo_NeverOvershooting()
        {
            var token = AnimeLightDirector.Push(Sky(1f, 2f), LightLevel.Shot);
            Assert.AreEqual(0f, Cover, Close, "it starts where the sky was");
            Wait(1f);
            Assert.That(Cover, Is.GreaterThan(0f).And.LessThan(1f), "halfway, between the two");
            Wait(1.5f);
            Assert.AreEqual(1f, Cover, Close, "past its seconds, all the way, and no further");

            token.Dispose();
            Assert.AreEqual(1f, Cover, Close, "released, it starts from where it is");
            Wait(1f);
            Assert.That(Cover, Is.GreaterThan(0f).And.LessThan(1f), "and eases out over the released light's seconds");
            Wait(1.5f);
            Assert.AreEqual(0f, Cover, Close, "to rest");
        }

        [Test]
        public void ASkyClockGiven_IsWhatTheSkyRollsOverOn_AndNonePutsRealTimeBack()
        {
            double given = 5d;
            AnimeLightDirector.SkyClock = () => given;
            using (AnimeLightDirector.Push(Sky(1f, 2f), LightLevel.Shot))
            {
                Wait(10f);
                Assert.AreEqual(0f, Cover, Close, "the clock given has not moved, so neither has the sky");
                given += 2.5d;
                SkyEase.Tick();
                Assert.AreEqual(1f, Cover, Close, "past its seconds on the clock given, all the way");
            }

            AnimeLightDirector.SkyClock = null;
            Assert.AreSame(SkyEase.RealTime, AnimeLightDirector.SkyClock);
        }

        [Test]
        public void ATint_EasesInAsTheCoverDoes()
        {
            var slate = new Color(0.4f, 0.45f, 0.55f, 1f);
            using (AnimeLightDirector.Push(Sky(1f, 2f, slate), LightLevel.Shot))
            {
                Assert.AreEqual(0f, Tint.y, Close, "it starts untinted");
                Wait(1f);
                Assert.That(Tint.y, Is.LessThan(0f).And.GreaterThan(slate.linear.g - 1f), "halfway, between none and the slate");
                Wait(1.5f);
                Assert.AreEqual(slate.linear.g - 1f, Tint.y, Close, "past its seconds, the slate");
            }
        }

        [Test]
        public void RollsOverZero_ChangesTheSkyAtOnce()
        {
            using (AnimeLightDirector.Push(Sky(1f, 0f), LightLevel.Shot))
                Assert.AreEqual(1f, Cover, Close);
            Assert.AreEqual(0f, Cover, Close);
        }

        [Test]
        public void AReleaseAndAPushMidEase_CarryOnFromWhereTheSkyIs()
        {
            var first = AnimeLightDirector.Push(Sky(1f, 2f), LightLevel.Shot);
            Wait(1f);
            float midway = Cover;
            first.Dispose();
            Assert.AreEqual(midway, Cover, Close, "a release mid-ease jumps nowhere");
            using (AnimeLightDirector.Push(Sky(1f, 2f), LightLevel.Shot))
            {
                Assert.AreEqual(midway, Cover, Close, "nor does a push");
                Wait(0.5f);
                Assert.That(Cover, Is.GreaterThan(midway), "it carries on toward the new light");
            }
        }

        [Test]
        public void AHigherLevelsSky_Wins()
        {
            using (AnimeLightDirector.Push(Sky(1f, 0f), LightLevel.Base))
            using (AnimeLightDirector.Push(Sky(0.3f, 0f), LightLevel.Shot))
                Assert.AreEqual(0.3f, Cover, Close);
        }

        [Test]
        public void ATint_ReachesTheSkysTint_AndAnUnsetOneLeavesALowerLightsTint()
        {
            var slate = new Color(0.5f, 0.55f, 0.65f, 1f);
            using (AnimeLightDirector.Push(Sky(0f, 0f, slate), LightLevel.Base))
            {
                Assert.AreEqual(slate.linear.g - 1f, Tint.y, Close, "the tint, linear, less one");
                using (AnimeLightDirector.Push(Sky(0.5f, 0f), LightLevel.Shot))
                    Assert.AreEqual(slate.linear.g - 1f, Tint.y, Close, "a light that sets no tint leaves the lower one's");
            }
            Assert.AreEqual(Vector4.zero, Tint, "released, no tint");
        }

        [Test]
        public void ClearingAndIsolating_PutTheSkyAtRestAtOnce()
        {
            AnimeLightDirector.Push(Sky(1f, 3f), LightLevel.Shot);
            Wait(1f);
            AnimeLightDirector.Clear();
            Assert.AreEqual(0f, Cover, Close, "cleared mid-ease, at rest");
            Assert.IsFalse(SkyEase.Easing, "and no longer easing");

            using (AnimeLightDirector.Push(Sky(1f, 0f), LightLevel.Shot))
            {
                using (AnimeLightDirector.Isolate())
                    Assert.AreEqual(0f, Cover, Close, "isolated, the sky at rest at once");
                Assert.AreEqual(1f, Cover, Close, "put back at once");
            }
        }
    }
}
