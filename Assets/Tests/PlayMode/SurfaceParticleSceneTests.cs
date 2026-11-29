using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using RuralRumble.Combat;
using RuralRumble.Core;
using RuralRumble.Juice;
using RuralRumble.Match;
using UnityEngine;
using UnityEngine.TestTools;

namespace RuralRumble.Tests.PlayMode
{
    /// <summary>
    /// D-050 surface particles in the running Match.unity (ARCHITECTURE 4.7 / 4.8): the SurfaceParticles on the
    /// CombatTheatrics prefab instance is enabled, real foot contacts emit on the surface under the foot, a running
    /// contact in a puddle splashes with a ripple, nothing is emitted in hitstop, and the per-wrestler step cap holds.
    /// </summary>
    public class SurfaceParticleSceneTests
    {
        private readonly MatchSceneLoader loader = new MatchSceneLoader();

        [UnityTearDown]
        public IEnumerator UnloadMatch() => loader.Unload();

        [UnityTest]
        public IEnumerator Match_FootContacts_EmitOnTheSurfaceUnderTheFoot_WithinCap()
        {
            yield return loader.Load(silenceCpu: true);
            yield return null; // SurfaceParticles.Start (execution order 100)
            MatchBootstrap boot = MatchBootstrap.Current;

            SurfaceParticles[] all = Object.FindObjectsByType<SurfaceParticles>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(1, all.Length, "one SurfaceParticles (on the CombatTheatrics prefab instance)");
            SurfaceParticles sp = all[0];
            Assert.IsTrue(sp.isActiveAndEnabled, "enabled after Start (it turns itself off only without a running match)");
            Assert.IsNotNull(sp.GetComponent<CombatTheatrics>(), "on the CombatTheatrics object: no scene edit needed");

            var emitted = new List<SurfaceFxEmission>();
            void OnEmitted(SurfaceFxEmission e) => emitted.Add(e);
            sp.Emitted += OnEmitted;
            try
            {
                using (var keyboard = new TestKeyboard())
                {
                    keyboard.SetPressed("A");
                    yield return new WaitForSeconds(1.5f);
                    Assert.AreEqual(CombatState.Walking, boot.Match.Player.State, "holding A walks");
                    keyboard.ReleaseAll();
                    yield return null;
                }

                Assert.GreaterOrEqual(emitted.Count, 1, "walking emits step particles");
                foreach (SurfaceFxEmission e in emitted)
                {
                    Assert.AreEqual(WrestlerId.Player, e.Owner);
                    Assert.AreEqual(SurfaceAction.Walk, e.Action);
                    Assert.AreEqual(boot.SurfaceMap.SurfaceAt(e.Ground), e.Surface, "surface read under the planted foot");
                    Assert.LessOrEqual(e.Particles, sp.Profiles.Get(e.Surface, SurfaceAction.Walk).count);
                }

                // A running contact in the left puddle (canvas ~(600, 840)): a heavier splash and a ripple.
                var puddle = new Vector2(10f, -14f);
                Assert.AreEqual(SurfaceType.Puddle, boot.SurfaceMap.SurfaceAt(puddle), "test point is in the left puddle");
                emitted.Clear();
                FootContactEvents.Raise(new FootContact(WrestlerId.Cpu, Foot.Left, Gait.Run, puddle));
                Assert.AreEqual(1, emitted.Count);
                Assert.AreEqual(SurfaceType.Puddle, emitted[0].Surface);
                Assert.AreEqual(SurfaceAction.Run, emitted[0].Action);
                Assert.AreEqual(sp.Profiles.waterRun.count, emitted[0].Particles);
                Assert.AreEqual(sp.Profiles.waterRun.rings, emitted[0].Rings);

                // Cap: many contacts at once never exceed the per-wrestler step cap.
                for (int i = 0; i < 20; i++)
                    FootContactEvents.Raise(new FootContact(WrestlerId.Cpu, Foot.Right, Gait.Run, puddle));
                Assert.LessOrEqual(sp.LiveSteps(WrestlerId.Cpu), sp.StepCapPerWrestler);

                // Hitstop: no emission while the combat clock is frozen.
                boot.Runner.RequestHitstop(0.3f);
                yield return null;
                if (boot.Runner.CombatTimeScale <= 0f)
                {
                    emitted.Clear();
                    FootContactEvents.Raise(new FootContact(WrestlerId.Cpu, Foot.Left, Gait.Run, puddle));
                    Assert.AreEqual(0, emitted.Count, "no step particles in hitstop");
                }
            }
            finally
            {
                sp.Emitted -= OnEmitted;
            }
            Assert.AreEqual(1f, Time.timeScale, "never sets Time.timeScale");
        }
    }
}
