using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>
    /// Sintetizador de sonidos originales. Genera en tiempo real todos los efectos y la música del capítulo,
    /// así el proyecto no depende de archivos externos ni deja referencias rotas.
    /// Si existe un AudioClip en Resources/ElUltimoTurno/Audio/&lt;nombre&gt;, el AudioManager lo usa en su lugar.
    /// </summary>
    public static partial class ProcAudio
    {
        public const int SR = 22050;
        const float TAU = Mathf.PI * 2f;
        static System.Random rng = new System.Random(17);

        public static readonly string[] All =
        {
            "rain", "wind", "hum", "drone", "music_menu", "music_tension", "music_chase",
            "step0", "step1", "step2", "step3", "step_out0", "step_out1", "step_obs",
            "door_open", "door_close", "door_slam", "door_locked", "phone_ring", "breath", "heartbeat",
            "whisper0", "whisper1", "whisper2", "name_call", "tape", "phone_voice", "growl", "scream", "stinger",
            "bang", "knock", "clatter", "ui_click", "ui_hover", "beep", "error", "success", "pickup", "paper",
            "flash_click", "tv_static", "thunder", "drawer", "unlock", "chains", "squeak", "radio"
        };

        // ------------------------------------------------------------------ utilidades
        static float Rnd() { return (float)(rng.NextDouble() * 2.0 - 1.0); }
        static float R01() { return (float)rng.NextDouble(); }
        static float[] Buf(float sec) { return new float[Mathf.Max(32, (int)(sec * SR))]; }
        static float LPa(float fc) { return 1f - Mathf.Exp(-TAU * fc / SR); }
        static float Saw(float ph) { ph = ph - Mathf.Floor(ph); return ph * 2f - 1f; }

        class SVF
        {
            float low, band, f, q;
            public SVF(float fc, float Q) { Set(fc, Q); }
            public void Set(float fc, float Q)
            {
                fc = Mathf.Clamp(fc, 20f, SR / 6.5f);
                f = 2f * Mathf.Sin(Mathf.PI * fc / SR);
                q = 1f / Mathf.Max(0.5f, Q);
            }
            public float BP(float x)
            {
                low += f * band;
                float high = x - low - q * band;
                band += f * high;
                return band;
            }
        }

        static void Normalize(float[] d, float peak)
        {
            float m = 0.0001f;
            for (int i = 0; i < d.Length; i++) { float a = Mathf.Abs(d[i]); if (a > m) m = a; }
            float k = peak / m;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }

        static float[] Loop(float[] d, float fadeSec)
        {
            int f = Mathf.Min((int)(fadeSec * SR), d.Length / 3);
            int n = d.Length - f;
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = d[i];
            for (int i = 0; i < f; i++)
            {
                float a = (float)i / f;
                o[i] = d[i] * a + d[n + i] * (1f - a);
            }
            return o;
        }

        static void Fade(float[] d, float inSec, float outSec)
        {
            int a = Mathf.Min(d.Length / 2, (int)(inSec * SR));
            int b = Mathf.Min(d.Length / 2, (int)(outSec * SR));
            for (int i = 0; i < a; i++) d[i] *= (float)i / a;
            for (int i = 0; i < b; i++) d[d.Length - 1 - i] *= (float)i / b;
        }

        static void AddAt(float[] d, float[] src, float atSec, float gain)
        {
            int o = (int)(atSec * SR);
            for (int i = 0; i < src.Length && o + i < d.Length; i++) if (o + i >= 0) d[o + i] += src[i] * gain;
        }

        static void Echo(float[] d, float delaySec, float gain)
        {
            int dl = (int)(delaySec * SR);
            for (int i = d.Length - 1; i >= dl; i--) d[i] += d[i - dl] * gain;
        }

        static void LowPass(float[] d, float fc)
        {
            float a = LPa(fc), y = 0f;
            for (int i = 0; i < d.Length; i++) { y += a * (d[i] - y); d[i] = y; }
        }

        static void HighPass(float[] d, float fc)
        {
            float a = LPa(fc), y = 0f;
            for (int i = 0; i < d.Length; i++) { y += a * (d[i] - y); d[i] = d[i] - y; }
        }

        // Voz formántica: sílabas con vocales aleatorias (suena a habla ininteligible; el texto va en subtítulos).
        static readonly float[,] Vowels = { { 800, 1200 }, { 500, 1800 }, { 320, 2300 }, { 500, 900 }, { 360, 800 } };

        static void Voice(float[] d, float t0, float t1, float f0, float amp)
        {
            var f1 = new SVF(700, 6); var f2 = new SVF(1200, 8);
            int i0 = (int)(t0 * SR), i1 = Mathf.Min(d.Length, (int)(t1 * SR));
            float ph = 0f;
            float sylStart = t0, sylLen = 0.12f + R01() * 0.16f;
            int v = rng.Next(5), vNext = rng.Next(5);
            for (int i = i0; i < i1; i++)
            {
                float t = (float)i / SR;
                if (t > sylStart + sylLen)
                {
                    sylStart = t;
                    sylLen = 0.11f + R01() * 0.17f;
                    v = vNext; vNext = rng.Next(5);
                    if (R01() < 0.18f) sylLen += 0.08f; // pausa entre palabras
                }
                float sx = (t - sylStart) / sylLen;
                float k = Mathf.Clamp01(sx);
                float fa = Mathf.Lerp(Vowels[v, 0], Vowels[vNext, 0], k * k);
                float fb = Mathf.Lerp(Vowels[v, 1], Vowels[vNext, 1], k * k);
                f1.Set(fa, 7); f2.Set(fb, 9);
                float prog = (t - t0) / Mathf.Max(0.1f, t1 - t0);
                float pitch = f0 * (1.08f - 0.2f * prog) * (1f + 0.025f * Mathf.Sin(TAU * 5.5f * t)) * (1f + 0.04f * Mathf.Sin(TAU * 0.7f * t + 1f));
                ph += pitch / SR;
                float src = Saw(ph) * 0.6f + Rnd() * 0.08f;
                float env = Mathf.Clamp01(sx * 12f) * Mathf.Clamp01((1f - sx) * 7f);
                if (sx > 0.85f) env *= 0.3f;
                float cons = sx < 0.08f && R01() < 0.9f ? Rnd() * 0.25f : 0f;
                float s = (f1.BP(src) * 1.0f + f2.BP(src) * 0.6f) * env + cons;
                float edge = Mathf.Clamp01((t - t0) * 20f) * Mathf.Clamp01((t1 - t) * 20f);
                d[i] += s * amp * edge;
            }
        }

        // ------------------------------------------------------------------ generadores
        public static AudioClip Generate(string name)
        {
            rng = new System.Random(Hash(name));
            float[] d;
            switch (name)
            {
                case "rain": d = Rain(); break;
                case "wind": d = Wind(); break;
                case "hum": d = Hum(); break;
                case "drone": d = Drone(16f, 0.45f); break;
                case "music_menu": d = MenuMusic(); break;
                case "music_tension": d = Tension(); break;
                case "music_chase": d = Chase(); break;
                case "step0": d = Step(0); break;
                case "step1": d = Step(1); break;
                case "step2": d = Step(2); break;
                case "step3": d = Step(3); break;
                case "step_out0": d = StepOut(); break;
                case "step_out1": d = StepOut(); break;
                case "step_obs": d = StepObs(); break;
                case "door_open": d = DoorOpen(); break;
                case "door_close": d = DoorClose(); break;
                case "door_slam": d = DoorSlam(); break;
                case "door_locked": d = DoorLocked(); break;
                case "phone_ring": d = PhoneRing(); break;
                case "breath": d = Breath(); break;
                case "heartbeat": d = Heartbeat(); break;
                case "whisper0": case "whisper1": case "whisper2": d = Whisper(); break;
                case "name_call": d = NameCall(); break;
                case "tape": d = Tape(); break;
                case "phone_voice": d = PhoneVoice(); break;
                case "growl": d = Growl(); break;
                case "scream": d = Scream(); break;
                case "stinger": d = Stinger(); break;
                case "bang": d = Bang(); break;
                case "knock": d = Knock(); break;
                case "clatter": d = Clatter(); break;
                case "ui_click": d = Tone(0.07f, 1800f, 90f, 0.6f, true); break;
                case "ui_hover": d = Tone(0.05f, 2600f, 120f, 0.35f, false); break;
                case "beep": d = Beep(); break;
                case "error": d = ErrorBuzz(); break;
                case "success": d = Success(); break;
                case "pickup": d = Rustle(0.35f, 0.7f); break;
                case "paper": d = Rustle(0.6f, 0.6f); break;
                case "flash_click": d = FlashClick(); break;
                case "tv_static": d = TvStatic(); break;
                case "thunder": d = Thunder(); break;
                case "drawer": d = Drawer(); break;
                case "unlock": d = Unlock(); break;
                case "chains": d = Chains(); break;
                case "squeak": d = Squeak(); break;
                case "radio": d = Radio(); break;
                default: d = GenerateCh2(name); break;
            }
            var clip = AudioClip.Create("eut_" + name, d.Length, 1, SR, false);
            clip.SetData(d, 0);
            return clip;
        }

        static int Hash(string s)
        {
            unchecked
            {
                int h = 23;
                for (int i = 0; i < s.Length; i++) h = h * 31 + s[i];
                return h & 0x7fffffff;
            }
        }

        static float[] Rain()
        {
            var d = Buf(9f);
            float l1 = 0, l2 = 0, a1 = LPa(5200), a2 = LPa(450);
            for (int i = 0; i < d.Length; i++)
            {
                float w = Rnd();
                l1 += a1 * (w - l1); l2 += a2 * (w - l2);
                d[i] = (l1 - l2) * 0.55f + l2 * 0.35f;
            }
            int drops = 1100, len = (int)(0.014f * SR);
            for (int k = 0; k < drops; k++)
            {
                int pos = rng.Next(d.Length - len);
                float amp = 0.05f + R01() * 0.3f, fr = 1800f + R01() * 3500f;
                for (int j = 0; j < len; j++) { float t = (float)j / SR; d[pos + j] += amp * Mathf.Sin(TAU * fr * t) * Mathf.Exp(-t * 380f); }
            }
            Normalize(d, 0.5f);
            return Loop(d, 1f);
        }

        static float[] Wind()
        {
            var d = Buf(11.5f);
            float lp = 0, a = LPa(520);
            var wh = new SVF(400, 8);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR, w = Rnd();
                lp += a * (w - lp);
                float amp = 0.3f + Mathf.PerlinNoise(t * 0.35f, 3.3f) * 1.3f;
                wh.Set(330f + 260f * Mathf.PerlinNoise(t * 0.22f, 7.1f), 9f);
                float whistle = wh.BP(w) * 0.22f * Mathf.PerlinNoise(t * 0.5f, 1.7f);
                d[i] = lp * amp + whistle;
            }
            Normalize(d, 0.5f);
            return Loop(d, 1.5f);
        }

        static float[] Hum()
        {
            var d = Buf(4f);
            float lp = 0, a = LPa(300);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float buzz = Mathf.Sign(Mathf.Sin(TAU * 100f * t));
                lp += a * (buzz - lp);
                d[i] = Mathf.Sin(TAU * 100f * t) * 0.3f + Mathf.Sin(TAU * 200f * t) * 0.12f + Mathf.Sin(TAU * 300f * t) * 0.07f + lp * 0.12f + Rnd() * 0.015f;
            }
            Normalize(d, 0.3f);
            return d;
        }

        static float[] Drone(float sec, float peak)
        {
            var d = Buf(sec + 2f);
            float lp = 0, a = LPa(160);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float lfo = 0.6f + 0.4f * Mathf.Sin(TAU * t / 9f);
                lp += a * (Rnd() - lp);
                d[i] = Mathf.Sin(TAU * 55f * t) * 0.5f
                     + Mathf.Sin(TAU * 58.27f * t) * 0.32f * lfo
                     + Mathf.Sin(TAU * 82.41f * t) * 0.22f
                     + Mathf.Sin(TAU * 110f * t) * 0.1f * (0.5f + 0.5f * Mathf.Sin(TAU * t / 5.3f))
                     + Mathf.Sin(TAU * 233.08f * t) * 0.04f * Mathf.PerlinNoise(t * 0.3f, 0.5f)
                     + lp * 2.2f * Mathf.PerlinNoise(t * 0.15f, 9f);
            }
            Normalize(d, peak);
            return Loop(d, 2f);
        }

        static float[] MenuMusic()
        {
            var d = Drone(24f, 0.3f);
            float[] times = { 0f, 3f, 6.5f, 9f, 13f, 16f, 19.5f };
            float[] freqs = { 220f, 261.63f, 329.63f, 311.13f, 220f, 207.65f, 246.94f };
            var pluck = new float[(int)(3.2f * SR)];
            for (int n = 0; n < times.Length; n++)
            {
                for (int i = 0; i < pluck.Length; i++)
                {
                    float t = (float)i / SR, f = freqs[n];
                    pluck[i] = (Mathf.Sin(TAU * f * t) + 0.4f * Mathf.Sin(TAU * 2f * f * t) + 0.12f * Mathf.Sin(TAU * 3.01f * f * t)) * Mathf.Exp(-t * 2.1f) * Mathf.Clamp01(t * 200f);
                }
                AddAt(d, pluck, times[n], 0.12f);
                AddAt(d, pluck, times[n] + 0.37f, 0.05f);
                AddAt(d, pluck, times[n] + 0.74f, 0.022f);
            }
            Normalize(d, 0.5f);
            return d;
        }

        static float[] Tension()
        {
            var d = Buf(13f);
            float lp = 0, a = LPa(120);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float bt = t % 0.9f;
                float beat = Mathf.Sin(TAU * 48f * bt) * Mathf.Exp(-bt * 10f) + 0.6f * (bt > 0.25f ? Mathf.Sin(TAU * 44f * (bt - 0.25f)) * Mathf.Exp(-(bt - 0.25f) * 12f) : 0f);
                lp += a * (Rnd() - lp);
                d[i] = beat * 0.5f
                     + Mathf.Sin(TAU * 1760f * t * (1f + 0.004f * Mathf.Sin(TAU * 5f * t))) * 0.025f
                     + (Mathf.Sin(TAU * 466.16f * t) + Mathf.Sin(TAU * 493.88f * t)) * 0.03f * (0.5f + 0.5f * Mathf.Sin(TAU * 0.2f * t))
                     + lp * 1.5f;
            }
            Normalize(d, 0.5f);
            return Loop(d, 1f);
        }

        static float[] Chase()
        {
            var d = Buf(8f);
            float ph = 0, lp = 0, a = LPa(1800);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float bt = t % 0.4f;
                if (bt < 1f / SR) ph = 0f;
                float kf = 45f + 95f * Mathf.Exp(-bt * 30f);
                ph += kf / SR;
                float kick = Mathf.Sin(TAU * ph) * Mathf.Exp(-bt * 11f);
                float str = (Saw(110f * t) + Saw(116.5f * t) + Saw(155.5f * t)) * 0.15f * (0.6f + 0.4f * Mathf.Sin(TAU * 8f * t));
                lp += a * (str - lp);
                float hat = (bt > 0.2f && bt < 0.24f) ? Rnd() * Mathf.Exp(-(bt - 0.2f) * 90f) * 0.25f : 0f;
                d[i] = kick * 0.75f + lp * 0.9f + hat;
            }
            Normalize(d, 0.6f);
            return d;
        }

        static float[] Step(int v)
        {
            var d = Buf(0.22f);
            float lp = 0, a = LPa(800f + v * 170f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                lp += a * (Rnd() - lp);
                float scuff = t > 0.05f && t < 0.15f ? Rnd() * 0.06f * Mathf.Exp(-(t - 0.05f) * 30f) : 0f;
                d[i] = lp * 2.2f * Mathf.Exp(-t * 32f) + Mathf.Sin(TAU * (68f + v * 9f) * t) * 0.5f * Mathf.Exp(-t * 38f) + scuff;
            }
            Normalize(d, 0.6f);
            return d;
        }

        static float[] StepOut()
        {
            var d = Buf(0.25f);
            for (int k = 0; k < 14; k++)
            {
                int p = rng.Next(d.Length / 2);
                for (int j = 0; j < 60 && p + j < d.Length; j++) d[p + j] += Rnd() * Mathf.Exp(-j / 12f) * 0.5f;
            }
            for (int i = 0; i < d.Length; i++) { float t = (float)i / SR; d[i] *= Mathf.Exp(-t * 9f); d[i] += Mathf.Sin(TAU * 60f * t) * 0.2f * Mathf.Exp(-t * 30f); }
            LowPass(d, 2600f);
            Normalize(d, 0.5f);
            return d;
        }

        static float[] StepObs()
        {
            var d = Buf(0.5f);
            float lp = 0, a = LPa(380);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                lp += a * (Rnd() - lp);
                d[i] = Mathf.Sin(TAU * 46f * t) * Mathf.Exp(-t * 13f) + lp * 3f * Mathf.Exp(-t * 9f);
            }
            Normalize(d, 0.8f);
            return d;
        }

        static float[] DoorOpen()
        {
            var d = Buf(1.45f);
            var bp = new SVF(1100, 4);
            float ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float click = t < 0.04f ? (Rnd() * 0.6f + Mathf.Sin(TAU * 2400f * t) * 0.4f) * Mathf.Exp(-t * 150f) : 0f;
                float creak = 0f;
                if (t > 0.15f && t < 1.35f)
                {
                    float x = (t - 0.15f) / 1.2f;
                    float f = 170f + 150f * Mathf.PerlinNoise(t * 3f, 2f) + Rnd() * 12f;
                    ph += f / SR;
                    float stick = Mathf.PerlinNoise(t * 14f, 5f);
                    creak = bp.BP(Saw(ph)) * Mathf.Sin(Mathf.PI * x) * (0.4f + stick);
                }
                d[i] = click + creak * 0.9f;
            }
            Normalize(d, 0.6f);
            return d;
        }

        static float[] DoorClose()
        {
            var d = Buf(0.7f);
            float lp = 0, a = LPa(1200);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                lp += a * (Rnd() - lp);
                float latch = t > 0.08f && t < 0.11f ? Rnd() * Mathf.Exp(-(t - 0.08f) * 200f) * 0.4f : 0f;
                d[i] = Mathf.Sin(TAU * 90f * t) * Mathf.Exp(-t * 18f) * 0.8f + lp * 1.5f * Mathf.Exp(-t * 30f) + latch;
            }
            Normalize(d, 0.65f);
            return d;
        }

        static float[] DoorSlam()
        {
            var d = Buf(1.9f);
            float l1 = 0, a1 = LPa(2000), l2 = 0, a2 = LPa(550);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR, w = Rnd();
                l1 += a1 * (w - l1); l2 += a2 * (w - l2);
                d[i] = l1 * 2f * Mathf.Exp(-t * 9f) + Mathf.Sin(TAU * 52f * t) * 0.9f * Mathf.Exp(-t * 5f) + l2 * 1.2f * Mathf.Exp(-t * 2.4f);
            }
            Echo(d, 0.11f, 0.3f);
            Normalize(d, 0.95f);
            return d;
        }

        static float[] Metal(float sec, float decay)
        {
            var d = Buf(sec);
            float[] fr = { 900f, 1430f, 2210f, 3170f };
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR, s = 0f;
                for (int k = 0; k < fr.Length; k++) s += Mathf.Sin(TAU * fr[k] * t) * Mathf.Exp(-t * (decay + k * 8f)) / (k + 1);
                d[i] = s + (t < 0.005f ? Rnd() * 0.6f : 0f);
            }
            return d;
        }

        static float[] DoorLocked()
        {
            var d = Buf(0.6f);
            var m = Metal(0.15f, 45f);
            AddAt(d, m, 0f, 1f); AddAt(d, m, 0.14f, 0.8f); AddAt(d, m, 0.27f, 0.6f);
            Normalize(d, 0.6f);
            return d;
        }

        static float[] PhoneRing()
        {
            var d = Buf(4f);
            float[] fr = { 1180f, 1610f, 2450f };
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                if (t > 1.9f) { d[i] = 0f; continue; }
                float st = t % 0.05f, s = 0f;
                for (int k = 0; k < fr.Length; k++) s += Mathf.Sin(TAU * fr[k] * t) * Mathf.Exp(-st * (30f + k * 15f)) / (k + 1);
                d[i] = s * Mathf.Clamp01(t * 50f) * Mathf.Clamp01((1.9f - t) * 30f);
            }
            Normalize(d, 0.55f);
            return d;
        }

        static float[] Breath()
        {
            var d = Buf(3.2f);
            var bp = new SVF(900, 2);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR, w = Rnd(), s = 0f;
                if (t < 1.1f) { float x = t / 1.1f; bp.Set(800f + 600f * x, 2f); s = bp.BP(w) * Mathf.Sin(Mathf.PI * x) * 0.5f; }
                else if (t > 1.3f && t < 2.8f) { float x = (t - 1.3f) / 1.5f; bp.Set(700f - 250f * x, 1.6f); s = bp.BP(w) * Mathf.Sin(Mathf.PI * x) * 0.75f; }
                else bp.BP(0f);
                d[i] = s;
            }
            Normalize(d, 0.5f);
            return d;
        }

        static float[] Heartbeat()
        {
            var d = Buf(1f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float lub = Mathf.Sin(TAU * 46f * t) * Mathf.Exp(-t * 16f);
                float t2 = t - 0.27f;
                float dub = t2 > 0 ? Mathf.Sin(TAU * 52f * t2) * Mathf.Exp(-t2 * 20f) * 0.7f : 0f;
                d[i] = (lub + dub) * Mathf.Clamp01(t * 300f);
            }
            Normalize(d, 0.8f);
            return d;
        }

        static float[] Whisper()
        {
            var d = Buf(2.6f);
            var bp = new SVF(2500, 3);
            float lp = 0, a = LPa(1400);
            float sylStart = 0.15f, sylLen = 0.18f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                if (t > sylStart + sylLen) { sylStart = t + R01() * 0.08f; sylLen = 0.12f + R01() * 0.15f; bp.Set(1500f + R01() * 2000f, 3f); }
                float x = (t - sylStart) / sylLen;
                float env = (x >= 0f && x <= 1f) ? Mathf.Sin(Mathf.PI * x) : 0f;
                float w = Rnd();
                lp += a * (w - lp);
                d[i] = (bp.BP(w - lp) * 1.2f + (w - lp) * 0.15f) * env;
            }
            Fade(d, 0.2f, 0.4f);
            Echo(d, 0.19f, 0.35f);
            Normalize(d, 0.55f);
            return d;
        }

        static float[] NameCall()
        {
            var d = Buf(3.4f);
            Voice(d, 0.2f, 0.75f, 150f, 1f);
            Voice(d, 0.85f, 1.45f, 135f, 1f);
            Voice(d, 2.1f, 2.9f, 128f, 0.5f);
            LowPass(d, 2400f);
            Echo(d, 0.23f, 0.45f);
            Echo(d, 0.47f, 0.25f);
            Fade(d, 0.05f, 0.3f);
            Normalize(d, 0.75f);
            return d;
        }

        static float[] Tape()
        {
            var d = Buf(21.5f);
            foreach (var l in StoryText.Tape) if (l.voice) Voice(d, l.t0, l.t1, 215f, 0.9f);
            float lp = 0, a = LPa(3200);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float wow = 1f + 0.06f * Mathf.Sin(TAU * 0.8f * t);
                float hiss = Rnd() * 0.07f;
                float motor = Mathf.Sin(TAU * 50f * t) * 0.02f;
                float x = d[i] * wow;
                lp += a * (x - lp);
                float cut = (t > 19.65f && t < 21.3f) ? Rnd() * 0.35f * Mathf.Exp(-(t - 19.65f) * 1.5f) : 0f;
                float click = (t < 0.04f || (t > 19.6f && t < 19.64f)) ? Rnd() * 0.6f : 0f;
                d[i] = lp + hiss + motor + cut + click;
            }
            HighPass(d, 220f);
            Normalize(d, 0.75f);
            return d;
        }

        static float[] PhoneVoice()
        {
            var d = Buf(11.8f);
            foreach (var l in StoryText.Phone) if (l.voice) Voice(d, l.t0, l.t1, 118f, 0.9f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float stat = (t < 2.1f || t > 9.9f) ? Rnd() * 0.3f : Rnd() * 0.05f;
                float crackle = R01() < 0.0015f ? Rnd() * 0.7f : 0f;
                d[i] = d[i] + stat + crackle;
            }
            HighPass(d, 320f);
            LowPass(d, 3000f);
            Normalize(d, 0.7f);
            return d;
        }

        static float[] Growl()
        {
            var d = Buf(3.5f);
            var bp = new SVF(360, 5);
            float lp = 0, a = LPa(170);
            float next = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                lp += a * (Rnd() - lp);
                float pulse = 0f;
                if (t >= next) { pulse = 1f; next = t + 1f / (24f + R01() * 9f); }
                d[i] = lp * 3f * (0.6f + 0.4f * Mathf.Sin(TAU * 31f * t)) + bp.BP(pulse) * 1.6f + Mathf.Sin(TAU * 41f * t) * 0.25f;
            }
            Normalize(d, 0.6f);
            return Loop(d, 0.5f);
        }

        static float[] Scream()
        {
            var d = Buf(2.1f);
            float ph = 0, lp = 0, a = LPa(3500);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float f = 420f + 1000f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.6f)) * (1f + 0.04f * Mathf.Sin(TAU * 7f * t));
                ph += f / SR;
                float s = Saw(ph) + Saw(ph * 1.5f) * 0.4f + Rnd() * 0.5f;
                lp += a * (s - lp);
                float env = Mathf.Clamp01(t * 20f) * Mathf.Exp(-t * 1.4f);
                d[i] = (float)System.Math.Tanh(lp * 3f) * env;
            }
            Normalize(d, 0.9f);
            return d;
        }

        static float[] Stinger()
        {
            var d = Buf(2.4f);
            float lp = 0, a = LPa(5000);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float vib = 1f + 0.015f * Mathf.Sin(TAU * 6.5f * t);
                float s = (Saw(1046f * vib * t) + Saw(1108f * vib * t) + Saw(1174f * vib * t)) * 0.3f;
                lp += a * (s - lp);
                d[i] = lp * Mathf.Clamp01(t * 50f) * Mathf.Exp(-t * 1.4f) + Mathf.Sin(TAU * 44f * t) * Mathf.Exp(-t * 3f) * 0.9f;
            }
            Normalize(d, 0.9f);
            return d;
        }

        static float[] Bang()
        {
            var d = Buf(1.3f);
            float lp = 0, a = LPa(900);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                lp += a * (Rnd() - lp);
                d[i] = lp * 2.5f * Mathf.Exp(-t * 13f) + Mathf.Sin(TAU * 68f * t) * Mathf.Exp(-t * 8f);
            }
            Echo(d, 0.13f, 0.3f);
            Normalize(d, 0.9f);
            return d;
        }

        static float[] Knock()
        {
            var d = Buf(2.2f);
            var k = Buf(0.3f);
            float lp = 0, a = LPa(1500);
            for (int i = 0; i < k.Length; i++)
            {
                float t = (float)i / SR;
                lp += a * (Rnd() - lp);
                k[i] = Mathf.Sin(TAU * 175f * t) * Mathf.Exp(-t * 34f) + lp * 2f * Mathf.Exp(-t * 60f);
            }
            AddAt(d, k, 0f, 1f); AddAt(d, k, 0.38f, 0.9f); AddAt(d, k, 0.76f, 1f);
            Echo(d, 0.09f, 0.25f);
            Normalize(d, 0.8f);
            return d;
        }

        static float[] Clatter()
        {
            var d = Buf(1.7f);
            float[] times = { 0f, 0.22f, 0.38f, 0.5f, 0.58f, 0.64f };
            float[] amps = { 1f, 0.6f, 0.45f, 0.3f, 0.2f, 0.12f };
            float[] fr = { 523f, 1187f, 1873f, 2711f, 3550f };
            for (int n = 0; n < times.Length; n++)
            {
                var hit = Buf(0.6f);
                for (int i = 0; i < hit.Length; i++)
                {
                    float t = (float)i / SR, s = 0f;
                    for (int k = 0; k < fr.Length; k++) s += Mathf.Sin(TAU * fr[k] * (1f + n * 0.01f) * t) * Mathf.Exp(-t * (8f + k * 3f)) / (k + 1);
                    hit[i] = s + (t < 0.004f ? Rnd() : 0f);
                }
                AddAt(d, hit, times[n], amps[n]);
            }
            Normalize(d, 0.7f);
            return d;
        }

        static float[] Tone(float sec, float f, float decay, float peak, bool click)
        {
            var d = Buf(sec);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                d[i] = Mathf.Sin(TAU * f * t) * Mathf.Exp(-t * decay) + (click && t < 0.003f ? Rnd() * 0.5f : 0f);
            }
            Normalize(d, peak);
            return d;
        }

        static float[] Beep()
        {
            var d = Buf(0.14f);
            for (int i = 0; i < d.Length; i++) { float t = (float)i / SR; d[i] = Mathf.Sin(TAU * 1250f * t) * Mathf.Clamp01(t * 300f) * Mathf.Clamp01((0.14f - t) * 80f); }
            Normalize(d, 0.45f);
            return d;
        }

        static float[] ErrorBuzz()
        {
            var d = Buf(0.45f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                bool on = t < 0.18f || (t > 0.24f && t < 0.42f);
                d[i] = on ? Mathf.Sign(Mathf.Sin(TAU * 140f * t)) * 0.5f : 0f;
            }
            LowPass(d, 1500f);
            Normalize(d, 0.5f);
            return d;
        }

        static float[] Success()
        {
            var d = Buf(0.9f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR, t2 = t - 0.1f, t3 = t - 0.28f;
                float clunk = Mathf.Sin(TAU * 120f * t) * Mathf.Exp(-t * 25f);
                float c1 = t2 > 0 ? Mathf.Sin(TAU * 880f * t2) * Mathf.Exp(-t2 * 6f) * 0.5f : 0f;
                float c2 = t3 > 0 ? Mathf.Sin(TAU * 1318.5f * t3) * Mathf.Exp(-t3 * 5f) * 0.45f : 0f;
                d[i] = clunk + c1 + c2;
            }
            Normalize(d, 0.55f);
            return d;
        }

        static float[] Rustle(float sec, float peak)
        {
            var d = Buf(sec);
            var bp = new SVF(3000, 1.5f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.PerlinNoise(t * 40f, 1f) * Mathf.Sin(Mathf.PI * t / sec);
                d[i] = bp.BP(Rnd()) * env;
            }
            Normalize(d, peak);
            return d;
        }

        static float[] FlashClick()
        {
            var d = Buf(0.09f);
            var m = Metal(0.03f, 120f);
            AddAt(d, m, 0f, 1f); AddAt(d, m, 0.045f, 0.6f);
            Normalize(d, 0.5f);
            return d;
        }

        static float[] TvStatic()
        {
            var d = Buf(3.3f);
            for (int i = 0; i < d.Length; i++) { float t = (float)i / SR; d[i] = Rnd() * 0.5f + Mathf.Sin(TAU * 60f * t) * 0.05f; }
            HighPass(d, 600f);
            Normalize(d, 0.45f);
            return Loop(d, 0.3f);
        }

        static float[] Thunder()
        {
            var d = Buf(6f);
            float l1 = 0, a1 = LPa(130), l2 = 0, a2 = LPa(3000);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR, w = Rnd();
                l1 += a1 * (w - l1); l2 += a2 * (w - l2);
                float crack = (w - l2) * Mathf.Exp(-t * 7f) * 0.5f;
                d[i] = crack + l1 * 6f * Mathf.Exp(-t * 0.55f) * (0.4f + Mathf.PerlinNoise(t * 3f, 4f)) * Mathf.Clamp01(t * 4f);
            }
            Normalize(d, 0.9f);
            return d;
        }

        static float[] Drawer()
        {
            var d = Buf(0.8f);
            float lp = 0, a = LPa(1300);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                lp += a * (Rnd() - lp);
                float slide = t < 0.6f ? lp * 2f * (0.4f + Mathf.PerlinNoise(t * 60f, 2f)) * Mathf.Sin(Mathf.PI * t / 0.6f) : 0f;
                float stop = t > 0.6f ? Mathf.Sin(TAU * 140f * (t - 0.6f)) * Mathf.Exp(-(t - 0.6f) * 30f) : 0f;
                d[i] = slide + stop;
            }
            Normalize(d, 0.55f);
            return d;
        }

        static float[] Unlock()
        {
            var d = Buf(0.55f);
            var m = Metal(0.12f, 60f);
            AddAt(d, m, 0f, 0.7f); AddAt(d, m, 0.13f, 1f);
            for (int i = 0; i < d.Length; i++) { float t = (float)i / SR - 0.13f; if (t > 0) d[i] += Mathf.Sin(TAU * 130f * t) * Mathf.Exp(-t * 30f) * 0.6f; }
            Normalize(d, 0.6f);
            return d;
        }

        static float[] Chains()
        {
            var d = Buf(1.3f);
            var m = Metal(0.1f, 50f);
            for (int k = 0; k < 16; k++) AddAt(d, m, R01() * 1.0f, 0.3f + R01() * 0.5f);
            Normalize(d, 0.6f);
            return d;
        }

        static float[] Squeak()
        {
            var d = Buf(1.7f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR, st = t % 0.42f;
                float f = 1400f + 300f * st / 0.42f;
                d[i] = st < 0.16f ? Mathf.Sin(TAU * f * t * (1f + 0.01f * Mathf.Sin(TAU * 30f * t))) * Mathf.Sin(Mathf.PI * st / 0.16f) : 0f;
            }
            Normalize(d, 0.35f);
            return d;
        }

        static float[] Radio()
        {
            var d = Buf(7f);
            float[] mel = { 392f, 349.2f, 329.6f, 293.7f, 329.6f, 261.6f, 293.7f, 246.9f };
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                int n = (int)(t / 0.6f) % mel.Length;
                float nt = t % 0.6f;
                float tune = Mathf.Sin(TAU * mel[n] * t) * Mathf.Exp(-nt * 2f) * (0.6f + 0.4f * Mathf.Sin(TAU * 6f * t));
                float fade = Mathf.PerlinNoise(t * 0.8f, 3f);
                d[i] = tune * 0.4f * fade + Rnd() * (0.35f - 0.25f * fade);
            }
            LowPass(d, 2600f);
            HighPass(d, 250f);
            Fade(d, 0.05f, 0.6f);
            Normalize(d, 0.6f);
            return d;
        }
    }
}
