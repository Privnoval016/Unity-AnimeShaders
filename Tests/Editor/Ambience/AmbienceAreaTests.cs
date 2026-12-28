using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Ids = AnimeShaders.AnimeShaderIds.Ambience;
using Object = UnityEngine.Object;
using Allocating = UnityEngine.TestTools.Constraints.ConstraintExtensions;

namespace AnimeShaders.Tests
{
    /**
     * <summary>The ambience on made data: areas push their profile inside their box, the last entered wins; holds take the
     * lowest and ease on the seconds stepped; a sky's row changes the globals and the gusts; and a step allocates
     * nothing.</summary>
     */
    public class AmbienceAreaTests
    {
        #region Private Fields

        private readonly List<Object> _made = new();

        private AmbienceDirector _directorBefore;
        private SkyPresetApplier _skyBefore;
        private SceneSkySettings _scene;
        private WorldGlobals _world;
        private AmbienceGlobals _ambience;

        #endregion

        #region Helpers

        private static Vector4 Ambience => Shader.GetGlobalVector(Ids.AnimeAmbience);

        private T Asset<T>() where T : ScriptableObject
        {
            var made = ScriptableObject.CreateInstance<T>();
            _made.Add(made);
            return made;
        }

        private T Component<T>(string name) where T : MonoBehaviour
        {
            var holder = new GameObject(name);
            _made.Add(holder);
            return holder.AddComponent<T>();
        }

        private AmbienceProfile Profile(params AmbienceSkyRow[] skies)
        {
            var material = new Material(Shader.Find(AnimeShaderIds.MoteShader));
            _made.Add(material);
            var profile = Asset<AmbienceProfile>();
            profile.SetRows(new[] { new MoteRow(material, 3, Vector3.one) }, skies);
            return profile;
        }

        private AmbienceDirector Director(AmbienceProfile profile)
        {
            var director = Component<AmbienceDirector>("Director");
            director.enabled = false;
            SerializedFields.Set(director, "baseProfile", property => property.objectReferenceValue = profile);
            director.enabled = true;
            return director;
        }

        private AmbienceArea Area(AmbienceProfile profile, Vector3 position, float scale = 1f)
        {
            var area = Component<AmbienceArea>("Area");
            area.enabled = false;
            area.transform.position = position;
            area.transform.localScale = Vector3.one * scale;
            SerializedFields.Set(area, "profile", property => property.objectReferenceValue = profile);
            SerializedFields.Set(area, "size", property => property.vector3Value = Vector3.one * 2f);
            SerializedFields.Set(area, "edgeMargin", property => property.floatValue = 0.5f);
            area.enabled = true;
            return area;
        }

        /** <summary>Which profile's layer is drawn: the first enabled renderer's material name.</summary> */
        private static int Shown(AmbienceDirector director)
        {
            for (int i = 0; i < director.Renderers.Count; i++)
                if (director.Renderers[i].enabled)
                    return i;
            return -1;
        }

        /** <summary>A made wind blowing in place of the scene's, which writes again on dispose.</summary> */
        private sealed class Blowing : IDisposable
        {
            private readonly WorldWind _wind;
            private readonly Vector4 _blew = Shader.GetGlobalVector(AnimeShaderIds.Wind.AnimeWind);
            private readonly Vector4 _moved = Shader.GetGlobalVector(AnimeShaderIds.Wind.AnimeWindMotion);

            public Blowing(AmbienceAreaTests test)
            {
                _wind = test.Component<WorldWind>("Wind");
                var settings = test.Asset<WindSettings>();
                SerializedFields.Set(_wind, "settings", property => property.objectReferenceValue = settings);
            }

            /** <summary>How hard the wind gusts now.</summary> */
            public float Gusts()
            {
                _wind.Tick(0f);
                return Shader.GetGlobalVector(AnimeShaderIds.Wind.AnimeWind).w;
            }

            /** <summary>Blows on for <paramref name="seconds" />.</summary> */
            public void Move(float seconds) => _wind.Tick(seconds);

            public void Dispose()
            {
                _wind.enabled = false;
                Shader.SetGlobalVector(AnimeShaderIds.Wind.AnimeWind, _blew);
                Shader.SetGlobalVector(AnimeShaderIds.Wind.AnimeWindMotion, _moved);
            }
        }

        private void Sky(SkyPreset preset)
        {
            var applier = Component<SkyPresetApplier>("Sky");
            applier.enabled = false;
            SerializedFields.Set(applier, "_preset", property => property.objectReferenceValue = preset);
            applier.enabled = true;
        }

        #endregion

        [SetUp]
        public void SetUp()
        {
            _directorBefore = AmbienceDirector.Current;
            _skyBefore = SkyPresetApplier.Current;
            if (_skyBefore != null)
                _skyBefore.enabled = false;
            _scene = new SceneSkySettings();
            _world = new WorldGlobals();
            _ambience = new AmbienceGlobals();
            AmbienceHold.Reset();
            AmbiencePlace.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
                if (_made[i] != null)
                    Object.DestroyImmediate(_made[i]);
            _made.Clear();
            AmbienceHold.Reset();
            AmbiencePlace.Reset();
            _world.Dispose();
            _scene.Dispose();
            if (_skyBefore != null)
                _skyBefore.enabled = true;
            if (_directorBefore != null)
            {
                _directorBefore.enabled = false;
                _directorBefore.enabled = true;
            }
            _ambience.Dispose();
        }

        [Test]
        public void AnArea_IsEnteredInside_AndLeftPastItsMargin()
        {
            AmbienceArea area = Area(Profile(), Vector3.zero);
            area.Step(new Vector3(1.2f, 0f, 0f));
            Assert.IsFalse(area.Inside, "outside the box: the margin only holds, never lets in");
            area.Step(new Vector3(0.9f, 0f, 0f));
            Assert.IsTrue(area.Inside);
            area.Step(new Vector3(1.4f, 0f, 0f));
            Assert.IsTrue(area.Inside, "within the margin");
            area.Step(new Vector3(1.6f, 0f, 0f));
            Assert.IsFalse(area.Inside);
        }

        [Test]
        public void AScaledBox_GrowsWithItsObject_AndItsMarginDoesNot()
        {
            AmbienceArea area = Area(Profile(), Vector3.zero, 3f);
            area.Step(new Vector3(2.9f, 0f, 0f));
            Assert.IsTrue(area.Inside);
            area.Step(new Vector3(3.6f, 0f, 0f));
            Assert.IsFalse(area.Inside, "the margin is metres, not scaled");
        }

        [Test]
        public void ADisabledArea_AndNoTarget_LetGo()
        {
            AmbienceArea area = Area(Profile(), Vector3.zero);
            area.Step(Vector3.zero);
            area.Step(null);
            Assert.IsFalse(area.Inside);
            area.Step(Vector3.zero);
            area.enabled = false;
            Assert.IsNull(AmbiencePlace.Top);
        }

        [Test]
        public void AProfileChangedWhileInside_IsTheOneAskedFor()
        {
            AmbienceProfile second = Profile();
            AmbienceArea area = Area(Profile(), Vector3.zero);
            area.Step(Vector3.zero);
            SerializedFields.Set(area, "profile", property => property.objectReferenceValue = second);
            area.Step(Vector3.zero);
            Assert.IsTrue(area.Inside);
            Assert.AreSame(second, AmbiencePlace.Top);
            area.Step(null);
            Assert.IsNull(AmbiencePlace.Top, "the first was let go of too");
        }

        [Test]
        public void AProfileChangedUnderALaterArea_WaitsItsTurn_AndNoneLetsGo()
        {
            AmbienceProfile changed = Profile();
            AmbienceProfile later = Profile();
            AmbienceArea under = Area(Profile(), Vector3.zero);
            AmbienceArea over = Area(later, Vector3.zero);
            under.Step(Vector3.zero);
            over.Step(Vector3.zero);
            SerializedFields.Set(under, "profile", property => property.objectReferenceValue = changed);
            under.Step(Vector3.zero);
            Assert.AreSame(later, AmbiencePlace.Top, "the last entered still wins");

            over.Step(null);
            Assert.AreSame(changed, AmbiencePlace.Top);
            SerializedFields.Set(under, "profile", property => property.objectReferenceValue = null);
            under.Step(Vector3.zero);
            Assert.IsFalse(under.Inside, "nothing to ask for");
            Assert.IsNull(AmbiencePlace.Top);
        }

        [Test]
        public void TheDirector_DriftsItsMotesWithTheWind()
        {
            using var blowing = new Blowing(this);
            AmbienceProfile profile = Asset<AmbienceProfile>();
            var material = new Material(Shader.Find(AnimeShaderIds.MoteShader));
            _made.Add(material);
            profile.SetRows(new[] { new MoteRow(material, 3, Vector3.one, 1f) }, Array.Empty<AmbienceSkyRow>());
            AmbienceDirector director = Director(profile);
            var block = new MaterialPropertyBlock();
            director.Renderers[0].GetPropertyBlock(block);
            Vector4 still = block.GetVector(AnimeShaderIds.Motes.MoteDrift);
            blowing.Move(0.1f);
            director.Tick(0.1f);
            director.Renderers[0].GetPropertyBlock(block);
            Assert.AreNotEqual(still, block.GetVector(AnimeShaderIds.Motes.MoteDrift));
        }

        [Test]
        public void OverlappingAreas_TheLastEnteredWins_AndLeavingGivesBackTheOneBefore()
        {
            AmbienceProfile first = Profile();
            AmbienceProfile second = Profile();
            AmbienceArea one = Area(first, Vector3.zero);
            AmbienceArea two = Area(second, Vector3.zero);
            one.Step(Vector3.zero);
            two.Step(Vector3.zero);
            Assert.AreSame(second, AmbiencePlace.Top);
            two.Step(null);
            Assert.AreSame(first, AmbiencePlace.Top);
        }

        [Test]
        public void TheDirector_DrawsTheAreasProfile_BuiltBeforeItIsEntered()
        {
            AmbienceProfile inside = Profile();
            AmbienceArea area = Area(inside, Vector3.zero);
            AmbienceDirector director = Director(Profile());
            Assert.AreEqual(2, director.Renderers.Count, "the base and the area's are built");
            int outside = Shown(director);
            Assert.GreaterOrEqual(outside, 0, "the base is drawn outside");
            area.Step(Vector3.zero);
            director.Tick(0f);
            Assert.AreNotEqual(outside, Shown(director), "another layer is drawn inside");
            area.Step(null);
            director.Tick(0f);
            Assert.AreEqual(outside, Shown(director));
        }

        [Test]
        public void Holds_TheLowestWins_InAnyOrder_AndReleasingTwiceIsHarmless()
        {
            Assert.AreEqual(1f, AmbienceHold.Lowest);
            AmbienceHold low = AmbienceHold.Push(0.2f);
            AmbienceHold high = AmbienceHold.Push(0.6f);
            Assert.AreEqual(0.2f, AmbienceHold.Lowest);
            low.Dispose();
            low.Dispose();
            Assert.AreEqual(0.6f, AmbienceHold.Lowest);
            high.Dispose();
            Assert.AreEqual(1f, AmbienceHold.Lowest);
        }

        [Test]
        public void TheDirector_EasesToAHold_AndBack_OverItsSeconds()
        {
            AmbienceDirector director = Director(Profile());
            AmbienceHold hold = AmbienceHold.Push(0f, 2f);
            director.Tick(1f);
            Assert.AreEqual(0.5f, director.Level, 1e-4f, "half the ease, half the way");
            Assert.AreEqual(0.5f, Ambience.x, 1e-4f, "held as one minus the share");
            director.Tick(5f);
            Assert.AreEqual(0f, director.Level, 1e-4f);
            hold.Dispose();
            director.Tick(1f);
            Assert.AreEqual(0.5f, director.Level, 1e-4f);
        }

        [Test]
        public void ASkyWithARow_UsesIt_AnotherChangesNothing()
        {
            var listed = new MadeSky();
            var other = new MadeSky();
            _made.Add(listed.Preset);
            _made.Add(other.Preset);
            AmbienceProfile profile = Profile(new AmbienceSkyRow(listed.Preset, 0.25f, 0.75f, 1f, Color.red));
            AmbienceDirector director = Director(profile);
            Sky(other.Preset);
            director.Tick(0f);
            Assert.AreEqual(Vector4.zero, Ambience);
            Assert.AreEqual(0f, Shader.GetGlobalVector(Ids.AnimeAmbienceGlow).w);
            Sky(listed.Preset);
            director.Tick(0f);
            Assert.AreEqual(0.75f, Ambience.x, 1e-4f);
            Assert.AreEqual(0.25f, Ambience.y, 1e-4f);
            Assert.Less(Vector4.Distance(Shader.GetGlobalVector(Ids.AnimeAmbienceGlow), new Vector4(1f, 0f, 0f, 1f)), 1e-4f, "the row's glow colour");
        }

        [Test]
        public void Disabled_TheDirectorClearsTheGlobals_AndItsRenderersGo()
        {
            AmbienceDirector director = Director(Profile());
            AmbienceHold.Push(0.5f);
            director.Tick(0f);
            Assert.AreNotEqual(Vector4.zero, Ambience);
            director.enabled = false;
            Assert.AreEqual(Vector4.zero, Ambience);
            Assert.IsEmpty(director.Renderers);
        }

        [Test]
        public void OnlyTheLastEnabled_Writes()
        {
            AmbienceDirector first = Director(Profile());
            AmbienceDirector second = Director(Profile());
            AmbienceHold.Push(0.5f);
            first.Tick(0f);
            Assert.AreEqual(Vector4.zero, Ambience, "the first no longer writes");
            second.Tick(0f);
            Vector4 written = Ambience;
            Assert.AreNotEqual(Vector4.zero, written);
            first.enabled = false;
            Assert.AreEqual(written, Ambience, "switching the first off leaves the second's");

            first.enabled = true;
            first.enabled = false;
            Assert.AreSame(second, AmbienceDirector.Current, "the one before takes over");
            second.Tick(0f);
            Assert.AreEqual(written, Ambience);
            Assert.IsTrue(Shown(second) >= 0, "and draws");
        }

        [Test]
        public void AFullHush_QuietensSmokeAndShafts_ButNeverRemovesThem()
        {
            AmbienceDirector director = Director(Profile());
            AmbienceHold hold = AmbienceHold.Push(0f);
            director.Tick(0f);
            Assert.AreEqual(1f, Ambience.x, 1e-4f, "no lit motes left");
            Assert.That(Ambience.z, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f), "smoke keeps some strength");
            Assert.That(Ambience.w, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f), "shafts keep some strength");
            SerializedFields.Set(director, "smokeWhenHushed", property => property.floatValue = 0.5f);
            SerializedFields.Set(director, "shaftWhenHushed", property => property.floatValue = 0.25f);
            director.Tick(0f);
            Assert.AreEqual(0.5f, Ambience.z, 1e-4f);
            Assert.AreEqual(0.75f, Ambience.w, 1e-4f);
            hold.Dispose();
            director.Tick(0f);
            Assert.AreEqual(Vector4.zero, Ambience);
        }

        [Test]
        public void AHoldThatLowersNothing_LeavesTheEaseAlone()
        {
            AmbienceDirector director = Director(Profile());
            AmbienceHold.Push(0f, 2f);
            director.Tick(0.5f);
            AmbienceHold higher = AmbienceHold.Push(0.8f);
            director.Tick(0.5f);
            Assert.AreEqual(0.5f, director.Level, 1e-4f, "still easing over two seconds, not snapped");
            higher.Dispose();
            director.Tick(0.5f);
            Assert.AreEqual(0.25f, director.Level, 1e-4f);
        }

        [Test]
        public void ASupersededDirector_LetsItsGustGo()
        {
            using var wind = new Blowing(this);
            AmbienceHold.Push(0.5f);
            AmbienceDirector first = Director(Profile());
            float one = wind.Gusts();
            Director(Profile());
            Assert.Less(wind.Gusts(), one, "both hold the gusts until the first steps");
            first.Tick(0f);
            Assert.AreEqual(one, wind.Gusts(), 1e-5f);
        }

        [Test]
        public void ASkysRow_ScalesTheGusts()
        {
            using var wind = new Blowing(this);
            var sky = new MadeSky();
            _made.Add(sky.Preset);
            AmbienceDirector director = Director(Profile(new AmbienceSkyRow(sky.Preset, 1f, 1f, 0.25f, Color.clear)));
            float whole = wind.Gusts();
            Assert.Greater(whole, 0f);
            Sky(sky.Preset);
            director.Tick(0f);
            Assert.AreEqual(whole * 0.25f, wind.Gusts(), 1e-5f);
        }

        [Test]
        public void AStep_AllocatesNothing()
        {
            AmbienceDirector director = Director(Profile());
            director.Tick(0.1f);
            Assert.That(() => director.Tick(0.1f), Allocating.AllocatingGCMemory(Is.Not));
        }

        [Test]
        public void Warnings_NameAProfileWithNothing_ARowWithNoMaterial_AndASkyTwice()
        {
            var sky = new MadeSky();
            _made.Add(sky.Preset);
            var empty = Asset<AmbienceProfile>();
            Assert.IsNotEmpty(EditorTools.AmbienceWarnings.Of(empty));
            AmbienceProfile sound = Profile(new AmbienceSkyRow(sky.Preset));
            Assert.IsEmpty(EditorTools.AmbienceWarnings.Of(sound));
            sound.SetRows(new[] { new MoteRow(null, 3, Vector3.one) }, new AmbienceSkyRow(sky.Preset), new AmbienceSkyRow(sky.Preset));
            var warnings = new List<string>(EditorTools.AmbienceWarnings.Of(sound));
            Assert.AreEqual(2, warnings.Count, string.Join("; ", warnings));
        }
    }
}
