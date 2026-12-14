using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ElUltimoTurno
{
    /// <summary>
    /// PACIENTE 017: presencia misteriosa, no un enemigo que persigue.
    /// Aparece en lugares concretos (habitaciones, final de un pasillo, monitores), deja mensajes, se comunica
    /// mediante grabaciones y a veces ayuda al jugador distrayendo a La Enfermera. Nunca ataca.
    /// Si el jugador se acerca demasiado o lo mira fijamente, desaparece con un parpadeo de luces.
    /// </summary>
    public class Patient017 : MonoBehaviour
    {
        Transform hips, torso, neck, head, shL, shR, elL, elR;
        readonly List<Renderer> rends = new List<Renderer>();
        public bool Visible { get; private set; }

        float until, lookTime, seen, approach = 3.5f;
        bool vanishOnLook, faceWall, raised;
        System.Action done;
        float headLift, breathT;
        AudioSource whisper;

        public Vector3 ChestPos { get { return transform.position + Vector3.up * 1.25f; } }

        public static Patient017 Build(Transform parent)
        {
            var go = new GameObject("Paciente_017");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, -120f);
            var p = go.AddComponent<Patient017>();
            p.Construct();
            return p;
        }

        void Construct()
        {
            Material gown = MatLib.Cached("p017_gown", () => MatLib.Make(Color.white, TexCh2.Gown, 0.08f));
            Material skin = MatLib.Cached("p017_skin", () => MatLib.Make(new Color(0.62f, 0.6f, 0.58f), null, 0.3f));
            Material dark = MatLib.Cached("p017_eyes", () => MatLib.Make(new Color(0.01f, 0.01f, 0.01f), null, 0.9f));

            hips = Pivot(transform, "Cadera", new Vector3(0f, 0.9f, 0f));
            Part(PrimitiveType.Cylinder, hips, new Vector3(0f, -0.2f, 0f), new Vector3(0.36f, 0.25f, 0.26f), gown);
            torso = Pivot(hips, "Torso", Vector3.zero);
            Part(PrimitiveType.Capsule, torso, new Vector3(0f, 0.3f, 0f), new Vector3(0.3f, 0.34f, 0.19f), gown);
            neck = Pivot(torso, "Cuello", new Vector3(0f, 0.62f, 0.01f));
            Part(PrimitiveType.Cylinder, neck, new Vector3(0f, 0.05f, 0f), new Vector3(0.07f, 0.06f, 0.07f), skin);
            head = Pivot(neck, "Cabeza", new Vector3(0f, 0.1f, 0.01f));
            Part(PrimitiveType.Sphere, head, new Vector3(0f, 0.11f, 0f), new Vector3(0.19f, 0.24f, 0.21f), skin);
            Part(PrimitiveType.Sphere, head, new Vector3(-0.042f, 0.13f, 0.088f), new Vector3(0.04f, 0.03f, 0.02f), dark);
            Part(PrimitiveType.Sphere, head, new Vector3(0.042f, 0.13f, 0.088f), new Vector3(0.04f, 0.03f, 0.02f), dark);
            Part(PrimitiveType.Cube, head, new Vector3(0f, 0.05f, 0.1f), new Vector3(0.05f, 0.006f, 0.01f), dark);
            shL = Pivot(torso, "HombroI", new Vector3(-0.17f, 0.54f, 0f));
            shR = Pivot(torso, "HombroD", new Vector3(0.17f, 0.54f, 0f));
            elL = Arm(shL, gown, skin);
            elR = Arm(shR, gown, skin);
            var hipL = Pivot(hips, "PiernaI", new Vector3(-0.08f, -0.25f, 0f));
            var hipR = Pivot(hips, "PiernaD", new Vector3(0.08f, -0.25f, 0f));
            Part(PrimitiveType.Capsule, hipL, new Vector3(0f, -0.32f, 0f), new Vector3(0.07f, 0.34f, 0.07f), skin);
            Part(PrimitiveType.Capsule, hipR, new Vector3(0f, -0.32f, 0f), new Vector3(0.07f, 0.34f, 0.07f), skin);
            Part(PrimitiveType.Cube, hipL, new Vector3(0f, -0.64f, 0.04f), new Vector3(0.07f, 0.03f, 0.17f), skin);
            Part(PrimitiveType.Cube, hipR, new Vector3(0f, -0.64f, 0.04f), new Vector3(0.07f, 0.03f, 0.17f), skin);
            // pulsera de identificación
            Part(PrimitiveType.Cylinder, elL, new Vector3(0f, -0.44f, 0f), new Vector3(0.065f, 0.012f, 0.065f), MatLib.Cached("p017_band", () => MatLib.Make(new Color(0.85f, 0.83f, 0.78f), null, 0.3f)));

            foreach (var r in GetComponentsInChildren<Renderer>(true)) { rends.Add(r); r.shadowCastingMode = ShadowCastingMode.On; }
            if (Game.I != null && Game.I.audioMgr != null) whisper = Game.I.audioMgr.AttachLoop(gameObject, "whisper_017", 0.5f, 9f, false);
            SetVisible(false);
        }

        Transform Arm(Transform sh, Material sleeve, Material skin)
        {
            Part(PrimitiveType.Capsule, sh, new Vector3(0f, -0.13f, 0f), new Vector3(0.075f, 0.14f, 0.075f), sleeve);
            Part(PrimitiveType.Capsule, sh, new Vector3(0f, -0.33f, 0f), new Vector3(0.05f, 0.14f, 0.05f), skin);
            var el = Pivot(sh, "Codo", new Vector3(0f, -0.46f, 0f));
            Part(PrimitiveType.Capsule, el, new Vector3(0f, -0.21f, 0f), new Vector3(0.045f, 0.22f, 0.045f), skin);
            return el;
        }

        static Transform Pivot(Transform parent, string n, Vector3 pos)
        {
            var t = new GameObject(n).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        static void Part(PrimitiveType p, Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(p);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = m;
            var c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }

        public void SetVisible(bool v)
        {
            Visible = v;
            foreach (var r in rends) if (r != null) r.enabled = v;
            if (whisper != null) { if (v) whisper.Play(); else whisper.Stop(); }
        }

        /// <summary>Aparece en un punto. faceWall: de cara a la pared, girará la cabeza al ser visto.</summary>
        public void Show(Vector3 pos, float yaw, float duration, bool vanishWhenLooked, float lookSeconds, bool facingWall, System.Action onDone, float approachDist = 3.5f)
        {
            transform.position = new Vector3(pos.x, 0f, pos.z);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            until = Time.time + duration;
            vanishOnLook = vanishWhenLooked;
            lookTime = lookSeconds;
            faceWall = facingWall;
            approach = approachDist;
            seen = 0f; headLift = 0f; raised = false;
            done = onDone;
            SetVisible(true);
        }

        public bool LooksAtMe()
        {
            var g = Game.I;
            if (!Visible || g == null || g.cam == null) return false;
            Vector3 vp = g.cam.WorldToViewportPoint(ChestPos);
            if (vp.z <= 0.2f || vp.z > 40f || vp.x < 0.08f || vp.x > 0.92f || vp.y < 0.05f || vp.y > 0.95f) return false;
            return !Physics.Linecast(g.cam.transform.position, ChestPos, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        void Update()
        {
            if (!Visible) return;
            var g = Game.I;
            float dt = Time.deltaTime;
            breathT += dt;
            hips.localPosition = new Vector3(0f, 0.9f + Mathf.Sin(breathT * 1.4f) * 0.006f, 0f);
            torso.localRotation = Quaternion.Euler(8f + Mathf.Sin(breathT * 1.4f) * 1f, 0f, 0f);
            shL.localRotation = Quaternion.Euler(0f, 0f, 4f);
            shR.localRotation = Quaternion.Euler(0f, 0f, -4f);
            elL.localRotation = Quaternion.Euler(-4f, 0f, 0f);
            elR.localRotation = Quaternion.Euler(-4f, 0f, 0f);

            bool looked = LooksAtMe();
            if (looked)
            {
                seen += dt;
                if (!raised && seen > 0.15f)
                {
                    raised = true;
                    if (g != null) { g.audioMgr.Play2D("stinger2", 0.55f); g.ui.Shock(0.35f); }
                }
            }
            // cabeza: gacha; cuando lo miran, la levanta despacio y te mira
            headLift = Mathf.MoveTowards(headLift, raised ? 1f : 0f, dt * 0.6f);
            Quaternion down = Quaternion.Euler(38f, 0f, 6f);
            Quaternion lookQ = down;
            if (g != null && g.cam != null)
            {
                Vector3 to = g.cam.transform.position - head.position;
                Quaternion local = Quaternion.Inverse(neck.rotation) * Quaternion.LookRotation(to.normalized, Vector3.up);
                Vector3 e = local.eulerAngles;
                float maxYaw = faceWall ? 150f : 70f;
                lookQ = Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0f, e.x), -30f, 30f), Mathf.Clamp(Mathf.DeltaAngle(0f, e.y), -maxYaw, maxYaw), 0f);
            }
            head.localRotation = Quaternion.Slerp(down, lookQ, Mathf.SmoothStep(0f, 1f, headLift));

            float d = 999f;
            if (g != null && g.player != null) { Vector3 a = transform.position, b = g.player.transform.position; a.y = 0; b.y = 0; d = Vector3.Distance(a, b); }
            if (d < approach) { VanishWithFlicker(); return; }
            if (vanishOnLook && seen > lookTime) { VanishWithFlicker(); return; }
            if (Time.time > until) { if (looked) VanishWithFlicker(); else Hide(); }
        }

        public void VanishWithFlicker()
        {
            var s = Game.I != null ? Game.I.story as StoryFlowCh2 : null;
            if (s != null) s.BlackoutAround(transform.position, 0.5f);
            Hide();
        }

        public void Hide()
        {
            SetVisible(false);
            transform.position = new Vector3(0f, 0f, -120f);
            var cb = done; done = null;
            if (cb != null) cb();
        }
    }
}
