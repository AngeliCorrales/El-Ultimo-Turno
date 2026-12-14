using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>
    /// Sonidos originales del Capítulo 2 (sintetizados en tiempo real, igual que los del Capítulo 1).
    /// Cualquiera puede sustituirse colocando un AudioClip con el mismo nombre en Resources/ElUltimoTurno/Audio.
    /// </summary>
    public static partial class ProcAudio
    {
        public static readonly string[] Ch2All =
        {
            "drone_ch2", "vent", "patients", "nurse_step", "nurse_hum", "nurse_breath", "nurse_scream",
            "nurse_voice0", "nurse_voice1", "nurse_voice2", "child_cry", "music_chase2", "music_tension2",
            "tape_intro", "tape_nurse", "tape_017a", "tape_017b", "pa_voice", "pa_power", "alarm", "spark",
            "breaker", "monitor_hum", "metal_door", "metal_slam", "door_bang", "bed_screech", "card_ok", "card_bad",
            "key_click", "power_on", "power_fail", "music_box", "whisper_017", "stinger2", "drip", "final_voice", "glass_knock"
        };

        static float[] GenerateCh2(string name)
        {
            switch (name)
            {
                case "drone_ch2": return DroneCh2();
                case "vent": return Vent();
                case "patients": return Patients();
                case "nurse_step": return NurseStep();
                case "nurse_hum": return NurseHum();
                case "nurse_breath": return NurseBreath();
                case "nurse_scream": return NurseScream();
                case "nurse_voice0": return Mimic(0);
                case "nurse_voice1": return Mimic(1);
                case "nurse_voice2": return Mimic(2);
                case "child_cry": return ChildCry();
                case "music_chase2": return Chase2();
                case "music_tension2": return Tension2();
                case "tape_intro": return TapeFrom(StoryText2.IntroTape, 14f, 150f, 0.05f);
                case "tape_nurse": return TapeFrom(StoryText2.NurseTape, 30f, 0f, 0.06f);
                case "tape_017a": return TapeFrom(StoryText2.Tape017A, 24f, 0f, 0.05f);
                case "tape_017b": return TapeFrom(StoryText2.Tape017B, 20f, 0f, 0.05f);
                case "pa_voice": return Megaphone(StoryText2.Speaker, 9f);
                case "pa_power": return Megaphone(StoryText2.PowerPA, 7f);
                case "final_voice": return FinalVoice();
                case "alarm": return Alarm();
                case "spark": return Spark();
                case "breaker": return Breaker();
                case "monitor_hum": return MonitorHum();
                case "metal_door": return MetalDoor();
                case "metal_slam": return MetalSlam();
                case "door_bang": return DoorBang();
                case "bed_screech": return BedScreech();
                case "card_ok": return TwoBeeps(1650f, 2200f);
                case "card_bad": return TwoBeeps(420f, 330f);
                case "key_click": return Tone(0.04f, 3200f, 160f, 0.35f, true);
                case "power_on": return PowerOn();
                case "power_fail": return PowerFail();
                case "music_box": return MusicBox();
                case "whisper_017": return Whisper();
                case "stinger2": return Stinger2();
                case "drip": return Drip();
                case "glass_knock": return GlassKnock();
            }
            return Buf(0.05f);
        }

        static float SpeakerPitch(string speaker)
        {
            switch (speaker)
            {
                case "Dr. Valdivia": return 112f;
                case "Enfermera": return 218f;
                case "Sujeto 017": return 128f;
                case "Altavoz": case "Megafonía": return 175f;
                default: return 160f;
            }
        }

        static float[] TapeFrom(TimedLine[] lines, float sec, float fixedPitch, float hissAmt)
        {
            var d = Buf(sec);
            foreach (var l in lines)
            {
                if (!l.voice) continue;
                float f0 = fixedPitch > 0f ? fixedPitch : SpeakerPitch(l.speaker);
                Voice(d, l.t0, l.t1, f0, l.speaker == "Sujeto 017" ? 0.6f : 0.9f);
                if (l.speaker == "Sujeto 017")
                {
                    // el 017 susurra: se mezcla ruido filtrado sobre su voz
                    float lp = 0f, a = LPa(2600f);
                    int i0 = (int)(l.t0 * SR), i1 = Mathf.Min(d.Length, (int)(l.t1 * SR));
                    for (int i = i0; i < i1; i++) { lp += a * (Rnd() - lp); d[i] += lp * 0.25f * Mathf.Abs(d[i]) * 3f; }
                }
            }
            float lp2 = 0, a2 = LPa(3000);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float wow = 1f + 0.05f * Mathf.Sin(TAU * 0.7f * t);
                lp2 += a2 * (d[i] * wow - lp2);
                float click = t < 0.04f || (t > sec - 0.5f && t < sec - 0.46f) ? Rnd() * 0.5f : 0f;
                d[i] = lp2 + Rnd() * hissAmt + Mathf.Sin(TAU * 50f * t) * 0.015f + click;
            }
            HighPass(d, 200f);
            Normalize(d, 0.75f);
            return d;
        }

        static float[] Megaphone(TimedLine[] lines, float sec)
        {
            var d = Buf(sec);
            foreach (var l in lines) if (l.voice) Voice(d, l.t0, l.t1, SpeakerPitch(l.speaker), 1f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float crackle = R01() < 0.002f ? Rnd() * 0.8f : 0f;
                d[i] = (float)System.Math.Tanh(d[i] * 2.5f) + Rnd() * (t < 1.4f ? 0.25f : 0.05f) + crackle;
            }
            HighPass(d, 450f);
            LowPass(d, 2600f);
            Echo(d, 0.21f, 0.4f);
            Echo(d, 0.43f, 0.22f);
            Normalize(d, 0.8f);
            return d;
        }

        static float[] FinalVoice()
        {
            var d = Buf(4.2f);
            Voice(d, 0.3f, 2.9f, 128f, 1f);
            Voice(d, 0.32f, 2.92f, 64f, 0.6f);
            LowPass(d, 2000f);
            Echo(d, 0.29f, 0.5f);
            Echo(d, 0.61f, 0.3f);
            Fade(d, 0.05f, 0.8f);
            Normalize(d, 0.85f);
            return d;
        }

        static float[] DroneCh2()
        {
            var d = Drone(18f, 0.4f);
            float ph = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                ph += (41.2f + 0.6f * Mathf.Sin(TAU * t / 7f)) / SR;
                d[i] = d[i] * 0.8f + Mathf.Sin(TAU * ph) * 0.18f + Mathf.Sin(TAU * 311.1f * t) * 0.015f * Mathf.PerlinNoise(t * 0.2f, 3f);
            }
            Normalize(d, 0.42f);
            return d;
        }

        static float[] Vent()
        {
            var d = Buf(8f);
            float lp = 0, a = LPa(700), lp2 = 0, a2 = LPa(140);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR, w = Rnd();
                lp += a * (w - lp); lp2 += a2 * (w - lp2);
                float rattle = Mathf.PerlinNoise(t * 3f, 2f) > 0.62f ? Mathf.Sign(Mathf.Sin(TAU * 31f * t)) * 0.05f * Mathf.PerlinNoise(t * 40f, 1f) : 0f;
                d[i] = lp * 0.6f + lp2 * 2.2f + Mathf.Sin(TAU * 58f * t) * 0.05f + rattle;
            }
            Normalize(d, 0.45f);
            return Loop(d, 1f);
        }

        static float[] Patients()
        {
            var d = Buf(14f);
            float[] starts = { 0.6f, 2.8f, 5.1f, 7.9f, 10.2f, 12.0f };
            float[] pitches = { 140f, 190f, 120f, 230f, 160f, 105f };
            for (int k = 0; k < starts.Length; k++) Voice(d, starts[k], starts[k] + 0.9f + R01() * 1.1f, pitches[k], 0.35f + R01() * 0.3f);
            // gemidos largos
            float ph = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.Max(0f, Mathf.Sin(TAU * t / 7f)) * Mathf.PerlinNoise(t * 0.5f, 4f);
                ph += (170f + 30f * Mathf.Sin(TAU * 0.3f * t)) / SR;
                d[i] += Mathf.Sin(TAU * ph) * 0.08f * env;
            }
            LowPass(d, 1500f);
            Echo(d, 0.37f, 0.45f);
            Echo(d, 0.71f, 0.3f);
            Normalize(d, 0.5f);
            return Loop(d, 1.5f);
        }

        static float[] NurseStep()
        {
            var d = Buf(0.35f);
            var m = Metal(0.06f, 90f);
            AddAt(d, m, 0f, 0.35f);
            float lp = 0, a = LPa(2400);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                lp += a * (Rnd() - lp);
                d[i] += Mathf.Sin(TAU * 820f * t) * Mathf.Exp(-t * 90f) * 0.8f + lp * 1.5f * Mathf.Exp(-t * 70f) + Mathf.Sin(TAU * 95f * t) * Mathf.Exp(-t * 40f) * 0.5f;
            }
            Echo(d, 0.09f, 0.3f);
            Normalize(d, 0.7f);
            return d;
        }

        static float[] NurseHum()
        {
            var d = Buf(9f);
            float[] mel = { 392f, 440f, 392f, 349.2f, 329.6f, 349.2f, 392f, 293.7f, 329.6f, 293.7f, 261.6f, 293.7f };
            float ph = 0f; var f1 = new SVF(350, 6); var f2 = new SVF(900, 6);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                int n = Mathf.Min(mel.Length - 1, (int)(t / 0.72f));
                float nt = t - n * 0.72f;
                float f = mel[n] * 0.5f * (1f + 0.012f * Mathf.Sin(TAU * 5f * t)) * (1f - 0.02f * Mathf.Clamp01(t / 9f));
                ph += f / SR;
                float src = Saw(ph) * 0.5f + Rnd() * 0.04f;
                float env = Mathf.Clamp01(nt * 8f) * Mathf.Clamp01((0.72f - nt) * 6f) * 0.8f + 0.2f;
                d[i] = (f1.BP(src) + f2.BP(src) * 0.4f) * env;
            }
            Echo(d, 0.27f, 0.4f);
            Fade(d, 0.4f, 0.8f);
            Normalize(d, 0.55f);
            return d;
        }

        static float[] NurseBreath()
        {
            var d = Buf(3.6f);
            var bp = new SVF(600, 3);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR, w = Rnd(), s = 0f;
                if (t < 1.4f) { float x = t / 1.4f; bp.Set(500f + 300f * x, 3f); s = bp.BP(w) * Mathf.Sin(Mathf.PI * x) * (0.6f + 0.4f * Mathf.PerlinNoise(t * 30f, 1f)); }
                else if (t > 1.6f && t < 3.3f) { float x = (t - 1.6f) / 1.7f; bp.Set(420f - 120f * x, 2.5f); s = bp.BP(w) * Mathf.Sin(Mathf.PI * x) * 0.9f * (0.5f + 0.5f * Mathf.PerlinNoise(t * 45f, 3f)); }
                else bp.BP(0f);
                d[i] = s + (s != 0f ? Mathf.Sin(TAU * 70f * t) * 0.05f * Mathf.Abs(s) * 8f : 0f);
            }
            Normalize(d, 0.55f);
            return d;
        }

        static float[] NurseScream()
        {
            var d = Buf(2.2f);
            float ph = 0, ph2 = 0, lp = 0, a = LPa(4200);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float f = 620f + 900f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.8f)) * (1f + 0.06f * Mathf.Sin(TAU * 11f * t));
                ph += f / SR; ph2 += f * 1.007f / SR;
                float s = Saw(ph) + Saw(ph2) * 0.8f + Rnd() * 0.6f;
                lp += a * (s - lp);
                float env = Mathf.Clamp01(t * 25f) * Mathf.Exp(-t * 1.2f);
                d[i] = (float)System.Math.Tanh(lp * 3.5f) * env;
            }
            Echo(d, 0.17f, 0.3f);
            Normalize(d, 0.92f);
            return d;
        }

        static float[] Mimic(int v)
        {
            // 0: «¿hola...?» (voz de mujer) · 1: «ayúdame» (voz de niña) · 2: llamada por tu nombre (voz conocida)
            var d = Buf(v == 2 ? 3.2f : 2.6f);
            if (v == 0) { Voice(d, 0.2f, 0.8f, 230f, 1f); Voice(d, 1.3f, 1.9f, 215f, 0.7f); }
            else if (v == 1) { Voice(d, 0.2f, 1.2f, 330f, 1f); Voice(d, 1.5f, 2.2f, 315f, 0.6f); }
            else { Voice(d, 0.2f, 0.75f, 175f, 1f); Voice(d, 0.85f, 1.5f, 160f, 1f); Voice(d, 2.0f, 2.8f, 150f, 0.5f); }
            for (int i = 0; i < d.Length; i++) { float t = (float)i / SR; d[i] *= 1f + 0.3f * Mathf.Sin(TAU * 7f * t + v); }
            LowPass(d, 2600f);
            Echo(d, 0.25f, 0.45f);
            Fade(d, 0.05f, 0.4f);
            Normalize(d, 0.7f);
            return d;
        }

        static float[] ChildCry()
        {
            var d = Buf(4.5f);
            for (int k = 0; k < 6; k++) Voice(d, 0.2f + k * 0.7f, 0.65f + k * 0.7f, 360f - k * 6f, 0.7f);
            LowPass(d, 3000f);
            Echo(d, 0.3f, 0.5f);
            Fade(d, 0.2f, 1f);
            Normalize(d, 0.6f);
            return d;
        }

        static float[] Chase2()
        {
            var d = Buf(9.6f);
            float ph = 0, lp = 0, a = LPa(1500);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float bt = t % 0.3f;
                if (bt < 1f / SR) ph = 0f;
                float kf = 50f + 110f * Mathf.Exp(-bt * 35f);
                ph += kf / SR;
                float kick = Mathf.Sin(TAU * ph) * Mathf.Exp(-bt * 13f);
                float bar = t % 2.4f;
                float root = bar < 1.2f ? 98f : 103.8f;
                float str = (Saw(root * t) + Saw(root * 1.189f * t) + Saw(root * 1.498f * t)) * 0.14f * (0.6f + 0.4f * Mathf.Sin(TAU * 10f * t));
                lp += a * (str - lp);
                float scrape = Mathf.Sin(TAU * (1900f + 400f * Mathf.Sin(TAU * 0.5f * t)) * t) * 0.03f;
                d[i] = kick * 0.8f + lp * 0.9f + scrape;
            }
            Normalize(d, 0.6f);
            return d;
        }

        static float[] Tension2()
        {
            var d = Buf(12f);
            float lp = 0, a = LPa(110);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float bt = t % 1.2f;
                float pulse = Mathf.Sin(TAU * 44f * bt) * Mathf.Exp(-bt * 9f);
                lp += a * (Rnd() - lp);
                float glass = Mathf.Sin(TAU * 1318.5f * t) * 0.02f * (0.5f + 0.5f * Mathf.Sin(TAU * 0.17f * t));
                float cluster = (Mathf.Sin(TAU * 277.2f * t) + Mathf.Sin(TAU * 293.7f * t)) * 0.025f * Mathf.PerlinNoise(t * 0.4f, 6f);
                d[i] = pulse * 0.45f + lp * 1.6f + glass + cluster;
            }
            Normalize(d, 0.5f);
            return Loop(d, 1f);
        }

        static float[] Alarm()
        {
            var d = Buf(2.4f);
            float ph = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float f = 620f + 380f * (0.5f - 0.5f * Mathf.Cos(TAU * t / 1.2f));
                ph += f / SR;
                float s = Mathf.Sign(Mathf.Sin(TAU * ph)) * 0.4f + Mathf.Sin(TAU * ph * 2f) * 0.2f;
                d[i] = s;
            }
            LowPass(d, 3000f);
            Normalize(d, 0.6f);
            return d;
        }

        static float[] Spark()
        {
            var d = Buf(0.9f);
            for (int k = 0; k < 40; k++)
            {
                int p = rng.Next(d.Length - 400);
                float amp = 0.3f + R01() * 0.7f;
                for (int j = 0; j < 300; j++) d[p + j] += Rnd() * amp * Mathf.Exp(-j / 40f);
            }
            HighPass(d, 1500f);
            Normalize(d, 0.7f);
            return d;
        }

        static float[] Breaker()
        {
            var d = Buf(0.4f);
            var m = Metal(0.1f, 70f);
            AddAt(d, m, 0f, 0.5f);
            for (int i = 0; i < d.Length; i++) { float t = (float)i / SR; d[i] += Mathf.Sin(TAU * 110f * t) * Mathf.Exp(-t * 30f) + (t < 0.01f ? Rnd() : 0f); }
            Normalize(d, 0.6f);
            return d;
        }

        static float[] MonitorHum()
        {
            var d = Buf(3f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                d[i] = Mathf.Sin(TAU * 7850f * t) * 0.04f + Mathf.Sin(TAU * 100f * t) * 0.15f + Rnd() * 0.04f;
            }
            Normalize(d, 0.25f);
            return d;
        }

        static float[] MetalDoor()
        {
            var d = Buf(3.2f);
            var bp = new SVF(260, 5);
            float ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float f = 70f + 60f * Mathf.PerlinNoise(t * 2f, 1f);
                ph += f / SR;
                float creak = bp.BP(Saw(ph)) * (0.4f + Mathf.PerlinNoise(t * 9f, 3f)) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 3f));
                float clunk = t < 0.08f ? Mathf.Sin(TAU * 60f * t) * Mathf.Exp(-t * 30f) * 1.5f : 0f;
                d[i] = creak + clunk;
            }
            var m = Metal(0.6f, 6f);
            AddAt(d, m, 0.02f, 0.12f);
            Normalize(d, 0.7f);
            return d;
        }

        static float[] MetalSlam()
        {
            var d = DoorSlam();
            var m = Metal(1.4f, 3f);
            AddAt(d, m, 0f, 0.25f);
            Normalize(d, 0.95f);
            return d;
        }

        static float[] DoorBang()
        {
            var d = Buf(1.6f);
            var k = Buf(0.35f);
            float lp = 0, a = LPa(900);
            for (int i = 0; i < k.Length; i++)
            {
                float t = (float)i / SR;
                lp += a * (Rnd() - lp);
                k[i] = Mathf.Sin(TAU * 85f * t) * Mathf.Exp(-t * 20f) + lp * 2.5f * Mathf.Exp(-t * 35f);
            }
            AddAt(d, k, 0f, 1f); AddAt(d, k, 0.28f, 0.85f); AddAt(d, k, 0.55f, 1f);
            Echo(d, 0.08f, 0.3f);
            Normalize(d, 0.9f);
            return d;
        }

        static float[] BedScreech()
        {
            var d = Buf(1.4f);
            float ph = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float f = 900f + 500f * Mathf.PerlinNoise(t * 6f, 2f);
                ph += f / SR;
                float stick = Mathf.PerlinNoise(t * 50f, 7f);
                d[i] = Saw(ph) * stick * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.3f)) * 0.5f + Rnd() * 0.05f;
            }
            LowPass(d, 3500f);
            Normalize(d, 0.55f);
            return d;
        }

        static float[] TwoBeeps(float f1, float f2)
        {
            var d = Buf(0.36f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float f = t < 0.15f ? f1 : f2;
                bool on = t < 0.13f || (t > 0.18f && t < 0.32f);
                d[i] = on ? Mathf.Sin(TAU * f * t) : 0f;
            }
            Normalize(d, 0.45f);
            return d;
        }

        static float[] PowerOn()
        {
            var d = Buf(3.4f);
            var b = Breaker();
            AddAt(d, b, 0f, 1f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float k = Mathf.Clamp01((t - 0.3f) / 2.2f);
                float f = 40f + 60f * k;
                d[i] += (Mathf.Sin(TAU * f * t) * 0.4f + Mathf.Sin(TAU * f * 2f * t) * 0.15f) * k * Mathf.Clamp01((3.4f - t) * 2f);
            }
            Normalize(d, 0.7f);
            return d;
        }

        static float[] PowerFail()
        {
            var d = Buf(2.4f);
            var bang = Bang();
            AddAt(d, bang, 0f, 1f);
            var sp = Spark();
            AddAt(d, sp, 0.05f, 0.7f); AddAt(d, sp, 0.6f, 0.4f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float k = Mathf.Clamp01(1f - t / 1.6f);
                d[i] += Mathf.Sin(TAU * (100f * k + 30f) * t) * 0.3f * k;
            }
            Normalize(d, 0.95f);
            return d;
        }

        static float[] MusicBox()
        {
            var d = Buf(6f);
            float[] mel = { 659.3f, 587.3f, 523.3f, 587.3f, 659.3f, 659.3f, 659.3f, 587.3f, 587.3f, 659.3f, 783.9f, 783.9f };
            for (int n = 0; n < mel.Length; n++)
            {
                var note = Buf(1.2f);
                float f = mel[n] * (1f - n * 0.004f);   // la caja se queda sin cuerda
                for (int i = 0; i < note.Length; i++)
                {
                    float t = (float)i / SR;
                    note[i] = (Mathf.Sin(TAU * f * t) + 0.35f * Mathf.Sin(TAU * f * 3.01f * t)) * Mathf.Exp(-t * 4f);
                }
                AddAt(d, note, n * (0.42f + n * 0.012f), 0.4f);
            }
            Normalize(d, 0.5f);
            return d;
        }

        static float[] Stinger2()
        {
            var d = Buf(2.6f);
            float lp = 0, a = LPa(4500);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float s = (Saw(830f * t) + Saw(880f * t) + Saw(932f * t) + Saw(415f * t)) * 0.22f;
                lp += a * (s - lp);
                d[i] = lp * Mathf.Clamp01(t * 60f) * Mathf.Exp(-t * 1.6f) + Mathf.Sin(TAU * 38f * t) * Mathf.Exp(-t * 2.5f);
            }
            Normalize(d, 0.9f);
            return d;
        }

        static float[] Drip()
        {
            var d = Buf(0.5f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float f = 1400f + 900f * Mathf.Exp(-t * 40f);
                d[i] = Mathf.Sin(TAU * f * t) * Mathf.Exp(-t * 28f);
            }
            Echo(d, 0.11f, 0.35f);
            Normalize(d, 0.4f);
            return d;
        }

        static float[] GlassKnock()
        {
            var d = Buf(1.4f);
            var k = Buf(0.2f);
            for (int i = 0; i < k.Length; i++)
            {
                float t = (float)i / SR;
                k[i] = (Mathf.Sin(TAU * 1900f * t) * 0.5f + Mathf.Sin(TAU * 3100f * t) * 0.3f) * Mathf.Exp(-t * 40f) + (t < 0.003f ? Rnd() * 0.5f : 0f);
            }
            AddAt(d, k, 0f, 1f); AddAt(d, k, 0.35f, 0.9f); AddAt(d, k, 0.7f, 1f);
            Normalize(d, 0.6f);
            return d;
        }
    }
}
