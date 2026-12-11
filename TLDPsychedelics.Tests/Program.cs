using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Mono.Cecil;
using TLDPsychedelics;

namespace TLDPsychedelics.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        private static int Main()
        {
            Console.WriteLine("=== TLDPsychedelics v4.0 Automated Test & Harmony IL Verification Suite ===");

            TestLsdCurveAndPhases();
            TestLsdToleranceAndStacking();
            TestShroomsAndSoulBombSynergy();
            TestCannabisJointVsBongAndStrains();
            TestOralEdible11HydroxyThc();
            TestStimulantsCocaineAmphetamineMethAndOverload();
            TestNitrousWahWahAndPsychedelicBreakthrough();
            TestExtremeDoseVisionLossAndFractals();
            TestFixationAndAudioSynesthesia();
            TestLiveFractalModesMorphingAndPerformance();
            TestDelayedSurfaceFractalRampAndOverlay();
            TestRarePoiLootDistribution12Items();
            TestHarmonyTargetsAgainstAssemblyCSharp();

            Console.WriteLine($"\nResult: {_passed} passed, {_failed} failed.");
            return _failed == 0 ? 0 : 1;
        }

        private static void Assert(bool cond, string name)
        {
            if (cond)
            {
                _passed++;
                Console.WriteLine("  [PASS] " + name);
            }
            else
            {
                _failed++;
                Console.WriteLine("  [FAIL] " + name);
            }
        }

        private static void TestLsdCurveAndPhases()
        {
            Console.WriteLine("\n[1] LSD-25 Pharmacokinetics & Phases");
            var state = new PharmacologyState();
            var sober = state.Step(1f);
            Assert(!sober.IsActive && sober.Phase == LsdPhase.Sober, "Starts completely sober");

            float eff = state.IngestLsd(100f);
            Assert(Math.Abs(eff - 100f) < 0.01f, "First 100ug tab has 100% potency");

            AlteredStateSnapshot onset = default, peak = default, comedown = default;
            for (int sec = 1; sec <= 1250; sec++)
            {
                var snap = state.Step(1f);
                if (sec == 60) onset = snap;
                if (sec == 480) peak = snap;
                if (sec == 900) comedown = snap;
            }

            Assert(onset.Phase == LsdPhase.Onset && onset.LsdIntensity < 0.20f, "Onset phase at 60s is subtle");
            Assert(peak.Phase == LsdPhase.Peak && peak.LsdIntensity > 0.72f, "Peak phase at 480s reaches strong intensity");
            Assert(peak.SurfaceFlow > 0.55f && peak.VortexTwist > 0.40f && peak.FractalRecursion > 0.30f,
                "LSD peak drives floor flow, vortex texture twisting, and recursive fractals");
            Assert(peak.VisionLoss < 0.01f, "Single 100ug tab does NOT cause vision loss");
            Assert(peak.HungerDrainMult < 0.85f, "LSD suppresses appetite");
            Assert(comedown.Phase == LsdPhase.Comedown && comedown.LsdIntensity < peak.LsdIntensity, "Comedown tapers below peak");

            var end = state.Step(100f);
            Assert(!end.IsActive && state.ActiveLsdDoseCount == 0, "LSD clears cleanly after full duration");
        }

        private static void TestLsdToleranceAndStacking()
        {
            Console.WriteLine("\n[2] 5-HT2A Cross-Tolerance & Simultaneous Stacking");
            var s1 = new PharmacologyState();
            float a = s1.IngestLsd(100f);
            float b = s1.IngestLsd(100f);
            Assert(Math.Abs(a - 100f) < 0.1f && Math.Abs(b - 100f) < 0.1f, "Simultaneous 2-tab drop stacks cleanly");

            for (int i = 0; i < 420; i++) s1.Step(1f);
            float redose = s1.IngestLsd(100f);
            float shroomRedose = s1.IngestShrooms(2.0f);
            Assert(s1.LsdTolerance > 0.35f && redose < 70f && shroomRedose < 1.4f,
                $"Mid-trip LSD & Shroom redoses attenuated by shared 5-HT2A cross-tolerance ({redose:0.0}ug / {shroomRedose:0.00}g)");
        }

        private static void TestShroomsAndSoulBombSynergy()
        {
            Console.WriteLine("\n[3] Psilocybin Shrooms & LSD + Shrooms (Soul Bomb) Synergy");
            var sh = new PharmacologyState();
            sh.IngestShrooms(2.5f);
            AlteredStateSnapshot shPeak = default;
            for (int i = 0; i < 310; i++) shPeak = sh.Step(1f);
            Assert(shPeak.ShroomsIntensity > 0.75f && shPeak.WarmthShift > 4f && shPeak.VortexTwist > 0.40f,
                $"Shrooms peak produces warm organic vortex visuals ({shPeak.ShroomsIntensity:0.00})");

            var soul = new PharmacologyState();
            soul.IngestLsd(150f);
            soul.IngestShrooms(2.5f);
            AlteredStateSnapshot soulPeak = default;
            for (int i = 0; i < 420; i++) soulPeak = soul.Step(1f);
            Assert(soulPeak.Synergy > 1.0f && soulPeak.VortexTwist > 1.2f && soulPeak.FractalRecursion > 0.9f,
                $"Soul Bomb produces massive vortex & fractal synergy (syn={soulPeak.Synergy:0.00}, vloss={soulPeak.VisionLoss:0.00})");
        }

        private static void TestCannabisJointVsBongAndStrains()
        {
            Console.WriteLine("\n[4] Cannabis Joint vs Bong & Sativa vs Indica Strain Profiles");
            var joint = new PharmacologyState();
            joint.InhaleCannabis(0.24f, isBong: false, CannabisStrain.Hybrid);
            var bong = new PharmacologyState();
            bong.InhaleCannabis(0.56f, isBong: true, CannabisStrain.Hybrid);

            AlteredStateSnapshot j15 = default, b15 = default;
            for (int i = 0; i < 15; i++) { j15 = joint.Step(1f); b15 = bong.Step(1f); }

            Assert(b15.ThcIntensity > j15.ThcIntensity * 1.6f, "Bong hits faster and stronger than a joint puff");
            Assert(b15.LowPassCutoffHz < 16500f && b15.WarmthShift > 6f, "Cannabis produces warm tint and bass low-pass");
            Assert(b15.GeometryOev < 0.01f, "Solo cannabis does not hallucinate fractals");

            var sat = new PharmacologyState(); sat.InhaleCannabis(0.56f, true, CannabisStrain.Sativa);
            var ind = new PharmacologyState(); ind.InhaleCannabis(0.56f, true, CannabisStrain.Indica);
            AlteredStateSnapshot sSnap = default, iSnap = default;
            for (int i = 0; i < 30; i++) { sSnap = sat.Step(1f); iSnap = ind.Step(1f); }
            Assert(sSnap.ColorSaturation > iSnap.ColorSaturation && iSnap.WarmthShift > sSnap.WarmthShift && iSnap.MoveSpeedMult < sSnap.MoveSpeedMult,
                "Sativa brighter vs Indica warmer + heavier");
        }

        private static void TestOralEdible11HydroxyThc()
        {
            Console.WriteLine("\n[5] Oral Cannabis Brownie (11-Hydroxy-THC)");
            var state = new PharmacologyState();
            state.IngestEdible(1.7f);
            AlteredStateSnapshot at20 = default, at220 = default, at600 = default;
            for (int sec = 1; sec <= 650; sec++)
            {
                var snap = state.Step(1f);
                if (sec == 20) at20 = snap;
                if (sec == 220) at220 = snap;
                if (sec == 600) at600 = snap;
            }
            Assert(at20.EdibleIntensity < 0.08f && at220.EdibleIntensity > 0.70f && at600.EdibleIntensity > 0.45f,
                "Edible has delayed onset and long heavy plateau");
        }

        private static void TestStimulantsCocaineAmphetamineMethAndOverload()
        {
            Console.WriteLine("\n[6] Stimulants (Cocaine, Amphetamine, Meth), Speed Boost & Overload + Psychedelic Synergy");
            var coke = new PharmacologyState(); coke.IngestStimulant(0.68f, StimulantKind.Cocaine);
            var amp = new PharmacologyState(); amp.IngestStimulant(0.75f, StimulantKind.Amphetamine);
            AlteredStateSnapshot c10 = default, a10 = default;
            for (int i = 0; i < 10; i++) { c10 = coke.Step(1f); a10 = amp.Step(1f); }
            Assert(c10.StimulantIntensity > a10.StimulantIntensity * 2.0f, "Cocaine hits much faster than oral amphetamine");
            Assert(c10.MoveSpeedMult > 1.08f && c10.HighPassCutoffHz > 80f, "Stimulants increase movement speed & audio crispness");

            var meth = new PharmacologyState();
            meth.IngestStimulant(0.95f, StimulantKind.Meth);
            meth.IngestStimulant(0.95f, StimulantKind.Meth);
            AlteredStateSnapshot mSnap = default;
            for (int i = 0; i < 40; i++) mSnap = meth.Step(1f);
            Assert(mSnap.StimOverload > 0.35f && mSnap.StimJitter > 0.45f && mSnap.HeartbeatIntensity > 0.65f,
                $"Meth binge triggers realistic overstimulation, jitter, and rapid heartbeat ({mSnap.StimOverload:0.00})");

            // Psychedelic + Stimulant synergy accelerates VisualTempoMult
            var psyStim = new PharmacologyState();
            psyStim.IngestLsd(120f);
            for (int i = 0; i < 420; i++) psyStim.Step(1f);
            var beforeStim = psyStim.Step(1f);
            psyStim.IngestStimulant(0.85f, StimulantKind.Cocaine);
            AlteredStateSnapshot afterStim = default;
            for (int i = 0; i < 20; i++) afterStim = psyStim.Step(1f);
            Assert(afterStim.VisualTempoMult > beforeStim.VisualTempoMult * 1.35f && afterStim.ChromaticPrism > beforeStim.ChromaticPrism,
                $"LSD + Stimulant speeds up fractal tempo ({afterStim.VisualTempoMult:0.00}x) and sharpens prism");
        }

        private static void TestNitrousWahWahAndPsychedelicBreakthrough()
        {
            Console.WriteLine("\n[7] Nitrous Oxide (N2O) Wah-Wah & Instant Psychedelic Breakthrough");
            var soloN2o = new PharmacologyState();
            soloN2o.InhaleNitrous(1.0f);
            AlteredStateSnapshot n10 = default, n60 = default;
            for (int i = 1; i <= 65; i++)
            {
                var snap = soloN2o.Step(1f);
                if (i == 10) n10 = snap;
                if (i == 60) n60 = snap;
            }
            Assert(n10.NitrousWahWah > 0.70f && !n60.IsActive, "Solo N2O peaks fast with strong wah-wah and clears by 60s");

            var blast = new PharmacologyState();
            blast.IngestLsd(100f);
            for (int i = 0; i < 440; i++) blast.Step(1f);
            blast.InhaleNitrous(1.0f);
            AlteredStateSnapshot b10 = default;
            for (int i = 0; i < 10; i++) b10 = blast.Step(1f);
            Assert(b10.VisionLoss > 0.65f && b10.FractalRecursion > 0.85f && b10.GeometryOev > 0.90f,
                $"LSD + N2O triggers instant cosmic fractal breakthrough (VisionLoss={b10.VisionLoss:0.00})");
        }

        private static void TestExtremeDoseVisionLossAndFractals()
        {
            Console.WriteLine("\n[8] Sub-300ug Texture-Only Fractals vs Extreme 300ug Vision Loss");
            var sub = new PharmacologyState();
            sub.IngestLsd(200f);
            AlteredStateSnapshot subPeak = default;
            for (int i = 0; i < 460; i++) subPeak = sub.Step(1f);
            Assert(subPeak.VisionLoss < 0.01f && subPeak.FractalRecursion > 0.65f && subPeak.VortexTwist > 0.75f,
                $"200ug LSD keeps VisionLoss=0 (texture-only fractals, frac={subPeak.FractalRecursion:0.00})");

            var extreme = new PharmacologyState();
            extreme.IngestLsd(300f);
            AlteredStateSnapshot peak = default;
            for (int i = 0; i < 460; i++) peak = extreme.Step(1f);
            Assert(peak.VisionLoss > 0.25f && peak.VortexTwist > 1.15f && peak.FractalRecursion > 0.85f && peak.GeometryOev > 1.0f,
                $"300ug LSD induces extreme vision fade into pure 960x540 fractals (VisionLoss={peak.VisionLoss:0.00})");
        }

        private static void TestFixationAndAudioSynesthesia()
        {
            Console.WriteLine("\n[9] Stare-Fixation Amplification & Audio-Reactive Synesthesia");
            var baseState = new PharmacologyState();
            baseState.IngestLsd(100f);
            for (int i = 0; i < 460; i++) baseState.Step(1f);

            var baseSnap = baseState.Step(1f, 1f, fixation: 0f, audioPulse: 0f);
            var fixSnap = baseState.Step(1f, 1f, fixation: 1f, audioPulse: 0f);
            var synSnap = baseState.Step(1f, 1f, fixation: 1f, audioPulse: 1f);

            Assert(fixSnap.SurfaceFlow > baseSnap.SurfaceFlow * 1.25f && fixSnap.VortexTwist > baseSnap.VortexTwist * 1.15f,
                "Holding gaze steady deepens surface melting, vortex twist, and fractals");
            Assert(synSnap.ColorSaturation > fixSnap.ColorSaturation && synSnap.GeometryOev > fixSnap.GeometryOev,
                "Audio synesthesia pulse boosts colors & fractal intensity");
            Assert(!float.IsNaN(synSnap.VisionLoss) && !float.IsInfinity(synSnap.VortexTwist),
                "All parameters remain strictly finite");
        }

        private static void TestLiveFractalModesMorphingAndPerformance()
        {
            Console.WriteLine("\n[10] Live Real-Time 960x540 HD Mathematical Fractals & Speed");
            const int w = 960;
            const int h = 540;
            byte[] bufA = new byte[w * h * 4];
            byte[] bufB = new byte[w * h * 4];

            foreach (FractalMode mode in Enum.GetValues(typeof(FractalMode)))
            {
                var p = new FractalParams
                {
                    Time = 2.5f,
                    Intensity = 1.0f,
                    Breakthrough = mode == FractalMode.BreakthroughHybrid ? 0.75f : 0f,
                    Symmetry = mode == FractalMode.BreakthroughHybrid ? 0.8f : 0.25f,
                    AudioPulse = 0.35f,
                    ShroomMix = mode == FractalMode.ShroomOrganic ? 1f : 0f,
                    Mode = mode
                };
                FractalMath.RenderFractalRgba32(bufA, w, h, p);

                long sumLum = 0;
                long sumAlpha = 0;
                byte minR = 255, maxR = 0;
                for (int i = 0; i < bufA.Length; i += 4)
                {
                    byte r = bufA[i];
                    byte g = bufA[i + 1];
                    byte b = bufA[i + 2];
                    byte a = bufA[i + 3];
                    sumLum += r + g + b;
                    sumAlpha += a;
                    if (r < minR) minR = r;
                    if (r > maxR) maxR = r;
                }

                double avgAlpha = sumAlpha / (double)(w * h);
                Assert(sumLum > 10000 && avgAlpha > 5.0 && (maxR - minR) > 40,
                    $"FractalMode.{mode} renders rich non-blank mathematical detail (avgAlpha={avgAlpha:0.1}, spanR={maxR - minR})");
            }

            // Real-time morphing check (t=1.0 vs t=4.2)
            var p1 = new FractalParams { Time = 1.0f, Intensity = 1.0f, Mode = FractalMode.KalisetLsd };
            var p2 = new FractalParams { Time = 4.2f, Intensity = 1.0f, Mode = FractalMode.KalisetLsd };
            FractalMath.RenderFractalRgba32(bufA, w, h, p1);
            FractalMath.RenderFractalRgba32(bufB, w, h, p2);
            long diff = 0;
            for (int i = 0; i < bufA.Length; i += 4)
                diff += Math.Abs(bufA[i] - bufB[i]) + Math.Abs(bufA[i + 3] - bufB[i + 3]);
            double meanDiff = diff / (double)(w * h);
            Assert(meanDiff > 8.0, $"Live Kaliset fractal morphs significantly over time (meanDiff={meanDiff:0.1})");

            // Breakthrough opacity vs subtle OEV
            FractalMath.RenderFractalRgba32(bufA, w, h, new FractalParams { Time = 2f, Intensity = 0.8f, Breakthrough = 0f, Mode = FractalMode.KalisetLsd });
            FractalMath.RenderFractalRgba32(bufB, w, h, new FractalParams { Time = 2f, Intensity = 1.2f, Breakthrough = 0.85f, Mode = FractalMode.BreakthroughHybrid });
            long alphaOev = 0, alphaBt = 0;
            for (int i = 3; i < bufA.Length; i += 4) { alphaOev += bufA[i]; alphaBt += bufB[i]; }
            Assert(alphaBt > alphaOev * 1.6, "Breakthrough raises fractal opacity dramatically over normal OEV");

            // Performance benchmark at 960x540 HD
            var sw = Stopwatch.StartNew();
            FractalMath.RenderFractalRgba32(bufA, w, h, new FractalParams { Time = 3.1f, Intensity = 1.1f, Mode = FractalMode.BreakthroughHybrid });
            sw.Stop();
            Assert(sw.Elapsed.TotalMilliseconds < 120.0, $"960x540 HD BreakthroughHybrid frame renders fast ({sw.Elapsed.TotalMilliseconds:0.1} ms < 120 ms)");

            // Seamless 256x256 3D surface DetailAlbedo + DetailNormal map tests
            const int ts = 256;
            byte[] detAlb = new byte[ts * ts * 4];
            byte[] detNrm = new byte[ts * ts * 4];
            float[] scratch = new float[ts * ts];

            // 1) Neutral (128,128,128) at strength = 0
            FractalMath.RenderTileableDetailRgba32(detAlb, detNrm, ts, 2.0f, 0f, 0f, 0f, 0, scratch);
            Assert(detAlb[0] == 128 && detAlb[1] == 128 && detAlb[2] == 128 && detNrm[2] == 255,
                "Tileable DetailAlbedo is neutral (128,128,128) and normal flat (128,128,255) at strength=0");

            // 2) Seamlessness, rich albedo variance, valid tangent-space normals, and fast timing at strength = 1
            var swTile = Stopwatch.StartNew();
            FractalMath.RenderTileableDetailRgba32(detAlb, detNrm, ts, 3.5f, 1.0f, 0.1f, 0.3f, 0, scratch);
            swTile.Stop();

            int maxWrapSymDelta = 0;
            long sumAdjacentEdgeDelta = 0;
            for (int y = 0; y < ts; y++)
            {
                int i0 = (y * ts + 0) * 4;
                int i1 = (y * ts + 1) * 4;
                int iLast = (y * ts + (ts - 1)) * 4;
                int symD = Math.Abs(detAlb[i1] - detAlb[iLast]);
                if (symD > maxWrapSymDelta) maxWrapSymDelta = symD;
                sumAdjacentEdgeDelta += Math.Abs(detAlb[i0] - detAlb[iLast]);
            }
            for (int x = 0; x < ts; x++)
            {
                int i0 = (0 * ts + x) * 4;
                int i1 = (1 * ts + x) * 4;
                int iLast = ((ts - 1) * ts + x) * 4;
                int symD = Math.Abs(detAlb[i1] - detAlb[iLast]);
                if (symD > maxWrapSymDelta) maxWrapSymDelta = symD;
                sumAdjacentEdgeDelta += Math.Abs(detAlb[i0] - detAlb[iLast]);
            }
            double avgEdgeDelta = sumAdjacentEdgeDelta / (double)(ts * 2);

            byte minDetR = 255, maxDetR = 0, minNrmZ = 255;
            for (int i = 0; i < detAlb.Length; i += 4)
            {
                if (detAlb[i] < minDetR) minDetR = detAlb[i];
                if (detAlb[i] > maxDetR) maxDetR = detAlb[i];
                if (detNrm[i + 2] < minNrmZ) minNrmZ = detNrm[i + 2];
            }

            Assert(maxWrapSymDelta <= 2 && avgEdgeDelta < 10.0,
                $"256x256 DetailAlbedo tile is seamless across wrap boundaries (symDelta={maxWrapSymDelta}, avgAdjDelta={avgEdgeDelta:0.1})");
            Assert((maxDetR - minDetR) > 60 && minNrmZ >= 128,
                $"256x256 DetailAlbedo has vivid contrast ({maxDetR - minDetR}) and valid tangent-space normals (minZ={minNrmZ})");
            Assert(swTile.Elapsed.TotalMilliseconds < 45.0,
                $"256x256 tileable surface fractal+normal renders fast ({swTile.Elapsed.TotalMilliseconds:0.1} ms < 45 ms)");
        }

        private static void TestDelayedSurfaceFractalRampAndOverlay()
        {
            Console.WriteLine("\n[9b] Delayed Surface Fractal Ramp-In & Transparent Filament Overlay");
            var s = new PharmacologyState();
            s.IngestLsd(100f);

            AlteredStateSnapshot at60 = default, at160 = default, at250 = default, at480 = default;
            for (int sec = 1; sec <= 480; sec++)
            {
                var snap = s.Step(1f);
                if (sec == 60) at60 = snap;
                if (sec == 160) at160 = snap;
                if (sec == 250) at250 = snap;
                if (sec == 480) at480 = snap;
            }

            float f60 = PharmacologyState.ComputeSurfaceFractalStrength(at60, 1.0f);
            float f160 = PharmacologyState.ComputeSurfaceFractalStrength(at160, 1.0f);
            float f250 = PharmacologyState.ComputeSurfaceFractalStrength(at250, 1.0f);
            float f480 = PharmacologyState.ComputeSurfaceFractalStrength(at480, 1.0f);

            Assert(f60 == 0f, $"100ug Onset (60s) has strictly 0 surface fractals ({f60:0.000})");
            Assert(f160 == 0f, $"100ug early Come-up (160s) has 0 surface fractals ({f160:0.000})");
            Assert(f480 >= 0.14f && f480 <= 0.30f && f480 > f250, $"100ug Peak (480s) stays gentle (~17-25%, {f250:0.000} -> {f480:0.000})");

            float MeasurePeak(float ug)
            {
                var p = new PharmacologyState();
                p.IngestLsd(ug);
                AlteredStateSnapshot snap = default;
                for (int sec = 1; sec <= 480; sec++) snap = p.Step(1f);
                return PharmacologyState.ComputeSurfaceFractalStrength(snap, 1.0f);
            }

            float f150Peak = MeasurePeak(150f);
            float f250Peak = MeasurePeak(250f);
            float f350Peak = MeasurePeak(350f);
            float f450Peak = MeasurePeak(450f);

            Assert(f150Peak >= 0.24f && f150Peak <= 0.38f, $"150ug Peak gives light ~30% fractals ({f150Peak:0.000})");
            Assert(f250Peak >= 0.44f && f350Peak >= 0.78f && f350Peak <= 1.02f, $"200-400ug band produces balanced mid-strong fractals ({f250Peak:0.000} .. {f350Peak:0.000})");
            Assert(f450Peak >= 1.15f, $"400+ug dose escalates into extreme full chaos ({f450Peak:0.000})");

            const int ts = 256;
            byte[] detAlb = new byte[ts * ts * 4];
            byte[] detNrm = new byte[ts * ts * 4];
            byte[] ovAlb = new byte[ts * ts * 4];
            byte[] ovAlbMild = new byte[ts * ts * 4];
            float[] scratch = new float[ts * ts];

            FractalMath.RenderTileableDetailRgba32(detAlb, detNrm, ts, 2.0f, 0f, 0f, 0f, 0, scratch, ovAlb);
            byte maxZeroAlpha = 0;
            for (int i = 3; i < ovAlb.Length; i += 4)
                if (ovAlb[i] > maxZeroAlpha) maxZeroAlpha = ovAlb[i];
            Assert(maxZeroAlpha == 0, "Overlay RGBA is 100% transparent at strength=0");

            FractalMath.RenderTileableDetailRgba32(detAlb, detNrm, ts, 3.2f, 0.30f, 0.1f, 0.0f, 0, scratch, ovAlbMild);
            FractalMath.RenderTileableDetailRgba32(detAlb, detNrm, ts, 3.2f, 0.90f, 0.1f, 0.2f, 0, scratch, ovAlb);
            byte minOvAlpha = 255, maxOvAlpha = 0, maxMildAlpha = 0;
            int maxAlphaWrapDelta = 0;
            for (int i = 3; i < ovAlb.Length; i += 4)
            {
                if (ovAlb[i] < minOvAlpha) minOvAlpha = ovAlb[i];
                if (ovAlb[i] > maxOvAlpha) maxOvAlpha = ovAlb[i];
                if (ovAlbMild[i] > maxMildAlpha) maxMildAlpha = ovAlbMild[i];
            }
            for (int y = 0; y < ts; y++)
            {
                int d = Math.Abs(ovAlb[(y * ts + 1) * 4 + 3] - ovAlb[(y * ts + (ts - 1)) * 4 + 3]);
                if (d > maxAlphaWrapDelta) maxAlphaWrapDelta = d;
            }
            Assert(minOvAlpha == 0 && maxMildAlpha <= 38 && maxOvAlpha >= 70 && maxOvAlpha <= 115 && maxAlphaWrapDelta <= 2,
                $"Overlay has transparent valleys + gentle low-dose tint & calibrated high-dose alpha (mild<={maxMildAlpha}, high={maxOvAlpha}, wrapDelta={maxAlphaWrapDelta})");
        }

        private static void TestRarePoiLootDistribution12Items()
        {
            Console.WriteLine("\n[10] Rare 12-Item POI Loot Distribution");
            int poisWithLoot = 0;
            int[] counts = new int[12];
            int[] weights = { 20, 16, 14, 8, 7, 5, 3, 10, 6, 5, 2, 4 };

            for (int i = 0; i < 4000; i++)
            {
                uint seed = PharmacologyState.ComputePoiSeed(1984, i % 12, i * 3, 0, i * 7);
                int n = PharmacologyState.DeterminePoiStashCount(seed, 1.0f);
                if (n > 0)
                {
                    poisWithLoot++;
                    int idx = PharmacologyState.PickWeightedIndex(PharmacologyState.MixHash(seed, 401u), weights);
                    counts[idx]++;
                }
            }

            float rate = poisWithLoot / 4000f;
            Assert(rate > 0.18f && rate < 0.26f, $"POI stash rate is balanced & rare (~22%, measured {rate * 100f:0.1}%)");
            Assert(counts[0] > counts[8] && counts[7] > counts[10] && counts[10] > 0 && counts[11] > 0,
                $"12-item rarity pyramid preserved (Bud:{counts[0]}, Shrooms:{counts[7]}, Coke:{counts[8]}, Meth:{counts[10]}, N2O:{counts[11]})");

            int crateHits1x = 0, crateHits3x = 0;
            int[] kitCounts = new int[4];
            int singleModeCount = 0;
            for (int i = 0; i < 4000; i++)
            {
                float r = (i + 0.5f) / 4000f;
                if (PharmacologyState.ShouldSpawnPsychedelicCrate(r, 1.0f)) crateHits1x++;
                if (PharmacologyState.ShouldSpawnPsychedelicCrate(r, 3.0f)) crateHits3x++;

                int mode = PharmacologyState.PickKitOrSingleMode(PharmacologyState.MixHash((uint)i, 0xCAFEu), 0.50f);
                if (mode < 0) singleModeCount++;
                else kitCounts[mode]++;
            }
            float crateRate1x = crateHits1x / 4000f;
            float crateRate3x = crateHits3x / 4000f;
            Assert(crateRate1x > 0.05f && crateRate1x < 0.08f && crateRate3x > 0.17f && crateRate3x < 0.22f,
                $"Crate/box psychedelic chance calibrated (1x={crateRate1x * 100f:0.1}%, 3x={crateRate3x * 100f:0.1}%)");
            Assert(singleModeCount > 1500 && kitCounts.All(c => c > 350),
                $"Kit vs multi-qty crate split covers all 4 kits (single={singleModeCount}, kits={string.Join("/", kitCounts)})");
        }

        private static string FindGameDir()
        {
            string env = Environment.GetEnvironmentVariable("TLD_DIR");
            if (!string.IsNullOrWhiteSpace(env) && Directory.Exists(env)) return env;
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "TheLongDrive_Data", "Managed", "Assembly-CSharp.dll")))
                    return dir.FullName;
                dir = dir.Parent;
            }
            string[] candidates =
            {
                @"C:\Program Files (x86)\Steam\steamapps\common\The Long Drive",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share", "Steam", "steamapps", "common", "The Long Drive")
            };
            return candidates.FirstOrDefault(Directory.Exists) ?? candidates[0];
        }

        private static void TestHarmonyTargetsAgainstAssemblyCSharp()
        {
            Console.WriteLine("\n[11] Mono.Cecil Harmony & Reflection Verification against Assembly-CSharp.dll");
            string dllPath = Path.Combine(FindGameDir(), "TheLongDrive_Data", "Managed", "Assembly-CSharp.dll");
            Assert(File.Exists(dllPath), "Assembly-CSharp.dll exists");
            if (!File.Exists(dllPath)) return;

            using var asm = AssemblyDefinition.ReadAssembly(dllPath);
            var mod = asm.MainModule;

            CheckMethod(mod, "itemdatabase", "Awake", 0);
            CheckMethod(mod, "fpscontroller", "usePickedUpStuff", 2);
            CheckMethod(mod, "fpscontroller", "SetAllCamFov", 0);
            CheckMethod(mod, "fpscontroller", "Drop", 1);
            CheckMethod(mod, "poiScript", "ItemSpawn", 0);
            CheckMethod(mod, "spawnInBoxScript", "Spawn", 0);
            CheckMethod(mod, "tosaveitemscript", "FStart", 0);
            CheckMethod(mod, "napszakvaltakozas", "FixedUpdate", 0);
            CheckMethod(mod, "mainscript", "SetCursorVisible", 1);
            var setCursor = mod.GetType("mainscript")?.Methods.FirstOrDefault(m => m.Name == "SetCursorVisible" && m.Parameters.Count == 1);
            Assert(setCursor != null && setCursor.Parameters[0].Name == "_state", "mainscript.SetCursorVisible param name is '_state'");
            CheckMethod(mod, "mainscript", "SomeInputSelected", 0);
            CheckMethod(mod, "mainscript", "SomeMenuOpen", 0);
            CheckMethod(mod, "mainscript", "PressedEscape", 2);

            var fps = mod.GetType("fpscontroller");
            Assert(fps != null && fps.Fields.Any(f => f.Name == "smokeCharged"), "fpscontroller.smokeCharged field exists");
            Assert(fps != null && fps.Fields.Any(f => f.Name == "TAudioListener"), "fpscontroller.TAudioListener field exists");
            Assert(fps != null && fps.Fields.Any(f => f.Name == "Bpickedup"), "fpscontroller.Bpickedup field exists");
            Assert(fps != null && fps.Fields.Any(f => f.Name == "throwForce"), "fpscontroller.throwForce field exists");
            Assert(fps != null && fps.Fields.Any(f => f.Name == "releasedF"), "fpscontroller.releasedF field exists");
            Assert(fps != null && fps.Fields.Any(f => f.Name == "FdefMaxSpeed"), "fpscontroller.FdefMaxSpeed field exists");

            CheckField(mod, "menuhandler", "s");
            CheckField(mod, "menuhandler", "currentMainMap");
            CheckField(mod, "mapSettingScript", "terrainGen");
            CheckField(mod, "terrainGenScript", "terrains");
            CheckField(mod, "terrainGenScript", "tileSize");
            CheckField(mod, "terrainGenScript", "isDistantTerrain");
            CheckField(mod, "newTerrainTileScript", "mf");
            CheckField(mod, "newTerrainTileScript", "mr");
            CheckField(mod, "partconditionscript", "renderers");
            Assert(mod.GetType("carscript") != null, "Type carscript exists");
        }

        private static void CheckField(ModuleDefinition mod, string typeName, string fieldName)
        {
            var t = mod.GetType(typeName);
            bool ok = t != null && t.Fields.Any(f => f.Name == fieldName);
            Assert(ok, $"Field {typeName}.{fieldName} exists");
        }

        private static void CheckMethod(ModuleDefinition mod, string typeName, string methodName, int paramCount)
        {
            var t = mod.GetType(typeName);
            bool ok = t != null && t.Methods.Any(m => m.Name == methodName && m.Parameters.Count == paramCount);
            Assert(ok, $"Target {typeName}.{methodName}({paramCount} args) exists");
        }
    }
}
