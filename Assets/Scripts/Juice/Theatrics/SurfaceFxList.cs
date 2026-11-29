using System.Collections.Generic;
using RuralRumble.Core;
using UnityEngine;

namespace RuralRumble.Juice
{
    /// <summary>One D-050 surface particle (droplet, dust puff, grass blade or ripple). Plain data, simulated by <see cref="SurfaceFxList"/>.</summary>
    public struct SurfaceFx
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Gravity;
        public float Drag;
        /// <summary>Ends when it comes back down to <see cref="GroundY"/>.</summary>
        public bool Lands;
        public float GroundY;
        public float Age;
        public float Lifetime;
        /// <summary>World width (droplet / puff side, blade length, ripple width) at birth and at the end of its life.</summary>
        public float StartSize;
        public float EndSize;
        /// <summary>Height / width (ripples are flat ellipses; 1 for the others).</summary>
        public float Aspect;
        public Color32 Color;
        public float FadeFrom;
        public SurfaceFxShape Shape;
        public float Spin;
        public float SpinPhase;
        /// <summary>Drawn in the "behind the props" batches (its wrestler is beside / behind the truck or pool).</summary>
        public bool Behind;
        public WrestlerId Owner;
        /// <summary>From a footstep (counts toward the per-wrestler step cap) rather than a landing.</summary>
        public bool FromStep;

        public float Life01 => Lifetime > 0f ? Mathf.Clamp01(Age / Lifetime) : 1f;
        public float Size => Mathf.Lerp(StartSize, EndSize, Life01);

        public float Alpha01
        {
            get
            {
                float t = Life01;
                if (t <= FadeFrom || FadeFrom >= 1f)
                    return 1f;
                return Mathf.Clamp01(1f - (t - FadeFrom) / (1f - FadeFrom));
            }
        }
    }

    /// <summary>Pure simulation of a capped list of <see cref="SurfaceFx"/>: gravity, drag, ending on the ground line, expiry. When full, the oldest goes.</summary>
    public sealed class SurfaceFxList
    {
        private readonly List<SurfaceFx> items;
        private readonly int capacity;

        public SurfaceFxList(int capacity)
        {
            this.capacity = Mathf.Max(1, capacity);
            items = new List<SurfaceFx>(this.capacity);
        }

        public int Count => items.Count;
        public int Capacity => capacity;
        public SurfaceFx this[int i] => items[i];

        public void Add(SurfaceFx p)
        {
            if (items.Count >= capacity)
                items.RemoveAt(0);
            items.Add(p);
        }

        public void Clear() => items.Clear();

        /// <summary>Live step particles of one wrestler (for the per-wrestler step cap).</summary>
        public int CountSteps(WrestlerId owner)
        {
            int n = 0;
            foreach (SurfaceFx p in items)
            {
                if (p.FromStep && p.Owner == owner)
                    n++;
            }
            return n;
        }

        public void Step(float dt)
        {
            if (dt <= 0f)
                return;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                SurfaceFx p = items[i];
                p.Age += dt;
                p.Velocity.y -= p.Gravity * dt;
                if (p.Drag > 0f)
                    p.Velocity *= Mathf.Max(0f, 1f - p.Drag * dt);
                p.Position += p.Velocity * dt;
                if ((p.Lands && p.Velocity.y < 0f && p.Position.y <= p.GroundY) || p.Age >= p.Lifetime)
                {
                    items.RemoveAt(i);
                    continue;
                }
                items[i] = p;
            }
        }
    }
}
