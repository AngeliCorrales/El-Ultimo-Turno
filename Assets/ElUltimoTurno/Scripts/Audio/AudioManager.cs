using System.Collections.Generic;
using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>
    /// Gestiona música, ambientes, efectos 2D/3D y volúmenes. Vive todo el tiempo (no se destruye al reconstruir el nivel).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        AudioSource musA, musB;
        bool aActive = true;
        string currentMusic = "";
        public float musicLevel = 0.55f;

        AudioSource rain, wind, hum, breath, heart, ui;
        public float rainTarget, windTarget, humTarget, breathTarget, heartTarget;
        public float breathPitch = 1f, heartPitch = 1f;

        readonly List<AudioSource> pool = new List<AudioSource>();
        int poolIdx;

        class Managed { public AudioSource src; public float baseVol; }
        readonly List<Managed> managed = new List<Managed>();

        public void Init()
        {
            foreach (var n in ProcAudio.All) Clip(n);

            musA = Make2D("MusicaA", true);
            musB = Make2D("MusicaB", true);
            rain = Make2D("Lluvia", true); rain.clip = Clip("rain"); rain.volume = 0; rain.Play();
            wind = Make2D("Viento", true); wind.clip = Clip("wind"); wind.volume = 0; wind.Play();
            hum = Make2D("Zumbido", true); hum.clip = Clip("hum"); hum.volume = 0; hum.Play();
            breath = Make2D("Respiracion", true); breath.clip = Clip("breath"); breath.volume = 0; breath.Play();
            heart = Make2D("Latido", true); heart.clip = Clip("heartbeat"); heart.volume = 0; heart.Play();
            ui = Make2D("UI", false);
            ui.ignoreListenerPause = true;

            for (int i = 0; i < 16; i++)
            {
                var go = new GameObject("Sfx3D_" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 1.5f; s.maxDistance = 25f; s.dopplerLevel = 0f;
                pool.Add(s);
            }
        }

        AudioSource Make2D(string n, bool loop)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f;
            return s;
        }

        public AudioClip Clip(string n)
        {
            AudioClip c;
            if (clips.TryGetValue(n, out c) && c != null) return c;
            c = Resources.Load<AudioClip>("ElUltimoTurno/Audio/" + n);
            if (c == null) c = ProcAudio.Generate(n);
            clips[n] = c;
            return c;
        }

        // ------------------------------------------------------------ reproducción
        public void PlayUI(string n, float vol = 1f)
        {
            if (ui != null) ui.PlayOneShot(Clip(n), vol * Settings.Sfx);
        }

        public void Play2D(string n, float vol = 1f)
        {
            if (ui != null) ui.PlayOneShot(Clip(n), vol * Settings.Sfx);
        }

        public AudioSource Play3D(string n, Vector3 pos, float vol = 1f, float pitch = 1f, float maxDist = 25f)
        {
            if (pool.Count == 0) return null;
            var s = pool[poolIdx];
            poolIdx = (poolIdx + 1) % pool.Count;
            s.Stop();
            s.transform.position = pos;
            s.clip = Clip(n);
            s.volume = Mathf.Clamp01(vol * Settings.Sfx);
            s.pitch = pitch;
            s.maxDistance = maxDist;
            s.loop = false;
            s.Play();
            return s;
        }

        /// <summary>Crea una fuente en bucle unida a un objeto del nivel; su volumen sigue a las opciones.</summary>
        public AudioSource AttachLoop(GameObject go, string clip, float vol, float maxDist, bool playNow)
        {
            var s = go.AddComponent<AudioSource>();
            s.clip = Clip(clip); s.loop = true; s.playOnAwake = false;
            s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 1f; s.maxDistance = maxDist;
            s.dopplerLevel = 0f;
            s.volume = vol * Settings.Sfx;
            managed.Add(new Managed { src = s, baseVol = vol });
            if (playNow) s.Play();
            return s;
        }

        public void SetBase(AudioSource s, float vol)
        {
            for (int i = 0; i < managed.Count; i++) if (managed[i].src == s) { managed[i].baseVol = vol; return; }
        }

        public void SetMusic(string n)
        {
            if (n == currentMusic) return;
            currentMusic = n;
            var next = aActive ? musB : musA;
            aActive = !aActive;
            next.Stop();
            if (!string.IsNullOrEmpty(n))
            {
                next.clip = Clip(n);
                next.volume = 0f;
                next.Play();
            }
        }

        public void StopAllWorld()
        {
            foreach (var s in pool) if (s != null) s.Stop();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var act = aActive ? musA : musB;
            var old = aActive ? musB : musA;
            if (act != null) act.volume = Mathf.MoveTowards(act.volume, string.IsNullOrEmpty(currentMusic) ? 0f : musicLevel * Settings.Music, dt * 0.35f);
            if (old != null) { old.volume = Mathf.MoveTowards(old.volume, 0f, dt * 0.5f); if (old.volume <= 0.001f && old.isPlaying) old.Stop(); }

            float sfx = Settings.Sfx;
            if (rain != null) rain.volume = Mathf.MoveTowards(rain.volume, rainTarget * sfx, dt * 0.6f);
            if (wind != null) wind.volume = Mathf.MoveTowards(wind.volume, windTarget * sfx, dt * 0.6f);
            if (hum != null) hum.volume = Mathf.MoveTowards(hum.volume, humTarget * sfx, dt * 0.4f);
            if (breath != null) { breath.volume = Mathf.MoveTowards(breath.volume, breathTarget * sfx, dt * 0.8f); breath.pitch = Mathf.Lerp(breath.pitch, breathPitch, dt * 2f); }
            if (heart != null) { heart.volume = Mathf.MoveTowards(heart.volume, heartTarget * sfx, dt * 0.8f); heart.pitch = Mathf.Lerp(heart.pitch, heartPitch, dt * 2f); }

            for (int i = managed.Count - 1; i >= 0; i--)
            {
                var m = managed[i];
                if (m.src == null) { managed.RemoveAt(i); continue; }
                m.src.volume = m.baseVol * sfx;
            }
        }
    }
}
