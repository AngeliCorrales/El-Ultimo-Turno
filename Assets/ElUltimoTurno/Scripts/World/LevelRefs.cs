using System.Collections.Generic;
using UnityEngine;

namespace ElUltimoTurno
{
    public class Zone
    {
        public string name;
        public Bounds bounds;
        public Zone(string name, Vector3 min, Vector3 max)
        {
            this.name = name;
            bounds = new Bounds((min + max) * 0.5f, max - min);
        }
    }

    /// <summary>Referencias a todo lo construido por LevelBuilder.</summary>
    public class LevelRefs
    {
        public Transform root;
        public Vector3 playerStart;
        public float playerStartYaw;
        public readonly Dictionary<string, Interactable> byId = new Dictionary<string, Interactable>();
        public readonly Dictionary<string, Door> doors = new Dictionary<string, Door>();
        public readonly List<Door> doorList = new List<Door>();
        public readonly Dictionary<string, List<LightFlicker>> zoneLights = new Dictionary<string, List<LightFlicker>>();
        public readonly List<Zone> zones = new List<Zone>();
        public readonly Dictionary<string, Vector3> points = new Dictionary<string, Vector3>();
        public readonly List<Vector3> patrolPoints = new List<Vector3>();
        public readonly List<HidingSpot> hidingSpots = new List<HidingSpot>();
        public NavGrid grid;
        public Bounds building;
        public Phone phone;
        public TVSet tv;
        public Radio radio;
        public Keypad keypad;
        public Door entrance, exitDoor;
        public ObserverAI observer;
        public IntroAvatar avatar;
        public Light moon;
        public ParticleSystem rain;
        public FallingProp nurseTray, archiveBox;
        public Transform wheelchair;
        public readonly List<Light> exteriorLights = new List<Light>();
        public readonly List<Renderer> rainSurfaces = new List<Renderer>();

        public void Register(Interactable i)
        {
            if (i == null || string.IsNullOrEmpty(i.id)) return;
            byId[i.id] = i;
            var d = i as Door;
            if (d != null) { doors[i.id] = d; doorList.Add(d); }
        }

        public void AddLight(string zone, LightFlicker l)
        {
            List<LightFlicker> list;
            if (!zoneLights.TryGetValue(zone, out list)) { list = new List<LightFlicker>(); zoneLights[zone] = list; }
            list.Add(l);
        }

        public string ZoneAt(Vector3 p)
        {
            foreach (var z in zones)
            {
                var b = z.bounds;
                if (p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z) return z.name;
            }
            return "exterior";
        }

        public bool IsInside(Vector3 p)
        {
            return p.x > building.min.x && p.x < building.max.x && p.z > building.min.z + 0.4f && p.z < building.max.z;
        }
    }

    /// <summary>Fluorescente con parpadeo, apagones y averías.</summary>
    public class LightFlicker : MonoBehaviour
    {
        public Light lightSrc;
        public Renderer panel;
        public Color emission = new Color(0.9f, 0.95f, 1f);
        public float baseIntensity = 1.2f;
        public bool broken;
        public bool dead;
        /// <summary>Si está activo, la luz no ilumina (evita que se filtre a través de muros cuando el jugador está en otra zona).</summary>
        public bool suppressed;
        float offUntil;
        float burstUntil;
        float nextBurst;
        Material mat;
        float lastK = -1f;

        public void Setup()
        {
            if (panel != null) mat = panel.material;
            nextBurst = Time.time + Random.Range(4f, 30f);
            Apply(dead ? 0f : 1f);
        }

        public void Blackout(float seconds)
        {
            offUntil = Mathf.Max(offUntil, Time.time + seconds);
        }

        public void Burst(float seconds)
        {
            burstUntil = Mathf.Max(burstUntil, Time.time + seconds);
        }

        void Update()
        {
            float k;
            if (dead || Time.time < offUntil) k = 0f;
            else if (Time.time < burstUntil) k = Random.value < 0.45f ? 0f : Random.Range(0.5f, 1.1f);
            else if (broken)
            {
                float n = Mathf.PerlinNoise(Time.time * 7f, transform.position.x);
                k = n > 0.55f ? Random.Range(0.6f, 1f) : (n > 0.4f ? Random.Range(0f, 0.4f) : 0f);
            }
            else
            {
                if (Time.time > nextBurst) { burstUntil = Time.time + Random.Range(0.15f, 0.6f); nextBurst = Time.time + Random.Range(8f, 40f); }
                k = 0.92f + 0.08f * Mathf.PerlinNoise(Time.time * 3f, transform.position.z);
            }
            Apply(k);
        }

        void Apply(float k)
        {
            if (lightSrc != null) { lightSrc.intensity = baseIntensity * k; lightSrc.enabled = k > 0.01f && !suppressed; }
            if (mat != null && Mathf.Abs(k - lastK) > 0.02f)
            {
                MatLib.SetEmission(mat, emission * (k * 1.6f));
                lastK = k;
            }
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }
    }

    /// <summary>Objeto que cae por un evento de terror (bandeja, caja, botella).</summary>
    public class FallingProp : MonoBehaviour
    {
        public Vector3 fallTo;
        public Vector3 fallEuler;
        public bool fallen;
        public string sound = "clatter";

        public void Fall()
        {
            if (fallen) return;
            fallen = true;
            StartCoroutine(FallRoutine());
        }

        System.Collections.IEnumerator FallRoutine()
        {
            Vector3 a = transform.localPosition;
            Quaternion ra = transform.localRotation, rb = Quaternion.Euler(fallEuler);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.45f;
                float e = t * t;
                transform.localPosition = Vector3.Lerp(a, fallTo, e);
                transform.localRotation = Quaternion.Slerp(ra, rb, e);
                yield return null;
            }
            transform.localPosition = fallTo;
            if (Game.I != null)
            {
                Game.I.audioMgr.Play3D(sound, transform.position, 1f, 1f, 30f);
                Game.I.Noise(transform.position, 14f);
            }
        }

        public void SetFallenInstant()
        {
            fallen = true;
            transform.localPosition = fallTo;
            transform.localRotation = Quaternion.Euler(fallEuler);
        }
    }

    /// <summary>Figura del protagonista para la introducción cinematográfica.</summary>
    public class IntroAvatar : MonoBehaviour
    {
        public Transform legL, legR, armL, armR;
        public float speed;
        float phase;

        void Update()
        {
            phase += Time.deltaTime * speed * 4.2f;
            float s = Mathf.Sin(phase) * 28f * Mathf.Clamp01(speed);
            if (legL != null) legL.localRotation = Quaternion.Euler(s, 0, 0);
            if (legR != null) legR.localRotation = Quaternion.Euler(-s, 0, 0);
            if (armL != null) armL.localRotation = Quaternion.Euler(-s * 0.6f, 0, 0);
            if (armR != null) armR.localRotation = Quaternion.Euler(-60f, 0, 0);
        }
    }
}
