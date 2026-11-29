using System;
using RuralRumble.Combat;
using RuralRumble.Core;
using RuralRumble.Match;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RuralRumble.Juice
{
    /// <summary>What one D-050 emission made (for tests and verification).</summary>
    public readonly struct SurfaceFxEmission
    {
        public readonly WrestlerId Owner;
        public readonly SurfaceType Surface;
        public readonly SurfaceAction Action;
        public readonly Vector2 Ground;
        public readonly int Particles;
        public readonly int Rings;

        public SurfaceFxEmission(WrestlerId owner, SurfaceType surface, SurfaceAction action, Vector2 ground, int particles, int rings)
        {
            Owner = owner;
            Surface = surface;
            Action = action;
            Ground = ground;
            Particles = particles;
            Rings = rings;
        }
    }

    /// <summary>
    /// D-050 surface particles (ARCHITECTURE 4.7 / 4.8), on the CombatTheatrics prefab next to <see cref="CombatTheatrics"/>.
    /// Steps: on each <see cref="FootContactEvents.Contact"/> it reads the surface under the planted foot
    /// (<c>MatchBootstrap.Current.SurfaceMap</c>, no map = Dirt) and emits light (walk) or heavier (run) splashes,
    /// dust puffs or grass blades at the foot. Landings: <see cref="CombatTheatrics"/> calls <see cref="Burst"/> for the
    /// parts of a landing (or any other ground dust) that lie on water or grass; dirt keeps the D-046 dust.
    /// Presentation only: never writes combat state and never sets Time.timeScale. Particles follow the combat clock
    /// (frozen in hitstop, slow in the KO slow motion), are simulated in plain C# (<see cref="SurfaceFxList"/>) and drawn
    /// through <see cref="ParticleBatch"/>es with runtime-made pixel textures (no art file ships).
    /// </summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class SurfaceParticles : MonoBehaviour
    {
        private const float PixelsPerUnit = 60f;

        [Header("Materials (assigned in the prefab)")]
        [Tooltip("Lit sprite material (URP 2D Sprite-Lit-Default) for step dust, so the golden-hour lights tint it like the D-046 dust and the dirt.")]
        [SerializeField] private Material litMaterial;
        [Tooltip("Unlit sprite material (URP 2D Sprite-Unlit-Default) for water droplets, ripples and grass blades: their colours are chosen to read as water / green grass in the warm scene; lit, the orange light turned them grey-green and olive-brown.")]
        [SerializeField] private Material unlitMaterial;

        [Header("Profiles: surface x walk / run / landing (Starting points)")]
        [Tooltip("Counts, sizes, speeds, colours and lifetimes per surface and action. Dirt landings use CombatTheatrics' D-046 Dust fields.")]
        [SerializeField] private SurfaceFxTable profiles = new SurfaceFxTable();

        [Header("Placement (Starting points)")]
        [Tooltip("Steps: particles start and land within this many world units in front of / behind the foot line (depth), so a step reads as around the foot.")]
        [Range(0f, 0.5f)] [SerializeField] private float stepDepthJitter = 0.05f;
        [Tooltip("Landings: particles start and land within this many world units in front of / behind the body (depth), so the burst reads as all around it.")]
        [Range(0f, 1f)] [SerializeField] private float landingDepthJitter = 0.22f;
        [Tooltip("Ripple height as a fraction of its width (flat ellipse on the ground; 0.375 = the texture's own 8x3 shape).")]
        [Range(0.15f, 1f)] [SerializeField] private float ringAspect = 0.375f;

        [Header("Budget (Starting points)")]
        [Tooltip("Live step particles per wrestler at most (ripples included); a step past the cap emits only what fits. Landings are not capped by this.")]
        [Range(4, 300)] [SerializeField] private int stepCapPerWrestler = 120;
        [Tooltip("All surface particles alive at once (steps and landings, both wrestlers); past this the oldest go. Read on Start.")]
        [Range(50, 2000)] [SerializeField] private int maxParticles = 700;

        [Header("Time and look")]
        [Tooltip("Follow the combat clock: freeze in the hitstop, slow in the knockout slow motion (D-046 rule). Off = real time.")]
        [SerializeField] private bool followCombatTime = true;
        [Tooltip("Draw on the art pixel grid.")]
        [SerializeField] private bool snapToPixels = true;

        [Header("Sorting (Default layer; wrestlers and props are order 0)")]
        [Tooltip("Ripples on the ground: above the stains (-50), under the wrestlers, truck and pool.")]
        [SerializeField] private int groundSortingOrder = -45;
        [Tooltip("Flying droplets, puffs and blades: over the wrestlers' feet (under the D-046 dust 6, stars 8 and blood 10).")]
        [SerializeField] private int frontSortingOrder = 5;
        [Tooltip("Flying particles of a wrestler beside / behind the truck or pool: under the props (0), above the ripples.")]
        [SerializeField] private int behindPropsSortingOrder = -41;
        [Tooltip("A wrestler counts as behind the truck or pool within this many world units past its sides (as CombatTheatrics).")]
        [Range(0f, 4f)] [SerializeField] private float behindPropsMargin = 1.5f;

        private CombatMatch match;
        private CombatMatchRunner runner;
        private ArenaSurfaceMap surfaceMap;
        private SurfaceFxList list;
        private bool ready;
        private bool subscribed;

        private Texture2D squareTex, puffTex, ringTex, riseTex, fallTex;
        private ParticleBatch waterFront, waterBehind, ringBatch, puffFront, puffBehind;
        private ParticleBatch bladeFront, bladeBehind, riseFront, riseBehind, fallFront, fallBehind;

        /// <summary>Raised after each step or landing emission. Diagnostics and tests only.</summary>
        public event Action<SurfaceFxEmission> Emitted;

        public SurfaceFxTable Profiles => profiles;
        public int LiveCount => list != null ? list.Count : 0;
        public int LiveSteps(WrestlerId w) => list != null ? list.CountSteps(w) : 0;
        public int StepCapPerWrestler => stepCapPerWrestler;

        private void Start()
        {
            MatchBootstrap bootstrap = MatchBootstrap.Current;
            match = bootstrap != null ? bootstrap.Match : null;
            if (match == null)
            {
                Debug.LogWarning("SurfaceParticles: no running match (MatchBootstrap.Current.Match); surface particles are off.", this);
                enabled = false;
                return;
            }
            runner = bootstrap.Runner;
            surfaceMap = bootstrap.SurfaceMap;
            list = new SurfaceFxList(maxParticles);
            BuildBatches();
            ready = true;
            Subscribe();
        }

        private void OnEnable()
        {
            if (ready)
                Subscribe();
        }

        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (subscribed)
                return;
            FootContactEvents.Contact += OnContact;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            FootContactEvents.Contact -= OnContact;
            subscribed = false;
        }

        private void BuildBatches()
        {
            squareTex = PixelTextures.Square("JuiceSurfaceSquare");
            puffTex = PixelTextures.Puff("JuiceSurfacePuff");
            ringTex = PixelTextures.Ring("JuiceRipple");
            riseTex = PixelTextures.BladeRise("JuiceBladeRise");
            fallTex = PixelTextures.BladeFall("JuiceBladeFall");
            int cap = maxParticles;
            int back = behindPropsSortingOrder;
            waterFront = new ParticleBatch(transform, "SurfaceWater", unlitMaterial, squareTex, frontSortingOrder, cap);
            waterBehind = new ParticleBatch(transform, "SurfaceWaterBehindProps", unlitMaterial, squareTex, back, cap);
            ringBatch = new ParticleBatch(transform, "SurfaceRipples", unlitMaterial, ringTex, groundSortingOrder, 64);
            puffFront = new ParticleBatch(transform, "SurfaceDust", litMaterial, puffTex, frontSortingOrder, cap);
            puffBehind = new ParticleBatch(transform, "SurfaceDustBehindProps", litMaterial, puffTex, back, cap);
            bladeFront = new ParticleBatch(transform, "SurfaceBlades", unlitMaterial, squareTex, frontSortingOrder, cap);
            bladeBehind = new ParticleBatch(transform, "SurfaceBladesBehindProps", unlitMaterial, squareTex, back, cap);
            riseFront = new ParticleBatch(transform, "SurfaceBladesRise", unlitMaterial, riseTex, frontSortingOrder, cap);
            riseBehind = new ParticleBatch(transform, "SurfaceBladesRiseBehindProps", unlitMaterial, riseTex, back, cap);
            fallFront = new ParticleBatch(transform, "SurfaceBladesFall", unlitMaterial, fallTex, frontSortingOrder, cap);
            fallBehind = new ParticleBatch(transform, "SurfaceBladesFallBehindProps", unlitMaterial, fallTex, back, cap);
        }

        private void OnDestroy()
        {
            Unsubscribe();
            foreach (ParticleBatch b in new[] { waterFront, waterBehind, ringBatch, puffFront, puffBehind, bladeFront, bladeBehind, riseFront, riseBehind, fallFront, fallBehind })
                b?.Destroy();
            foreach (Texture2D t in new[] { squareTex, puffTex, ringTex, riseTex, fallTex })
            {
                if (t != null)
                    Destroy(t);
            }
        }

        private SurfaceType SurfaceAt(Vector2 p) => surfaceMap != null ? surfaceMap.SurfaceAt(p) : SurfaceType.Dirt;

        // ------------------------------------------------------------------ steps

        private void OnContact(FootContact contact)
        {
            if (!ready || !isActiveAndEnabled || match == null || match.IsOver)
                return;
            if (runner != null && runner.CombatTimeScale <= 0f)
                return; // presentation raises nothing in hitstop; second guard

            SurfaceType surface = SurfaceAt(contact.Position);
            SurfaceAction action = SurfaceFxRules.ActionFor(contact.Gait);
            SurfaceFxProfile p = profiles.Get(surface, action);
            if (p == null)
                return;

            int facing = match.Get(contact.Wrestler).HorizontalFacing;
            int kickDir = facing < 0 ? 1 : -1; // backwards, opposite the facing (= the run direction)
            bool behind = BloodSpray.IsBehindObstacle(contact.Position, match.Arena.Obstacles, behindPropsMargin);

            int live = list.CountSteps(contact.Wrestler);
            int flying = SurfaceFxRules.Allowed(live, p.count, stepCapPerWrestler);
            int rings = SurfaceFxRules.Allowed(live + flying, p.rings, stepCapPerWrestler);
            Emit(p, surface, contact.Position, p.spawnSpread, stepDepthJitter, flying, rings, kickDir, behind, contact.Wrestler, true);
            Emitted?.Invoke(new SurfaceFxEmission(contact.Wrestler, surface, action, contact.Position, flying, rings));
        }

        // ------------------------------------------------------------------ landings (called by CombatTheatrics)

        /// <summary>
        /// One part of a landing (or other ground burst) on <paramref name="surface"/>: <paramref name="strength"/> of a full
        /// Landing profile, spread over <paramref name="halfSpan"/> either side of <paramref name="ground"/> (a point on the
        /// body's ground line). Dirt (no profile) emits nothing here; CombatTheatrics draws its D-046 dust.
        /// </summary>
        public void Burst(WrestlerId owner, SurfaceType surface, Vector2 ground, float halfSpan, float strength, bool behind)
        {
            if (!ready)
                return;
            SurfaceFxProfile p = profiles.Get(surface, SurfaceAction.Landing);
            if (p == null)
                return;
            int count = SurfaceFxRules.Scaled(p.count, strength);
            int rings = SurfaceFxRules.Scaled(p.rings, strength);
            if (p.rings > 0 && rings == 0 && strength > 0f)
                rings = 1; // every watery part of a landing gets a ripple
            Emit(p, surface, ground, halfSpan, landingDepthJitter, count, rings, Random.value < 0.5f ? -1 : 1, behind, owner, false);
            Emitted?.Invoke(new SurfaceFxEmission(owner, surface, SurfaceAction.Landing, ground, count, rings));
        }

        // ------------------------------------------------------------------ spawning

        private void Emit(SurfaceFxProfile p, SurfaceType surface, Vector2 foot, float halfSpan, float depthJitter, int count,
            int rings, int kickDir, bool behind, WrestlerId owner, bool fromStep)
        {
            SurfaceFxShape shape = SurfaceFxRules.ShapeFor(surface);
            int minPx = Mathf.Max(1, Mathf.Min(p.minPixels, p.maxPixels));
            int maxPx = Mathf.Max(minPx, p.maxPixels);

            for (int i = 0; i < count; i++)
            {
                Vector2 ground = OnSurface(foot, halfSpan, depthJitter, surface);
                float size = Random.Range(minPx, maxPx + 1) / PixelsPerUnit;
                list.Add(new SurfaceFx
                {
                    Position = ground + new Vector2(0f, Random.Range(0f, p.spawnHeight)),
                    Velocity = SurfaceFxRules.Launch(p, kickDir, Random.value, Random.value, Random.value),
                    Gravity = p.gravity,
                    Drag = p.drag,
                    Lands = p.gravity > 0f,
                    GroundY = ground.y,
                    Lifetime = p.lifetime * Random.Range(0.75f, 1.15f),
                    StartSize = size,
                    EndSize = size * p.endScale,
                    Aspect = 1f,
                    Color = Color.Lerp(p.colorA, p.colorB, Random.value),
                    FadeFrom = p.fadeFrom,
                    Shape = shape,
                    Spin = p.spin * Random.Range(0.7f, 1.3f),
                    SpinPhase = Random.Range(0f, 4f),
                    Behind = behind,
                    Owner = owner,
                    FromStep = fromStep,
                });
            }

            for (int i = 0; i < rings; i++)
            {
                Vector2 centre = i == 0 && fromStep ? foot : OnSurface(foot, halfSpan, depthJitter, surface);
                float maxHalf = p.ringEndPixels * 0.5f / PixelsPerUnit;
                float minHalf = Mathf.Min(p.ringStartPixels, p.ringEndPixels) * 0.5f / PixelsPerUnit;
                float half = SurfaceFxRules.FitHalfWidth(maxHalf, minHalf, 2f / PixelsPerUnit,
                    h => SurfaceAt(centre + new Vector2(-h, 0f)) == surface && SurfaceAt(centre + new Vector2(h, 0f)) == surface);
                float end = half * 2f;
                float start = Mathf.Min(p.ringStartPixels / PixelsPerUnit, end);
                list.Add(new SurfaceFx
                {
                    Position = centre,
                    Lifetime = p.ringLifetime * Random.Range(0.85f, 1.1f),
                    StartSize = start,
                    EndSize = end,
                    Aspect = ringAspect,
                    Color = p.ringColor,
                    FadeFrom = 0.25f,
                    Shape = SurfaceFxShape.Ring,
                    Behind = behind,
                    Owner = owner,
                    FromStep = fromStep,
                });
            }
        }

        /// <summary>A random ground point around <paramref name="foot"/>, kept on <paramref name="surface"/> (else the foot itself).</summary>
        private Vector2 OnSurface(Vector2 foot, float halfSpan, float depthJitter, SurfaceType surface)
        {
            Vector2 c = foot + new Vector2(Random.Range(-halfSpan, halfSpan), Random.Range(-depthJitter, depthJitter));
            return SurfaceFxRules.KeepOnSurface(c, foot, SurfaceAt(c) == surface);
        }

        // ------------------------------------------------------------------ simulation and drawing

        private void LateUpdate()
        {
            if (!ready)
                return;
            float realDt = Time.unscaledDeltaTime;
            float scale = runner != null ? runner.CombatTimeScale : 1f;
            list.Step(followCombatTime ? realDt * scale : realDt);
            Draw();
        }

        private void Draw()
        {
            float snap = snapToPixels ? PixelsPerUnit : 0f;
            float px = 1f / PixelsPerUnit;
            ParticleBatch[] all = { waterFront, waterBehind, ringBatch, puffFront, puffBehind, bladeFront, bladeBehind, riseFront, riseBehind, fallFront, fallBehind };
            foreach (ParticleBatch b in all)
                b.Begin();

            for (int i = 0; i < list.Count; i++)
            {
                SurfaceFx p = list[i];
                Color32 c = p.Color;
                c.a = (byte)Mathf.RoundToInt(c.a * p.Alpha01);
                float size = p.Size;
                switch (p.Shape)
                {
                    case SurfaceFxShape.Droplet:
                        (p.Behind ? waterBehind : waterFront).Add(p.Position, size, size, c, snap);
                        break;
                    case SurfaceFxShape.Puff:
                        (p.Behind ? puffBehind : puffFront).Add(p.Position, size, size, c, snap);
                        break;
                    case SurfaceFxShape.Ring:
                        ringBatch.Add(p.Position, size, Mathf.Max(3f * px, size * p.Aspect), c, snap);
                        break;
                    default:
                        switch (SurfaceFxRules.BladeOrientation(p.Age, p.Spin, p.SpinPhase))
                        {
                            case 0: (p.Behind ? bladeBehind : bladeFront).Add(p.Position, px, size, c, snap); break;
                            case 1: (p.Behind ? riseBehind : riseFront).Add(p.Position, 3f * px, 3f * px, c, snap); break;
                            case 2: (p.Behind ? bladeBehind : bladeFront).Add(p.Position, size, px, c, snap); break;
                            default: (p.Behind ? fallBehind : fallFront).Add(p.Position, 3f * px, 3f * px, c, snap); break;
                        }
                        break;
                }
            }

            foreach (ParticleBatch b in all)
                b.End();
        }
    }
}
