using System;
using System.Threading.Tasks;

namespace TLDPsychedelics
{
    public enum FractalMode
    {
        KalisetLsd = 0,
        JuliaMorph = 1,
        ShroomOrganic = 2,
        BreakthroughHybrid = 3
    }

    public struct FractalParams
    {
        public float Time;
        public float Intensity;    // 0..1.6
        public float Breakthrough; // 0..0.96
        public float Symmetry;     // 0..1.0
        public float AudioPulse;   // 0..1.0
        public float ShroomMix;    // 0..1.0
        public FractalMode Mode;
    }

    /// Pure Unity-free real-time mathematical fractal generator (multi-threaded, zero-alloc per frame).
    /// Produces genuine Kaliset sacred architecture, morphing Julia seahorse/dendrite fractals,
    /// and organic Burning-Ship/Kaliset mycelial veins across the full 16:9 viewport (NO cheap circles).
    public static class FractalMath
    {
        private const float TwoPi = 6.2831853f;

        public static void RenderFractalRgba32(byte[] rgbaOut, int width, int height, FractalParams p, int maxThreads = 0)
        {
            if (rgbaOut == null || width <= 0 || height <= 0 || rgbaOut.Length < width * height * 4)
                return;

            int threads = maxThreads > 0
                ? maxThreads
                : Math.Max(2, Math.Min(6, Environment.ProcessorCount - 1));

            float t = p.Time;
            float intensity = Clamp(p.Intensity, 0f, 1.6f);
            float breakthrough = Clamp(p.Breakthrough, 0f, 0.96f);
            float sym = Clamp(p.Symmetry, 0f, 1f);
            float audio = Clamp(p.AudioPulse, 0f, 1f);
            float shroomMix = Clamp(p.ShroomMix, 0f, 1f);

            float aspect = width / (float)height;
            float invW = 1f / width;
            float invH = 1f / height;

            // Continuous organic zoom + slow global rotation (no jarring jumps)
            float baseZoom = p.Mode == FractalMode.JuliaMorph ? 2.35f : 1.75f;
            float zoom = baseZoom * (1f - 0.14f * (float)Math.Sin(t * 0.23f) - audio * 0.08f);
            float rotAngle = t * 0.065f + 0.18f * (float)Math.Sin(t * 0.11f);
            float cosR = (float)Math.Cos(rotAngle);
            float sinR = (float)Math.Sin(rotAngle);

            // Live morphing manifold parameters
            float kaliCx = 0.765f + 0.085f * (float)Math.Sin(t * 0.17f) + audio * 0.018f;
            float kaliCy = 0.642f + 0.075f * (float)Math.Cos(t * 0.13f + 0.9f);

            float juliaAng = t * 0.21f;
            float juliaCx = 0.7885f * (float)Math.Cos(juliaAng);
            float juliaCy = 0.7885f * (float)Math.Sin(juliaAng);

            float shroomCx = -0.58f + 0.16f * (float)Math.Sin(t * 0.14f);
            float shroomCy = 0.42f + 0.14f * (float)Math.Cos(t * 0.19f);

            // Dihedral symmetry folding strength (active gently above 0.15)
            float foldBlend = sym > 0.15f ? Clamp((sym - 0.15f) * 1.18f, 0f, 0.92f) : 0f;
            int folds = breakthrough > 0.35f ? 8 : 6;
            float sector = TwoPi / folds;
            float halfSector = sector * 0.5f;

            float colorPhase = t * 0.055f + audio * 0.08f;

            var opts = new ParallelOptions { MaxDegreeOfParallelism = threads };
            Parallel.For(0, height, opts, y =>
            {
                float ny = (y + 0.5f) * invH - 0.5f;
                int rowOff = y * width * 4;

                for (int x = 0; x < width; x++)
                {
                    float nx = ((x + 0.5f) * invW - 0.5f) * aspect;

                    // Global smooth rotation + zoom
                    float rx = (nx * cosR - ny * sinR) * zoom;
                    float ry = (nx * sinR + ny * cosR) * zoom;

                    // Optional smooth dihedral kaleidoscope fold at high doses / breakthrough
                    if (foldBlend > 0.01f)
                    {
                        float r = (float)Math.Sqrt(rx * rx + ry * ry);
                        float a = (float)Math.Atan2(ry, rx);
                        float fa = ModPositive(a, sector);
                        if (fa > halfSector) fa = sector - fa;
                        float fx = r * (float)Math.Cos(fa);
                        float fy = r * (float)Math.Sin(fa);
                        rx = rx + (fx - rx) * foldBlend;
                        ry = ry + (fy - ry) * foldBlend;
                    }

                    float ridge;
                    float colorKey;

                    switch (p.Mode)
                    {
                        case FractalMode.JuliaMorph:
                            EvalJulia(rx, ry, juliaCx, juliaCy, out ridge, out colorKey);
                            break;

                        case FractalMode.ShroomOrganic:
                            EvalShroomOrganic(rx, ry, shroomCx, shroomCy, kaliCx, kaliCy, out ridge, out colorKey);
                            break;

                        case FractalMode.BreakthroughHybrid:
                            EvalKaliset(rx * 0.92f, ry * 0.92f, kaliCx, kaliCy, out float kRidge, out float kKey);
                            EvalJulia(rx * 1.15f, ry * 1.15f, juliaCx, juliaCy, out float jRidge, out float jKey);
                            ridge = Clamp(kRidge * 0.68f + jRidge * 0.62f, 0f, 1.35f);
                            colorKey = kKey * 0.60f + jKey * 0.40f;
                            break;

                        default: // KalisetLsd
                            EvalKaliset(rx, ry, kaliCx, kaliCy, out ridge, out colorKey);
                            break;
                    }

                    // IQ Cosine Iridescent Palette
                    SamplePsychedelicPalette(colorKey * 0.85f + colorPhase, shroomMix, out float cr, out float cg, out float cb);

                    // Boost vibrant filament luminance while keeping dark void rich & deep during breakthrough
                    float fil = Clamp(ridge, 0f, 1.25f);
                    float bgGlow = breakthrough * 0.14f;
                    float lum = Clamp(fil * (0.85f + breakthrough * 0.45f) + bgGlow, 0f, 1f);

                    float outR = Clamp(cr * lum + breakthrough * 0.03f, 0f, 1f);
                    float outG = Clamp(cg * lum + breakthrough * 0.015f, 0f, 1f);
                    float outB = Clamp(cb * lum + breakthrough * 0.07f, 0f, 1f);

                    // Structure-driven alpha (NO cheap circular mask):
                    // Normal trip -> only bright fractal filaments show over reality; Breakthrough -> cosmic sky fills in
                    float ridgeAlpha = Clamp(fil * fil * fil * (0.36f + intensity * 0.38f), 0f, 0.94f);
                    float alpha = Clamp(Math.Max(ridgeAlpha, breakthrough * (0.42f + fil * 0.58f)), 0f, 0.98f);

                    int idx = rowOff + x * 4;
                    rgbaOut[idx + 0] = (byte)(outR * 255f);
                    rgbaOut[idx + 1] = (byte)(outG * 255f);
                    rgbaOut[idx + 2] = (byte)(outB * 255f);
                    rgbaOut[idx + 3] = (byte)(alpha * 255f);
                }
            });
        }

        /// Kali's folded circle-inversion fractal (13 iterations, fast rational falloff for 960x540 HD).
        private static void EvalKaliset(float x, float y, float cx, float cy, out float ridge, out float colorKey)
        {
            float zx = x;
            float zy = y;
            float prevX = zx;
            float prevY = zy;
            float trapMin = 10f;
            float deltaAccum = 0f;
            float magAccum = 0f;

            const int iters = 13;
            for (int i = 0; i < iters; i++)
            {
                zx = zx < 0f ? -zx : zx;
                zy = zy < 0f ? -zy : zy;
                float mag2 = zx * zx + zy * zy + 0.00018f;
                float inv = 1f / mag2;
                zx = zx * inv - cx;
                zy = zy * inv - cy;

                float dx = zx - prevX;
                float dy = zy - prevY;
                float d2 = dx * dx + dy * dy;
                float m2 = zx * zx + zy * zy;

                float ax = zx < 0f ? -zx : zx;
                float ay = zy < 0f ? -zy : zy;
                float axisDist = ax < ay ? ax : ay;
                if (axisDist < trapMin) trapMin = axisDist;

                deltaAccum += 1f / (1f + d2 * 2.4f);
                magAccum += 1f / (1f + m2 * 3.2f);

                prevX = zx;
                prevY = zy;
            }

            float avgDelta = deltaAccum / iters;
            float avgMag = magAccum / iters;
            float trapGlow = 1f / (1f + trapMin * trapMin * 65f);

            ridge = Clamp(avgDelta * 1.65f + trapGlow * 0.55f - 0.14f, 0f, 1.35f);
            colorKey = avgMag * 2.4f + avgDelta * 1.3f + trapMin * 1.6f;
        }

        /// Live morphing Julia Set (z -> z^2 + c(t), 24 iterations) with smooth escape-time & orbit-trap tendrils.
        private static void EvalJulia(float x, float y, float cx, float cy, out float ridge, out float colorKey)
        {
            float zx = x;
            float zy = y;
            float trapMin2 = 100f;
            float mag2 = 0f;
            int iter = 0;
            const int maxIter = 24;

            while (iter < maxIter)
            {
                float x2 = zx * zx;
                float y2 = zy * zy;
                mag2 = x2 + y2;
                if (mag2 > 16f) break;

                if (mag2 < trapMin2) trapMin2 = mag2;

                zy = 2f * zx * zy + cy;
                zx = x2 - y2 + cx;
                iter++;
            }

            if (iter < maxIter)
            {
                float smooth = iter + 1f - (float)(Math.Log(Math.Log(Math.Max(1.02f, mag2)) * 0.5f) / 0.693147f);
                float boundary = Clamp(smooth / maxIter, 0f, 1f);
                float filament = (float)Math.Pow(0.5f + 0.5f * (float)Math.Cos(smooth * 1.85f), 2.4f);
                ridge = Clamp(boundary * 1.15f + filament * 0.45f, 0f, 1.30f);
                colorKey = smooth * 0.14f;
            }
            else
            {
                float trapMin = (float)Math.Sqrt(trapMin2);
                float interior = 1f / (1f + trapMin2 * 14f);
                ridge = Clamp(interior * 0.80f, 0f, 1.0f);
                colorKey = trapMin * 1.9f + 0.45f;
            }
        }

        /// Organic Burning-Ship + Kaliset hybrid for psilocybin shrooms (living botanical/mycelial tendrils).
        private static void EvalShroomOrganic(
            float x, float y, float sx, float sy, float kx, float ky, out float ridge, out float colorKey)
        {
            // 1. Burning ship fold (18 iterations)
            float bx = x * 1.05f;
            float by = y * 1.05f;
            float bMag2 = 0f;
            float bTrap = 10f;
            int bIter = 0;
            const int maxB = 18;
            while (bIter < maxB)
            {
                float ax = bx < 0f ? -bx : bx;
                float ay = by < 0f ? -by : by;
                float x2 = ax * ax;
                float y2 = ay * ay;
                bMag2 = x2 + y2;
                if (bMag2 > 14f) break;
                if (ax < bTrap) bTrap = ax;
                by = 2f * ax * ay + sy;
                bx = x2 - y2 + sx;
                bIter++;
            }

            float shipGlow = bIter < maxB
                ? Clamp(bIter / (float)maxB * 1.25f, 0f, 1.1f)
                : (float)Math.Exp(-bTrap * 6.0f) * 0.72f;

            // 2. Soft Kaliset organic filigree overlay
            EvalKaliset(x * 0.78f, y * 0.78f, kx * 0.94f, ky * 1.04f, out float kRidge, out float kKey);

            ridge = Clamp(shipGlow * 0.58f + kRidge * 0.65f, 0f, 1.30f);
            colorKey = kKey * 0.55f + (bIter * 0.08f) + bTrap * 0.8f;
        }

        /// Inigo Quilez cosine iridescent palette blended smoothly between Electric LSD and Organic Shrooms.
        private static void SamplePsychedelicPalette(float t, float shroomMix, out float r, out float g, out float b)
        {
            // Electric LSD palette: sapphire, violet, cyan, gold
            float lr = 0.52f + 0.48f * (float)Math.Cos(TwoPi * (t + 0.00f));
            float lg = 0.46f + 0.46f * (float)Math.Cos(TwoPi * (t + 0.33f));
            float lb = 0.58f + 0.42f * (float)Math.Cos(TwoPi * (t + 0.67f));

            if (shroomMix <= 0.01f)
            {
                r = lr; g = lg; b = lb;
                return;
            }

            // Organic Shroom palette: bioluminescent emerald, amber-gold, warm magenta
            float sr = 0.50f + 0.46f * (float)Math.Cos(TwoPi * (t + 0.12f));
            float sg = 0.54f + 0.44f * (float)Math.Cos(TwoPi * (t + 0.42f));
            float sb = 0.38f + 0.44f * (float)Math.Cos(TwoPi * (t + 0.78f));

            r = lr + (sr - lr) * shroomMix;
            g = lg + (sg - lg) * shroomMix;
            b = lb + (sb - lb) * shroomMix;
        }

        /// Generates a 100% seamless tileable DetailAlbedoMap (neutral-centered around 128 for Unity _DETAIL_MULX2),
        /// tangent-space DetailNormalMap (3D fractal relief), and optional alpha-cutout OverlayAlbedoMap for custom shaders & terrain.
        public static void RenderTileableDetailRgba32(
            byte[] albedoRgbaOut, byte[] normalRgbaOut, int size,
            float time, float strength, float shroomMix, float audioPulse,
            int maxThreads = 0, float[] heightScratch = null, byte[] overlayRgbaOut = null)
        {
            if (albedoRgbaOut == null || normalRgbaOut == null || size <= 2) return;
            int total = size * size;
            if (albedoRgbaOut.Length < total * 4 || normalRgbaOut.Length < total * 4) return;
            bool hasOverlay = overlayRgbaOut != null && overlayRgbaOut.Length >= total * 4;

            strength = Clamp(strength, 0f, 1.5f);
            shroomMix = Clamp(shroomMix, 0f, 1f);
            audioPulse = Clamp(audioPulse, 0f, 1f);

            // Fast zero-strength neutral fill (128,128,128,255 albedo + flat (128,128,255,255) normal + transparent overlay)
            if (strength <= 0.005f)
            {
                for (int i = 0; i < total * 4; i += 4)
                {
                    albedoRgbaOut[i + 0] = 128;
                    albedoRgbaOut[i + 1] = 128;
                    albedoRgbaOut[i + 2] = 128;
                    albedoRgbaOut[i + 3] = 255;

                    normalRgbaOut[i + 0] = 128;
                    normalRgbaOut[i + 1] = 128;
                    normalRgbaOut[i + 2] = 255;
                    normalRgbaOut[i + 3] = 255;

                    if (hasOverlay)
                    {
                        overlayRgbaOut[i + 0] = 128;
                        overlayRgbaOut[i + 1] = 128;
                        overlayRgbaOut[i + 2] = 128;
                        overlayRgbaOut[i + 3] = 0;
                    }
                }
                return;
            }

            float[] heights = (heightScratch != null && heightScratch.Length >= total)
                ? heightScratch
                : new float[total];

            int threads = maxThreads > 0
                ? maxThreads
                : Math.Max(2, Math.Min(6, Environment.ProcessorCount - 1));

            float invSize = 1f / size;
            float kaliCx = 0.765f + 0.085f * (float)Math.Sin(time * 0.17f) + audioPulse * 0.016f;
            float kaliCy = 0.642f + 0.075f * (float)Math.Cos(time * 0.13f + 0.9f);
            float juliaAng = time * 0.21f;
            float juliaCx = 0.7885f * (float)Math.Cos(juliaAng);
            float juliaCy = 0.7885f * (float)Math.Sin(juliaAng);
            float colorPhase = time * 0.055f + audioPulse * 0.08f;

            var opts = new ParallelOptions { MaxDegreeOfParallelism = threads };

            // Pass A: Compute seamless C^inf periodic fractal albedo & scalar height field
            Parallel.For(0, size, opts, y =>
            {
                float v = y * invSize;
                float fy = 0.88f * (float)Math.Cos(v * TwoPi) + 0.14f * (float)Math.Cos(v * TwoPi * 2f);
                int rowOff = y * size;

                for (int x = 0; x < size; x++)
                {
                    float u = x * invSize;
                    float fx = 0.88f * (float)Math.Cos(u * TwoPi) + 0.14f * (float)Math.Cos(u * TwoPi * 2f);

                    EvalKaliset(fx, fy, kaliCx, kaliCy, out float kRidge, out float kKey);
                    EvalJulia(fx * 1.18f, fy * 1.18f, juliaCx, juliaCy, out float jRidge, out float jKey);

                    float ridge = Clamp(kRidge * 0.68f + jRidge * 0.48f, 0f, 1.35f);
                    float ridgeNorm = Clamp((ridge - 0.42f) * 1.38f, 0f, 1f);
                    float key = kKey * 0.62f + jKey * 0.38f;
                    heights[rowOff + x] = ridge;

                    SamplePsychedelicPalette(key * 0.85f + colorPhase, shroomMix, out float cr, out float cg, out float cb);

                    // Desaturated warm harmonic shimmer at 100-200ug ("not overly acid"), full vivid contrast at 200-400+ug.
                    float acidSat = Clamp(0.28f + (strength - 0.15f) * 0.70f, 0.26f, 1.0f);
                    float lum = cr * 0.30f + cg * 0.52f + cb * 0.18f;
                    float mr = Clamp(lum * 1.06f + (cr - lum * 1.06f) * acidSat, 0f, 1f);
                    float mg = Clamp(lum * 0.96f + (cg - lum * 0.96f) * acidSat, 0f, 1f);
                    float mb = Clamp(lum * 0.90f + (cb - lum * 0.90f) * acidSat, 0f, 1f);

                    // Unity _DETAIL_MULX2 multiplies surface albedo by (2 * detailAlbedo), so 0.5 = neutral!
                    float modWeight = Clamp(strength * 0.78f * (0.20f + ridgeNorm * 0.80f), 0f, 0.96f);
                    float ar = Clamp(0.5f + (mr - 0.5f) * modWeight, 0.06f, 0.96f);
                    float ag = Clamp(0.5f + (mg - 0.5f) * modWeight, 0.06f, 0.96f);
                    float ab = Clamp(0.5f + (mb - 0.5f) * modWeight, 0.06f, 0.96f);

                    int idx = (rowOff + x) * 4;
                    albedoRgbaOut[idx + 0] = (byte)(ar * 255f);
                    albedoRgbaOut[idx + 1] = (byte)(ag * 255f);
                    albedoRgbaOut[idx + 2] = (byte)(ab * 255f);
                    albedoRgbaOut[idx + 3] = 255;

                    if (hasOverlay)
                    {
                        // Calibrated overlay matching _DETAIL_MULX2 subtlety: transparent valleys, crisp vein tinting.
                        float vein = ridgeNorm * ridgeNorm;
                        float ovAlpha = Clamp(vein * strength * 0.38f, 0f, 0.58f);
                        overlayRgbaOut[idx + 0] = (byte)(mr * 255f);
                        overlayRgbaOut[idx + 1] = (byte)(mg * 255f);
                        overlayRgbaOut[idx + 2] = (byte)(mb * 255f);
                        overlayRgbaOut[idx + 3] = (byte)(ovAlpha * 255f);
                    }
                }
            });

            // Pass B: Compute seamless tangent-space normal map from wrapped height gradients
            float bumpAmp = Clamp(strength * 2.8f, 0.2f, 4.2f);
            Parallel.For(0, size, opts, y =>
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                int row = y * size;
                int rowM = ym * size;
                int rowP = yp * size;

                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;

                    float dhdx = (heights[row + xp] - heights[row + xm]) * bumpAmp;
                    float dhdy = (heights[rowP + x] - heights[rowM + x]) * bumpAmp;

                    float nx = -dhdx;
                    float ny = -dhdy;
                    float nz = 1.0f;
                    float invLen = 1f / (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                    nx *= invLen;
                    ny *= invLen;
                    nz *= invLen;

                    int idx = (row + x) * 4;
                    normalRgbaOut[idx + 0] = (byte)(Clamp(nx * 0.5f + 0.5f, 0f, 1f) * 255f);
                    normalRgbaOut[idx + 1] = (byte)(Clamp(ny * 0.5f + 0.5f, 0f, 1f) * 255f);
                    normalRgbaOut[idx + 2] = (byte)(Clamp(nz * 0.5f + 0.5f, 0.5f, 1f) * 255f);
                    normalRgbaOut[idx + 3] = 255;
                }
            });
        }

        private static float ModPositive(float a, float m)
        {
            float r = a % m;
            return r < 0f ? r + m : r;
        }

        private static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
    }
}
