using System;
using RuralRumble.Core;
using UnityEngine;

namespace RuralRumble.Juice
{
    /// <summary>What a wrestler is doing when surface particles come off the ground (D-050).</summary>
    public enum SurfaceAction { Walk = 0, Run = 1, Landing = 2 }

    /// <summary>How a surface particle is drawn: water droplet (square), dust puff, grass blade (1 px streak that tumbles), flat water ripple.</summary>
    public enum SurfaceFxShape { Droplet = 0, Puff = 1, Blade = 2, Ring = 3 }

    /// <summary>
    /// One surface Ã— action effect (D-050). Every value is a Starting point for the designer to tune in the Inspector of
    /// <see cref="SurfaceParticles"/> (on the CombatTheatrics prefab). Presentation only.
    /// </summary>
    [Serializable]
    public sealed class SurfaceFxProfile
    {
        [Tooltip("Flying particles per foot contact (steps), or per full landing spread along the body (landings). 0 = none. Starting point.")]
        [Range(0, 150)] public int count;
        [Tooltip("Smallest particle in art pixels: droplet / puff side, or blade length (blades are 1 px wide). Starting point.")]
        [Range(1, 40)] public int minPixels = 2;
        [Tooltip("Largest particle in art pixels. Starting point.")]
        [Range(1, 40)] public int maxPixels = 3;
        [Tooltip("Size at the end of its life as a multiple of its start (dust puffs grow; droplets and blades stay 1). Starting point.")]
        [Range(0.25f, 4f)] public float endScale = 1f;
        [Tooltip("Top launch speed, world units per second; each particle gets 40-100% of it. Starting point.")]
        [Range(0f, 15f)] public float speed;
        [Tooltip("Lowest launch angle above the horizontal, degrees. Starting point.")]
        [Range(-30f, 90f)] public float minAngle;
        [Tooltip("Highest launch angle above the horizontal, degrees. Starting point.")]
        [Range(0f, 90f)] public float maxAngle = 80f;
        [Tooltip("Share of the particles thrown backwards, opposite the way the wrestler faces (0.5 = evenly both ways; running about 0.85 kicks them back behind the runner). Starting point.")]
        [Range(0f, 1f)] public float kickBack = 0.5f;
        [Tooltip("Gravity, world units per second squared (0 = floats, like dust). Particles with gravity end when they come back down to the ground. Starting point.")]
        [Range(0f, 80f)] public float gravity;
        [Tooltip("Fraction of the speed lost per second (air drag; blades flutter with more). Starting point.")]
        [Range(0f, 10f)] public float drag;
        [Tooltip("Seconds a particle lives at most (combat time); each gets 75-115% of it. Starting point.")]
        [Range(0.05f, 3f)] public float lifetime = 0.5f;
        [Tooltip("Fraction of its life after which a particle fades out (1 = never fades). Starting point.")]
        [Range(0f, 1f)] public float fadeFrom = 0.6f;
        [Tooltip("Steps: half-width of the spawn area around the planted foot, world units (landings use the body's length instead). Starting point.")]
        [Range(0f, 1f)] public float spawnSpread = 0.12f;
        [Tooltip("Highest spawn point above the ground line, world units. Starting point.")]
        [Range(0f, 1f)] public float spawnHeight = 0.03f;
        [Tooltip("Particle colour range: each particle picks a random mix of A and B. Starting point.")]
        public Color colorA = Color.white;
        [Tooltip("Particle colour range: each particle picks a random mix of A and B. Starting point.")]
        public Color colorB = Color.white;
        [Tooltip("Grass blades: orientation flips per second while tumbling (vertical, diagonal, flat, other diagonal). 0 = no tumble. Starting point.")]
        [Range(0f, 40f)] public float spin;
        [Tooltip("Water: flat ripples on the ground (per step, or per full landing spread along the body). 0 = none. Starting point.")]
        [Range(0, 8)] public int rings;
        [Tooltip("Ripple width at birth, art pixels. Starting point.")]
        [Range(2, 64)] public int ringStartPixels = 8;
        [Tooltip("Ripple width at the end of its life, art pixels; shrunk so it stays on the water. Starting point.")]
        [Range(2, 120)] public int ringEndPixels = 18;
        [Tooltip("Seconds a ripple lives (combat time). Starting point.")]
        [Range(0.05f, 2f)] public float ringLifetime = 0.35f;
        [Tooltip("Ripple colour (alpha = strength). Starting point.")]
        public Color ringColor = new Color(0.86f, 0.93f, 1f, 0.55f);
    }

    /// <summary>
    /// The D-050 surface Ã— action table. Dirt landings are not here: they are the D-046 landing dust of
    /// <see cref="CombatTheatrics"/> (its Dust fields), spread along the body.
    /// </summary>
    [Serializable]
    public sealed class SurfaceFxTable
    {
        [Tooltip("Water, walking: a full splash at the foot (designer: the walk splash looks like the first run splash), thrown evenly both ways, with a ripple.")]
        public SurfaceFxProfile waterWalk = Water(16, 3, 5, 4.4f, 40f, 82f, 0.5f, 0.6f, 0.22f, 1, 12, 30, 0.5f);
        [Tooltip("Water, running: a bigger splash than walking, kicked back behind the runner, two wide ripples.")]
        public SurfaceFxProfile waterRun = Water(30, 4, 7, 5.5f, 35f, 80f, 0.85f, 0.7f, 0.3f, 2, 16, 44, 0.6f);
        [Tooltip("Water, thrown or falling in: big splash all along the body plus wide ripples.")]
        public SurfaceFxProfile waterLanding = Water(90, 3, 6, 6.5f, 45f, 88f, 0.5f, 1f, 0.2f, 5, 18, 64, 0.8f);

        [Tooltip("Dirt, walking: a couple of low dust puffs at the foot (same look as the D-046 dust, smaller and fainter).")]
        public SurfaceFxProfile dirtWalk = Dust(2, 5, 8, 1.8f, 0.9f, 0.5f, 0.4f, 0.12f, 0.45f);
        [Tooltip("Dirt, running: more, bigger dust puffs kicked back behind the runner.")]
        public SurfaceFxProfile dirtRun = Dust(4, 6, 10, 2f, 2f, 0.85f, 0.5f, 0.2f, 0.55f);

        [Tooltip("Grass, walking: a few short blades flicking up and tumbling down.")]
        public SurfaceFxProfile grassWalk = Grass(5, 3, 4, 2.4f, 55f, 85f, 0.5f, 0.55f, 0.15f, 10f);
        [Tooltip("Grass, running: more blades, faster, kicked back behind the runner.")]
        public SurfaceFxProfile grassRun = Grass(12, 3, 5, 3.6f, 40f, 80f, 0.85f, 0.65f, 0.22f, 14f);
        [Tooltip("Grass, thrown or falling onto it: a burst of blades all along the body.")]
        public SurfaceFxProfile grassLanding = Grass(80, 3, 5, 5f, 40f, 88f, 0.5f, 1.1f, 0.2f, 12f);

        /// <summary>The profile for a surface and action; null for a Dirt landing (CombatTheatrics' D-046 dust). Unknown surfaces = Dirt.</summary>
        public SurfaceFxProfile Get(SurfaceType surface, SurfaceAction action)
        {
            switch (surface)
            {
                case SurfaceType.Puddle:
                    return action == SurfaceAction.Walk ? waterWalk : action == SurfaceAction.Run ? waterRun : waterLanding;
                case SurfaceType.Grass:
                    return action == SurfaceAction.Walk ? grassWalk : action == SurfaceAction.Run ? grassRun : grassLanding;
                default:
                    return action == SurfaceAction.Walk ? dirtWalk : action == SurfaceAction.Run ? dirtRun : null;
            }
        }

        // Pale blue-white water with warm highlights. Drawn unlit (see SurfaceParticles.unlitMaterial), so these are the
        // final on-screen colours: the warm global light would otherwise turn pale blue into the grey-green the designer
        // already rejected for the haze (D-048).
        private static readonly Color WaterA = new Color(0.78f, 0.88f, 0.95f, 0.85f);
        private static readonly Color WaterB = new Color(0.98f, 0.92f, 0.76f, 0.9f);
        // D-046 dust colour (lit), a shade apart for variety.
        private static readonly Color DustA = new Color(0.8f, 0.68f, 0.52f, 1f);
        private static readonly Color DustB = new Color(0.72f, 0.6f, 0.45f, 1f);
        // Green to yellow-green blades. Drawn unlit like the water: lit, the orange golden-hour light turned 1 px green
        // streaks olive-brown and they vanished against the yard's orange grass. Kept under the bloom threshold (0.95).
        private static readonly Color GrassA = new Color(0.5f, 0.72f, 0.2f, 1f);
        private static readonly Color GrassB = new Color(0.76f, 0.84f, 0.3f, 1f);

        private static SurfaceFxProfile Water(int count, int minPx, int maxPx, float speed, float minAngle, float maxAngle,
            float kickBack, float lifetime, float spread, int rings, int ringStart, int ringEnd, float ringLife) =>
            new SurfaceFxProfile
            {
                count = count, minPixels = minPx, maxPixels = maxPx, endScale = 1f, speed = speed, minAngle = minAngle,
                maxAngle = maxAngle, kickBack = kickBack, gravity = 22f, drag = 0.5f, lifetime = lifetime, fadeFrom = 0.7f,
                spawnSpread = spread, spawnHeight = 0.03f, colorA = WaterA, colorB = WaterB, spin = 0f, rings = rings,
                ringStartPixels = ringStart, ringEndPixels = ringEnd, ringLifetime = ringLife,
                ringColor = new Color(0.9f, 0.95f, 1f, 0.7f),
            };

        private static SurfaceFxProfile Dust(int count, int minPx, int maxPx, float endScale, float speed, float kickBack,
            float lifetime, float spread, float alpha) =>
            new SurfaceFxProfile
            {
                count = count, minPixels = minPx, maxPixels = maxPx, endScale = endScale, speed = speed, minAngle = 5f,
                maxAngle = 38f, kickBack = kickBack, gravity = 0f, drag = 3.5f, lifetime = lifetime, fadeFrom = 0.3f,
                spawnSpread = spread, spawnHeight = 0.05f, colorA = WithAlpha(DustA, alpha), colorB = WithAlpha(DustB, alpha),
                spin = 0f, rings = 0,
            };

        private static SurfaceFxProfile Grass(int count, int minPx, int maxPx, float speed, float minAngle, float maxAngle,
            float kickBack, float lifetime, float spread, float spin) =>
            new SurfaceFxProfile
            {
                count = count, minPixels = minPx, maxPixels = maxPx, endScale = 1f, speed = speed, minAngle = minAngle,
                maxAngle = maxAngle, kickBack = kickBack, gravity = 14f, drag = 2.5f, lifetime = lifetime, fadeFrom = 0.65f,
                spawnSpread = spread, spawnHeight = 0.03f, colorA = GrassA, colorB = GrassB, spin = spin, rings = 0,
            };

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }

    /// <summary>Pure D-050 decisions: which shape and profile, launch, budget, landing spread, staying on the surface.</summary>
    public static class SurfaceFxRules
    {
        public static SurfaceFxShape ShapeFor(SurfaceType surface)
        {
            switch (surface)
            {
                case SurfaceType.Puddle: return SurfaceFxShape.Droplet;
                case SurfaceType.Grass: return SurfaceFxShape.Blade;
                default: return SurfaceFxShape.Puff;
            }
        }

        public static SurfaceAction ActionFor(Gait gait) => gait == Gait.Run ? SurfaceAction.Run : SurfaceAction.Walk;

        /// <summary>
        /// Ground bursts from CombatTheatrics (landing dust and every other D-046 ground dust): Dirt keeps the D-046 dust;
        /// Puddle and Grass get that surface's Landing profile instead, so dust never sits on water or grass.
        /// </summary>
        public static bool UsesTheatricsDust(SurfaceType surface) => surface != SurfaceType.Puddle && surface != SurfaceType.Grass;

        /// <summary>How many of <paramref name="requested"/> new particles fit under a cap with <paramref name="live"/> already alive.</summary>
        public static int Allowed(int live, int requested, int cap) => Mathf.Clamp(cap - Mathf.Max(0, live), 0, Mathf.Max(0, requested));

        /// <summary>A count scaled by a strength (rounded; never negative).</summary>
        public static int Scaled(int count, float strength) => Mathf.Max(0, Mathf.RoundToInt(count * Mathf.Max(0f, strength)));

        /// <summary>Part <paramref name="index"/> of <paramref name="parts"/> equal parts of [minX, maxX]: its centre and half-width.</summary>
        public static void Segment(float minX, float maxX, int parts, int index, out float centre, out float half)
        {
            parts = Mathf.Max(1, parts);
            float w = (maxX - minX) / parts;
            centre = minX + w * (index + 0.5f);
            half = Mathf.Abs(w) * 0.5f;
        }

        /// <summary>Splits <paramref name="total"/> into <paramref name="parts"/> whole shares (the first ones get the remainder); they sum to total.</summary>
        public static int Share(int total, int parts, int index)
        {
            parts = Mathf.Max(1, parts);
            total = Mathf.Max(0, total);
            return total / parts + (index < total % parts ? 1 : 0);
        }

        /// <summary>Half the length of a lying body from its sprite's half-width: <paramref name="fraction"/> of it, at most <paramref name="maxHalf"/>.</summary>
        public static float BodyHalfSpan(float spriteHalfWidth, float fraction, float maxHalf) =>
            Mathf.Clamp(Mathf.Abs(spriteHalfWidth) * Mathf.Clamp01(fraction), 0f, Mathf.Max(0f, maxHalf));

        /// <summary>
        /// Launch velocity: speed 40-100% of the profile's, angle between its min and max above the horizontal, thrown
        /// toward <paramref name="kickDir"/> (the back, opposite the facing) with chance kickBack, otherwise the other way.
        /// <paramref name="speed01"/>, <paramref name="angle01"/>, <paramref name="back01"/> are random 0..1.
        /// </summary>
        public static Vector2 Launch(SurfaceFxProfile p, int kickDir, float speed01, float angle01, float back01)
        {
            int dir = kickDir < 0 ? -1 : 1;
            if (back01 >= p.kickBack)
                dir = -dir;
            float a = Mathf.Lerp(p.minAngle, p.maxAngle, Mathf.Clamp01(angle01)) * Mathf.Deg2Rad;
            float s = p.speed * Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(speed01));
            return new Vector2(dir * Mathf.Cos(a) * s, Mathf.Sin(a) * s);
        }

        /// <summary>A spawn point stays on the surface under the foot: off it, the particle starts at the foot instead.</summary>
        public static Vector2 KeepOnSurface(Vector2 candidate, Vector2 foot, bool candidateOnSurface) => candidateOnSurface ? candidate : foot;

        /// <summary>
        /// The widest half-width from <paramref name="maxHalf"/> down to <paramref name="minHalf"/> (in <paramref name="step"/>s)
        /// for which <paramref name="fits"/> holds; <paramref name="minHalf"/> when none does. Keeps a ripple on its puddle.
        /// </summary>
        public static float FitHalfWidth(float maxHalf, float minHalf, float step, Func<float, bool> fits)
        {
            step = Mathf.Max(1e-4f, step);
            for (float h = maxHalf; h > minHalf; h -= step)
            {
                if (fits(h))
                    return h;
            }
            return Mathf.Min(minHalf, maxHalf);
        }

        /// <summary>Blade orientation while it tumbles: 0 vertical, 1 rising diagonal, 2 flat, 3 falling diagonal.</summary>
        public static int BladeOrientation(float age, float spin, float phase)
        {
            int o = Mathf.FloorToInt(Mathf.Max(0f, age) * Mathf.Max(0f, spin) + Mathf.Max(0f, phase));
            return ((o % 4) + 4) % 4;
        }
    }
}
