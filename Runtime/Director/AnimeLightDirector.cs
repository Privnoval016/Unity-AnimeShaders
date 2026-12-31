using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Director = AnimeShaders.AnimeShaderIds.Director;

namespace AnimeShaders
{
    /**
     * <summary>The lights in play, stacked: each group of each channel (characters, world) takes its values from the
     * highest pushed light that sets it (a later <see cref="LightLevel" /> over an earlier; at one level the later push),
     * and the shaders' director globals are written from that whenever the stack or a pushed set changes, never per
     * frame, except while the sky eases toward a change over its Rolls Over (<see cref="SkyEase" />) or a light removed
     * takes its time to go (<see cref="LightToken.LeavesOver" />). Nothing pushed,
     * every global is zero (no change). Cleared, globals zeroed, as scripts reload and as play starts.</summary>
     */
    public static class AnimeLightDirector
    {
        #region Private Fields

        private static readonly List<LightToken> Layers = new();
        private static readonly int[] Globals =
        {
            Director.LightDirection, Director.LightColor, Director.ShadowColor, Director.Ambient, Director.Scalars,
            Director.WorldLightColor, Director.WorldShadowColor, Director.WorldAmbient, Director.WorldScalars, Director.SkyTint,
        };
        private const int DirectionAt = 0;
        private const int AmbientAt = 3;
        private const int WorldAmbientAt = 7;
        private const int StrengthsAt = 8;
        private const int TintAt = 9;
        private static readonly Vector4[] Look = new Vector4[Globals.Length];
        private static readonly Vector4[] LookBefore = new Vector4[Globals.Length];
        private static readonly Vector4[] LookLeft = new Vector4[Globals.Length];
        private static readonly EaseRun Leaving = new(WriteEased);
        private static int _suspended;
        private static float _skySeconds;
        private static bool _snapPending;

        #endregion

        #region Properties

        /** <summary>How many times the globals have been written: a write happens only on a change.</summary> */
        internal static int Writes { get; private set; }

        /** <summary>The lights pushed, lowest first.</summary> */
        public static IReadOnlyList<LightToken> Pushed => Layers;

        /** <summary>The clock a change of sky rolls over on, in seconds that never go back: real time unless a game gives its own (one that keeps step with a recording).</summary> */
        public static Func<double> SkyClock
        {
            get => SkyEase.Clock;
            set => SkyEase.Clock = value ?? SkyEase.RealTime;
        }

        #endregion

        #region Public API

        /** <summary>Pushes <paramref name="set" /> at <paramref name="level" />; dispose the token to remove it, eased out over <paramref name="leavesOver" /> seconds. Another change of light meanwhile takes over at once.</summary> */
        public static LightToken Push(LightSet set, LightLevel level, float leavesOver = 0f)
        {
            var token = new LightToken(set, level, leavesOver);
            int at = Layers.Count;
            while (at > 0 && Layers[at - 1].Level > level)
                at--;
            Layers.Insert(at, token);
            Write();
            return token;
        }

        /** <summary>Rewrites the globals if <paramref name="set" /> is pushed (its values were edited).</summary> */
        public static void Changed(LightSet set)
        {
            foreach (LightToken token in Layers)
            {
                if (token.Set != set)
                    continue;
                Write();
                return;
            }
        }

        /**
         * <summary>Renders under no director light until disposed (an offscreen capture, a camera keeping its own light);
         * nested scopes stack, and the last to go puts the lights back.</summary>
         */
        public static IDisposable Suspend()
        {
            BeginSuspend();
            return new Suspension();
        }

        /** <summary>As <see cref="Suspend" />, without a scope: each call is paired with <see cref="EndSuspend" />.</summary> */
        public static void BeginSuspend()
        {
            _suspended++;
            WriteNeutral();
        }

        /** <summary>Ends one <see cref="BeginSuspend" />; the last puts the lights back.</summary> */
        public static void EndSuspend()
        {
            if (_suspended == 0)
                return;
            _suspended--;
            if (_suspended == 0)
                Write();
        }

        /**
         * <summary>Sets the pushed lights aside and starts with none until disposed (a test, a tool lighting its own
         * renders), then puts back those not removed meanwhile; what was pushed inside is dropped. Suspensions carry on
         * through it as they were.</summary>
         */
        public static IDisposable Isolate()
        {
            var isolation = new Isolation(new List<LightToken>(Layers));
            Layers.Clear();
            Write(snap: true);
            return isolation;
        }

        /** <summary>Removes every light (their tokens read as released), ends every suspension and zeroes the globals.</summary> */
        public static void Clear()
        {
            foreach (LightToken token in Layers)
                token.Drop();
            Layers.Clear();
            _suspended = 0;
            _snapPending = false;
            SkyEase.Snap(SkyValues.Rest);
            _skySeconds = 0f;
            Array.Clear(Look, 0, Look.Length);
            Leaving.End();
            WriteNeutral();
        }

        #endregion

        #region Helpers

        internal static void Release(LightToken token)
        {
            if (!Layers.Remove(token))
                return;
            if (token.LeavesOver > 0f && _suspended == 0)
            {
                for (int i = 0; i < Look.Length; i++)
                    LookLeft[i] = LookNow(i);
            }
            Write(leavesOver: token.LeavesOver);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            SkyEase.Moved -= WriteEased;
            SkyEase.Moved += WriteEased;
            Clear();
        }

#if UNITY_EDITOR
        [InitializeOnLoadMethod]
        private static void ResetOnReload()
        {
            SkyEase.Moved -= WriteEased;
            SkyEase.Moved += WriteEased;
            Clear();
        }
#endif

        /** <summary>The group from <paramref name="candidate" /> if it sets its values, else the one already chosen.</summary> */
        private static T Pick<T>(T chosen, T candidate) where T : LightGroup
        {
            return candidate.Overrides ? candidate : chosen;
        }

        /** <summary>Works out every group from the lights pushed and writes it: at once, or, from a light let go, over <paramref name="leavesOver" /> seconds. A leave under way carries on through a write that changes nothing.</summary> */
        private static void Write(bool snap = false, float leavesOver = 0f)
        {
            if (_suspended > 0)
            {
                _snapPending |= snap;
                return;
            }
            snap |= _snapPending;
            _snapPending = false;
            LightDirectionGroup direction = null;
            LightColours colours = null, worldColours = null;
            LightAmbient ambient = null, worldAmbient = null;
            LightStrengths strengths = null;
            LightShadowStrength worldShadow = null;
            LightSky sky = null;
            LightSky tinted = null;
            foreach (LightToken token in Layers)
            {
                if (token.Set == null)
                    continue;
                CharacterLight characters = token.Set.Characters;
                WorldLight world = token.Set.World;
                direction = Pick(direction, characters.Direction);
                colours = Pick(colours, characters.Colours);
                ambient = Pick(ambient, characters.Ambient);
                strengths = Pick(strengths, characters.Strengths);
                worldColours = Pick(worldColours, world.Colours);
                worldAmbient = Pick(worldAmbient, world.Ambient);
                worldShadow = Pick(worldShadow, world.Shadow);
                sky = Pick(sky, world.Sky);
                tinted = world.Sky.Overrides && world.Sky.Tint.a > 0f ? world.Sky : tinted;
            }

            Array.Copy(Look, LookBefore, Look.Length);
            Look[DirectionAt] = direction == null ? Vector4.zero : (Vector4)direction.TowardLight + new Vector4(0f, 0f, 0f, direction.Weight);
            Look[1] = LessOne(colours?.Light);
            Look[2] = LessOne(colours?.Shadow);
            Look[AmbientAt] = Ambient(ambient);
            Look[4] = strengths == null ? Vector4.zero : new Vector4(strengths.CastShadow - 1f, strengths.Rim - 1f, strengths.Line - 1f, 0f);
            Look[5] = LessOne(worldColours?.Light);
            Look[6] = LessOne(worldColours?.Shadow);
            Look[WorldAmbientAt] = Ambient(worldAmbient);
            Look[StrengthsAt] = new Vector4(worldShadow == null ? 0f : worldShadow.CastShadow - 1f, 0f, 0f, 0f);
            if (leavesOver > 0f)
                Leaving.Begin(leavesOver);
            else if (snap || LookChanged())
                Leaving.End();
            EaseSky(sky, tinted, snap, leavesOver);
            SetGlobals();
        }

        private static bool LookChanged()
        {
            for (int i = 0; i < Look.Length; i++)
            {
                if (Look[i] != LookBefore[i])
                    return true;
            }
            return false;
        }

        /** <summary>One of the look's values as it stands: on its way out while a light leaves.</summary> */
        private static Vector4 LookNow(int index)
        {
            if (!Leaving.Running)
                return Look[index];
            return index is DirectionAt or AmbientAt or WorldAmbientAt
                ? BetweenWeighted(LookLeft[index], Look[index], Leaving.Share)
                : Vector4.Lerp(LookLeft[index], Look[index], Leaving.Share);
        }

        /** <summary>Between two values that hold their weight in w: each counts by its weight, so one that goes to no weight keeps its colour as it goes.</summary> */
        private static Vector4 BetweenWeighted(Vector4 from, Vector4 to, float share)
        {
            float weight = Mathf.Lerp(from.w, to.w, share);
            if (weight <= 0f)
                return Vector4.zero;
            Vector4 value = (from * (from.w * (1f - share)) + to * (to.w * share)) / weight;
            value.w = weight;
            return value;
        }

        /** <summary>Eases the sky toward what <paramref name="sky" /> and <paramref name="tinted" /> set, over the longest of this change's Rolls Over, the last's and <paramref name="leavesOver" />.</summary> */
        private static void EaseSky(LightSky sky, LightSky tinted, bool snap, float leavesOver)
        {
            var target = new SkyValues(sky?.Brightness ?? 1f, sky?.Cover ?? 0f, tinted == null ? Color.white : Color.white * tinted.Tint.linear);
            float seconds = Mathf.Max(leavesOver, _skySeconds, sky?.RollsOver ?? 0f, tinted?.RollsOver ?? 0f);
            _skySeconds = Mathf.Max(sky?.RollsOver ?? 0f, tinted?.RollsOver ?? 0f);
            if (snap)
                SkyEase.Snap(target);
            else
                SkyEase.Toward(target, seconds);
        }

        /** <summary>Moves what is easing on to the clock's time.</summary> */
        internal static void Tick()
        {
            SkyEase.Tick();
            Leaving.Tick();
        }

        /** <summary>Rewrites the globals as the sky or a light leaving eases.</summary> */
        private static void WriteEased()
        {
            if (_suspended == 0)
                SetGlobals();
        }

        private static void WriteNeutral()
        {
            foreach (int id in Globals)
                Shader.SetGlobalVector(id, Vector4.zero);
            Writes++;
        }

        /** <summary>Writes the look and the sky as they stand to <see cref="Globals" />, in the same order.</summary> */
        private static void SetGlobals()
        {
            SkyValues sky = SkyEase.Now;
            for (int i = 0; i < TintAt; i++)
            {
                Vector4 value = LookNow(i);
                if (i == StrengthsAt)
                    value = new Vector4(value.x, sky.Brightness - 1f, sky.Cover, 0f);
                Shader.SetGlobalVector(Globals[i], value);
            }
            Shader.SetGlobalVector(Globals[TintAt], new Vector4(sky.Tint.r - 1f, sky.Tint.g - 1f, sky.Tint.b - 1f, 0f));
            Writes++;
        }

        /** <summary>A multiplier colour in the shaders' encoding: linear, less one (white is zero, no change).</summary> */
        private static Vector4 LessOne(Color? colour)
        {
            if (colour == null)
                return Vector4.zero;
            Color linear = colour.Value.linear;
            return new Vector4(linear.r - 1f, linear.g - 1f, linear.b - 1f, 0f);
        }

        private static Vector4 Ambient(LightAmbient ambient)
        {
            if (ambient == null)
                return Vector4.zero;
            Color linear = ambient.Colour.linear;
            return new Vector4(linear.r, linear.g, linear.b, ambient.Weight);
        }

        private sealed class Isolation : IDisposable
        {
            private readonly List<LightToken> _aside;
            private bool _done;

            public Isolation(List<LightToken> aside)
            {
                _aside = aside;
            }

            public void Dispose()
            {
                if (_done)
                    return;
                _done = true;
                foreach (LightToken token in Layers)
                    token.Drop();
                Layers.Clear();
                foreach (LightToken token in _aside)
                {
                    if (!token.Released)
                        Layers.Add(token);
                }
                Write(snap: true);
            }
        }

        private sealed class Suspension : IDisposable
        {
            private bool _done;

            public void Dispose()
            {
                if (_done)
                    return;
                _done = true;
                EndSuspend();
            }
        }

        #endregion
    }
}
