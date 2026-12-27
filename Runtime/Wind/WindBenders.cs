using System;
using System.Collections.Generic;
using UnityEngine;
using Ids = AnimeShaders.AnimeShaderIds.WindBenders;

namespace AnimeShaders
{
    /**
     * <summary>What parts the grass: every switched-on <see cref="WindBender" /> and the timed pushes, published as two
     * global arrays of <see cref="Slots" />. The first <see cref="BodySlots" /> are bodies (the nearest to the main
     * camera when there are more; with no camera, the first registered), the other <see cref="PushSlots" /> pushes, so
     * pushes never evict a body. The <see cref="WorldWind" /> that writes the wind writes these too, so with none in
     * the scene nothing parts.</summary>
     */
    public static class WindBenders
    {
        #region Private Fields

        private static readonly List<WindBender> _bodies = new(32);
        private static readonly TimedPush[] _pushes = new TimedPush[PushSlots];
        private static readonly Vector4[] _places = new Vector4[Slots];
        private static readonly Vector4[] _strengths = new Vector4[Slots];
        private static readonly WindBender[] _nearest = new WindBender[BodySlots];
        private static readonly float[] _distances = new float[BodySlots];

        private static long _pushed;
        private static bool _published;

        #endregion

        #region Properties

        /** <summary>The slots bodies take.</summary> */
        public const int BodySlots = 12;

        /** <summary>The slots pushes take.</summary> */
        public const int PushSlots = 4;

        /** <summary>The length of each published array.</summary> */
        public const int Slots = BodySlots + PushSlots;

        #endregion

        #region Public API

        /**
         * <summary>Parts the grass within <paramref name="radius" /> metres of <paramref name="position" /> for
         * <paramref name="seconds" /> of the wind's unscaled time, fading from <paramref name="strength" /> (1 lays a
         * blade over, and more does no more) to nothing. With every push slot taken, the oldest is replaced. A radius,
         * strength or time of 0 or less does nothing.</summary>
         * <param name="rise">The first of those seconds, over which it eases in; 0 starts it at its full strength.</param>
         */
        public static void Push(Vector3 position, float radius, float strength, float seconds, float rise = 0f)
        {
            if (radius <= 0f || strength <= 0f || seconds <= 0f)
                return;
            _pushes[FreeOrOldest()] = new TimedPush(position, radius, strength, seconds, rise, ++_pushed);
        }

        #endregion

        #region Helpers

        internal static void Add(WindBender bender)
        {
            if (!_bodies.Contains(bender))
                _bodies.Add(bender);
        }

        internal static void Remove(WindBender bender)
        {
            _bodies.Remove(bender);
        }

        /** <summary>Ages the pushes by <paramref name="seconds" /> and publishes the slots, if anything is registered or was last time.</summary> */
        internal static void Write(float seconds)
        {
            int pushes = AgePushes(seconds);
            if (_bodies.Count == 0 && pushes == 0 && !_published)
                return;
            Array.Clear(_places, 0, Slots);
            Array.Clear(_strengths, 0, Slots);
            int bodies = WriteBodies();
            WritePushes();
            Publish(bodies, pushes);
            _published = bodies > 0 || pushes > 0;
        }

        /** <summary>Publishes empty slots, if the last publish held anything.</summary> */
        internal static void Unpublish()
        {
            if (!_published)
                return;
            Array.Clear(_places, 0, Slots);
            Array.Clear(_strengths, 0, Slots);
            Publish(0, 0);
            _published = false;
        }

        /** <summary>Forgets every push, so none made with no wind to age it plays late.</summary> */
        internal static void DropPushes()
        {
            Array.Clear(_pushes, 0, PushSlots);
        }

        /** <summary>Drops every push and empties the published slots. Bodies stay: they leave as they are switched off.</summary> */
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Reset()
        {
            DropPushes();
            Unpublish();
        }

        private static int FreeOrOldest()
        {
            int oldest = 0;
            for (int i = 0; i < PushSlots; i++)
            {
                if (_pushes[i].Left <= 0f)
                    return i;
                if (_pushes[i].Order < _pushes[oldest].Order)
                    oldest = i;
            }
            return oldest;
        }

        /** <summary>Ages every push; returns how many push slots are in use, counting up to the last live one.</summary> */
        private static int AgePushes(float seconds)
        {
            int used = 0;
            for (int i = 0; i < PushSlots; i++)
            {
                if (_pushes[i].Left <= 0f)
                    continue;
                _pushes[i].Left -= seconds;
                if (_pushes[i].Left > 0f)
                    used = i + 1;
            }
            return used;
        }

        private static int WriteBodies()
        {
            int count = PickNearest();
            for (int i = 0; i < count; i++)
            {
                Vector3 centre = _nearest[i].Centre;
                _places[i] = new Vector4(centre.x, centre.y, centre.z, _nearest[i].Radius);
                _strengths[i] = new Vector4(1f, 0f, 0f, 0f);
            }
            Array.Clear(_nearest, 0, BodySlots);
            return count;
        }

        /** <summary>Fills the nearest-body list, nearest first (registration order with no main camera); returns its length.</summary> */
        private static int PickNearest()
        {
            Camera camera = Camera.main;
            bool seen = camera != null;
            Vector3 eye = seen ? camera.transform.position : Vector3.zero;
            int count = 0;
            for (int i = 0; i < _bodies.Count; i++)
            {
                WindBender body = _bodies[i];
                if (!body.Parts)
                    continue;
                float distance = seen ? (body.Centre - eye).sqrMagnitude : 0f;
                count = Insert(body, distance, count);
            }
            return count;
        }

        private static int Insert(WindBender body, float distance, int count)
        {
            int at = count;
            while (at > 0 && distance < _distances[at - 1])
                at--;
            if (at >= BodySlots)
                return count;
            for (int i = Mathf.Min(count, BodySlots - 1); i > at; i--)
            {
                _nearest[i] = _nearest[i - 1];
                _distances[i] = _distances[i - 1];
            }
            _nearest[at] = body;
            _distances[at] = distance;
            return Mathf.Min(count + 1, BodySlots);
        }

        private static void WritePushes()
        {
            for (int i = 0; i < PushSlots; i++)
            {
                TimedPush push = _pushes[i];
                if (push.Left <= 0f)
                    continue;
                _places[BodySlots + i] = new Vector4(push.Position.x, push.Position.y, push.Position.z, push.Radius);
                _strengths[BodySlots + i] = new Vector4(push.Now, push.Age, 0f, 0f);
            }
        }

        private static void Publish(int bodies, int pushes)
        {
            Shader.SetGlobalVectorArray(Ids.AnimeBenders, _places);
            Shader.SetGlobalVectorArray(Ids.AnimeBenderStrengths, _strengths);
            Shader.SetGlobalVector(Ids.AnimeBenderUse, new Vector4(bodies, pushes, 0f, 0f));
        }

        private struct TimedPush
        {
            public readonly Vector3 Position;
            public readonly float Radius;
            public readonly float Strength;
            public readonly float Seconds;
            public readonly float Rise;
            public readonly long Order;
            public float Left;

            /** <summary>Seconds since it was made.</summary> */
            public readonly float Age => Seconds - Left;

            /** <summary>Its strength now: eased in over its rise, fading over its whole time.</summary> */
            public readonly float Now => Strength * (Left / Seconds) * (Age < Rise ? Mathf.SmoothStep(0f, 1f, Age / Rise) : 1f);

            public TimedPush(Vector3 position, float radius, float strength, float seconds, float rise, long order)
            {
                Position = position;
                Radius = radius;
                Strength = strength;
                Seconds = seconds;
                Rise = rise;
                Order = order;
                Left = seconds;
            }
        }

        #endregion
    }
}
