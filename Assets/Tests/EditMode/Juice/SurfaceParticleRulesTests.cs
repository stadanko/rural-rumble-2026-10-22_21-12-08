using System.Collections.Generic;
using NUnit.Framework;
using RuralRumble.Core;
using RuralRumble.Juice;
using UnityEditor;
using UnityEngine;

namespace RuralRumble.Tests.EditMode
{
    /// <summary>D-050 surface particle decisions (Juice pure classes): surface x action profiles, launch, caps, landing spread, staying on the surface.</summary>
    public sealed class SurfaceParticleRulesTests
    {
        private const string PrefabPath = "Assets/Prefabs/Effects/CombatTheatrics.prefab";
        private static readonly SurfaceType[] Surfaces = { SurfaceType.Dirt, SurfaceType.Grass, SurfaceType.Puddle };

        // ------------------------------------------------------------ surface x action -> profile

        [Test]
        public void Get_MapsSurfaceAndAction_ToItsProfile()
        {
            var t = new SurfaceFxTable();
            Assert.AreSame(t.waterWalk, t.Get(SurfaceType.Puddle, SurfaceAction.Walk));
            Assert.AreSame(t.waterRun, t.Get(SurfaceType.Puddle, SurfaceAction.Run));
            Assert.AreSame(t.waterLanding, t.Get(SurfaceType.Puddle, SurfaceAction.Landing));
            Assert.AreSame(t.grassWalk, t.Get(SurfaceType.Grass, SurfaceAction.Walk));
            Assert.AreSame(t.grassRun, t.Get(SurfaceType.Grass, SurfaceAction.Run));
            Assert.AreSame(t.grassLanding, t.Get(SurfaceType.Grass, SurfaceAction.Landing));
            Assert.AreSame(t.dirtWalk, t.Get(SurfaceType.Dirt, SurfaceAction.Walk));
            Assert.AreSame(t.dirtRun, t.Get(SurfaceType.Dirt, SurfaceAction.Run));
            Assert.IsNull(t.Get(SurfaceType.Dirt, SurfaceAction.Landing), "dirt landings are CombatTheatrics' D-046 dust");
        }

        [Test]
        public void UnknownSurface_IsDirt()
        {
            var t = new SurfaceFxTable();
            Assert.AreSame(t.dirtRun, t.Get((SurfaceType)99, SurfaceAction.Run));
            Assert.AreEqual(SurfaceFxShape.Puff, SurfaceFxRules.ShapeFor((SurfaceType)99));
            Assert.IsTrue(SurfaceFxRules.UsesTheatricsDust((SurfaceType)99));
        }

        [Test]
        public void Shapes_WaterDroplets_DirtPuffs_GrassBlades()
        {
            Assert.AreEqual(SurfaceFxShape.Droplet, SurfaceFxRules.ShapeFor(SurfaceType.Puddle));
            Assert.AreEqual(SurfaceFxShape.Puff, SurfaceFxRules.ShapeFor(SurfaceType.Dirt));
            Assert.AreEqual(SurfaceFxShape.Blade, SurfaceFxRules.ShapeFor(SurfaceType.Grass));
        }

        [Test]
        public void GroundDust_OnlyOnDirt()
        {
            Assert.IsTrue(SurfaceFxRules.UsesTheatricsDust(SurfaceType.Dirt));
            Assert.IsFalse(SurfaceFxRules.UsesTheatricsDust(SurfaceType.Puddle), "no dust on water: splash instead");
            Assert.IsFalse(SurfaceFxRules.UsesTheatricsDust(SurfaceType.Grass), "no dust on grass: blades instead");
        }

        [Test]
        public void ActionFor_Gait()
        {
            Assert.AreEqual(SurfaceAction.Walk, SurfaceFxRules.ActionFor(Gait.Walk));
            Assert.AreEqual(SurfaceAction.Run, SurfaceFxRules.ActionFor(Gait.Run));
        }

        [Test]
        public void Defaults_RunHeavierThanWalk_LandingHeaviest([ValueSource(nameof(Surfaces))] SurfaceType s)
        {
            var t = new SurfaceFxTable();
            SurfaceFxProfile walk = t.Get(s, SurfaceAction.Walk), run = t.Get(s, SurfaceAction.Run);
            Assert.Greater(run.count, walk.count, "run: more particles");
            Assert.Greater(run.speed, walk.speed, "run: faster");
            Assert.Greater(run.spawnSpread, walk.spawnSpread, "run: bigger spread");
            Assert.GreaterOrEqual(run.maxPixels, walk.maxPixels);
            Assert.AreEqual(0.5f, walk.kickBack, 1e-4f, "walk: evenly both ways");
            Assert.Greater(run.kickBack, 0.75f, "run: kicked back opposite the run direction");
            // Dirt and grass walks stay subtle; the water walk is a full splash by designer request (D-050 retune).
            Assert.LessOrEqual(walk.count, s == SurfaceType.Puddle ? 16 : 7, "walk does not clutter");
            Assert.GreaterOrEqual(run.rings, walk.rings, "run ripples at least as many as walk");
            SurfaceFxProfile land = t.Get(s, SurfaceAction.Landing);
            if (land != null)
            {
                Assert.Greater(land.count, run.count * 2, "landing: heavy burst, well above a run step");
                Assert.Greater(land.speed, run.speed);
            }
        }

        [Test]
        public void Defaults_WaterHasRipples_GrassBladesAreThinStreaks()
        {
            var t = new SurfaceFxTable();
            foreach (SurfaceFxProfile p in new[] { t.waterWalk, t.waterRun, t.waterLanding })
            {
                Assert.GreaterOrEqual(p.rings, 1, "water: a ripple at the feet");
                Assert.Greater(p.gravity, 0f, "droplets arc and come down");
                Assert.Greater(p.colorA.b, p.colorA.r, "pale blue-white");
            }
            Assert.Greater(t.waterLanding.ringEndPixels, t.waterRun.ringEndPixels, "landing: wide ripple");
            Assert.Greater(t.waterRun.ringEndPixels, t.waterWalk.ringEndPixels, "run ripple wider than walk");
            Assert.Greater(t.waterRun.maxPixels, t.waterWalk.maxPixels, "run droplets bigger than walk");
            Assert.AreEqual(0.5f, t.waterWalk.kickBack, 1e-4f, "a walking splash goes both ways");
            foreach (SurfaceFxProfile p in new[] { t.grassWalk, t.grassRun, t.grassLanding })
            {
                Assert.GreaterOrEqual(p.minPixels, 3);
                Assert.LessOrEqual(p.maxPixels, 5, "1x3 to 1x5 px streaks");
                Assert.Greater(p.spin, 0f, "blades tumble");
                Assert.Greater(p.colorA.g, p.colorA.r, "green");
                Assert.Greater(p.colorA.g, p.colorA.b);
            }
            Assert.AreEqual(0f, t.dirtWalk.gravity, "dust floats like the D-046 dust");
            Assert.AreEqual(0, t.dirtWalk.rings);
        }

        // ------------------------------------------------------------ launch

        [Test]
        public void Launch_KickBackShare_GoesTowardKickDir_ElseOpposite()
        {
            var p = new SurfaceFxProfile { speed = 4f, minAngle = 30f, maxAngle = 60f, kickBack = 0.85f };
            Vector2 back = SurfaceFxRules.Launch(p, -1, 1f, 0.5f, 0.2f);
            Assert.Less(back.x, 0f, "back01 below kickBack: toward the kick direction");
            Vector2 fwd = SurfaceFxRules.Launch(p, -1, 1f, 0.5f, 0.9f);
            Assert.Greater(fwd.x, 0f, "the rest go the other way");
            Assert.Greater(back.y, 0f, "up");
            Assert.AreEqual(4f, back.magnitude, 1e-4f, "speed01 1 = full speed");
            Assert.AreEqual(1.6f, SurfaceFxRules.Launch(p, 1, 0f, 0f, 0f).magnitude, 1e-4f, "speed01 0 = 40%");
            float a = Mathf.Atan2(back.y, -back.x) * Mathf.Rad2Deg;
            Assert.AreEqual(45f, a, 1e-3f, "angle01 0.5 = halfway between min and max");
        }

        // ------------------------------------------------------------ caps

        [TestCase(0, 10, 40, 10)]
        [TestCase(35, 10, 40, 5)]
        [TestCase(40, 10, 40, 0)]
        [TestCase(55, 10, 40, 0)]
        [TestCase(0, 0, 40, 0)]
        public void Allowed_RespectsCap(int live, int requested, int cap, int expected) =>
            Assert.AreEqual(expected, SurfaceFxRules.Allowed(live, requested, cap));

        [Test]
        public void Scaled_RoundsAndNeverNegative()
        {
            Assert.AreEqual(18, SurfaceFxRules.Scaled(90, 0.2f));
            Assert.AreEqual(0, SurfaceFxRules.Scaled(90, -1f));
            Assert.AreEqual(144, SurfaceFxRules.Scaled(90, 1.6f));
        }

        [Test]
        public void List_CountsStepParticlesPerWrestler_AndDropsOldestWhenFull()
        {
            var list = new SurfaceFxList(5);
            for (int i = 0; i < 3; i++)
                list.Add(new SurfaceFx { Owner = WrestlerId.Player, FromStep = true, Lifetime = 1f });
            list.Add(new SurfaceFx { Owner = WrestlerId.Cpu, FromStep = true, Lifetime = 1f });
            list.Add(new SurfaceFx { Owner = WrestlerId.Player, FromStep = false, Lifetime = 1f });
            Assert.AreEqual(3, list.CountSteps(WrestlerId.Player), "landing particles don't count toward the step cap");
            Assert.AreEqual(1, list.CountSteps(WrestlerId.Cpu));
            list.Add(new SurfaceFx { Owner = WrestlerId.Cpu, FromStep = true, Lifetime = 1f });
            Assert.AreEqual(5, list.Count);
            Assert.AreEqual(2, list.CountSteps(WrestlerId.Player), "full: the oldest went");
        }

        [Test]
        public void List_FreezesAtZeroDt_EndsOnGroundAndOnExpiry()
        {
            var list = new SurfaceFxList(8);
            list.Add(new SurfaceFx { Position = new Vector2(0f, 0.1f), Velocity = new Vector2(0f, 1f), Gravity = 20f, Lands = true, GroundY = 0f, Lifetime = 5f });
            list.Add(new SurfaceFx { Position = Vector2.zero, Lifetime = 0.3f });
            list.Step(0f);
            Assert.AreEqual(2, list.Count, "hitstop (combat dt 0): nothing moves or ends");
            Assert.AreEqual(0.1f, list[0].Position.y, 1e-6f);
            for (int i = 0; i < 20; i++)
                list.Step(0.02f);
            Assert.AreEqual(0, list.Count, "the droplet came back down to its ground line; the puff expired");
        }

        // ------------------------------------------------------------ landing spread

        [Test]
        public void Segments_CoverTheSpan_SharesSumToTotal()
        {
            float lo = 10f, hi = 12.6f;
            int parts = 5, total = 16, sum = 0;
            float prevEnd = lo;
            for (int i = 0; i < parts; i++)
            {
                SurfaceFxRules.Segment(lo, hi, parts, i, out float c, out float h);
                Assert.AreEqual(prevEnd, c - h, 1e-4f, "contiguous");
                prevEnd = c + h;
                sum += SurfaceFxRules.Share(total, parts, i);
            }
            Assert.AreEqual(hi, prevEnd, 1e-4f, "reaches the end of the body");
            Assert.AreEqual(total, sum);
            Assert.AreEqual(4, SurfaceFxRules.Share(16, 5, 0));
            Assert.AreEqual(3, SurfaceFxRules.Share(16, 5, 4));
        }

        [Test]
        public void BodyHalfSpan_FractionOfSprite_Capped()
        {
            Assert.AreEqual(0.8f, SurfaceFxRules.BodyHalfSpan(1f, 0.8f, 1.3f), 1e-5f);
            Assert.AreEqual(1.3f, SurfaceFxRules.BodyHalfSpan(4f, 0.8f, 1.3f), 1e-5f, "capped for wide sprite cells");
            Assert.AreEqual(0f, SurfaceFxRules.BodyHalfSpan(0f, 0.8f, 1.3f));
        }

        // ------------------------------------------------------------ staying on the surface

        [Test]
        public void KeepOnSurface_OffSurfaceFallsBackToFoot()
        {
            var foot = new Vector2(10f, -14f);
            var c = new Vector2(10.2f, -14.05f);
            Assert.AreEqual(c, SurfaceFxRules.KeepOnSurface(c, foot, true));
            Assert.AreEqual(foot, SurfaceFxRules.KeepOnSurface(c, foot, false));
        }

        [Test]
        public void FitHalfWidth_ShrinksRippleToStayOnWater()
        {
            // The water ends 0.21 units either side of the centre.
            float h = SurfaceFxRules.FitHalfWidth(0.5f, 0.1f, 1f / 30f, x => x <= 0.21f);
            Assert.LessOrEqual(h, 0.21f);
            Assert.Greater(h, 0.21f - 1f / 30f);
            Assert.AreEqual(0.5f, SurfaceFxRules.FitHalfWidth(0.5f, 0.1f, 0.05f, _ => true), 1e-6f, "fits: full width");
            Assert.AreEqual(0.1f, SurfaceFxRules.FitHalfWidth(0.5f, 0.1f, 0.05f, _ => false), 1e-6f, "nothing fits: the smallest");
        }

        [Test]
        public void BladeOrientation_TumblesThroughFour_NoSpinHolds()
        {
            var seen = new HashSet<int>();
            for (float age = 0f; age < 1f; age += 0.01f)
                seen.Add(SurfaceFxRules.BladeOrientation(age, 8f, 0.5f));
            Assert.AreEqual(4, seen.Count, "vertical, rising, flat, falling");
            Assert.AreEqual(SurfaceFxRules.BladeOrientation(0f, 0f, 2.2f), SurfaceFxRules.BladeOrientation(5f, 0f, 2.2f));
            Assert.AreEqual(2, SurfaceFxRules.BladeOrientation(0f, 0f, 2.2f));
        }

        // ------------------------------------------------------------ prefab (no scene edit needed)

        [Test]
        public void Prefab_CombatTheatrics_HasSurfaceParticles_Wired()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath);
            var sp = prefab.GetComponent<SurfaceParticles>();
            Assert.IsNotNull(sp, "SurfaceParticles on the CombatTheatrics prefab root (already in Match.unity)");
            var so = new SerializedObject(sp);
            Assert.IsNotNull(so.FindProperty("litMaterial").objectReferenceValue, "lit material");
            Assert.IsNotNull(so.FindProperty("unlitMaterial").objectReferenceValue, "unlit material");
            var to = new SerializedObject(prefab.GetComponent<CombatTheatrics>());
            Assert.AreSame(sp, to.FindProperty("surfaceParticles").objectReferenceValue, "CombatTheatrics routes landings to it");
            Assert.LessOrEqual(so.FindProperty("frontSortingOrder").intValue, 6, "flying parts under the D-046 dust, stars and blood");
            Assert.Less(so.FindProperty("groundSortingOrder").intValue, 0, "ripples under the wrestlers and props");
            Assert.Greater(so.FindProperty("groundSortingOrder").intValue, -50, "ripples above the blood stains");
            Assert.Less(so.FindProperty("behindPropsSortingOrder").intValue, 0, "behind batches under the props");
        }
    }
}
