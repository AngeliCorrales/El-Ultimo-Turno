using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ElUltimoTurno
{
    /// <summary>
    /// Cuerpo de El Observador: silueta humanoide alta (2,3 m), extremidades largas, abrigo andrajoso
    /// y dos ojos luminosos discretos. Animación procedural (caminar, mirar fijamente, espasmos, embestida).
    /// </summary>
    public class ObserverBody : MonoBehaviour
    {
        Transform hips, torso, neck, head, shL, shR, elL, elR, hipL, hipR, knL, knR;
        readonly List<Transform> rags = new List<Transform>();
        readonly List<Renderer> rends = new List<Renderer>();
        Material eyeMat;
        public bool Visible { get; private set; }
        float phase, twitchTimer, twitchRoll, twitchYaw, curRoll, curYaw;
        float eyeFlicker;

        public Vector3 HeadPos { get { return head != null ? head.position : transform.position + Vector3.up * 2.2f; } }
        public Vector3 ChestPos { get { return transform.position + Vector3.up * 1.6f; } }

        public static ObserverBody Build(Transform parent)
        {
            var b = parent.gameObject.AddComponent<ObserverBody>();
            b.Construct();
            return b;
        }

        void Construct()
        {
            Material skin = MatLib.Cached("obs_skin", () => MatLib.Make(new Color(0.02f, 0.018f, 0.02f), null, 0.55f));
            Material coat = MatLib.Cached("obs_coat", () => MatLib.Make(new Color(0.035f, 0.03f, 0.03f), Tex.Fabric, 0.1f));
            eyeMat = MatLib.Emissive(new Color(0.2f, 0.05f, 0.04f), new Color(2.6f, 0.75f, 0.6f));

            hips = Pivot(transform, "Cadera", new Vector3(0f, 1.05f, 0f));
            torso = Pivot(hips, "Torso", Vector3.zero);
            torso.localRotation = Quaternion.Euler(14f, 0f, 0f);
            Part(PrimitiveType.Capsule, torso, new Vector3(0f, 0.45f, 0f), new Vector3(0.34f, 0.46f, 0.21f), skin);
            Part(PrimitiveType.Cube, torso, new Vector3(0f, 0.38f, -0.01f), new Vector3(0.46f, 1.0f, 0.3f), coat);
            for (int i = 0; i < 7; i++)
            {
                var rp = Pivot(torso, "Jiron", new Vector3(-0.2f + i * 0.066f, -0.12f, (i % 2 == 0 ? 0.13f : -0.14f)));
                Part(PrimitiveType.Cube, rp, new Vector3(0f, -0.25f - (i % 3) * 0.06f, 0f), new Vector3(0.07f, 0.5f + (i % 3) * 0.12f, 0.02f), coat);
                rags.Add(rp);
            }
            neck = Pivot(torso, "Cuello", new Vector3(0f, 0.9f, 0.03f));
            Part(PrimitiveType.Cylinder, neck, new Vector3(0f, 0.06f, 0f), new Vector3(0.09f, 0.08f, 0.09f), skin);
            head = Pivot(neck, "Cabeza", new Vector3(0f, 0.13f, 0.02f));
            Part(PrimitiveType.Sphere, head, new Vector3(0f, 0.13f, 0.02f), new Vector3(0.22f, 0.31f, 0.25f), skin);
            Part(PrimitiveType.Sphere, head, new Vector3(-0.052f, 0.16f, 0.128f), new Vector3(0.032f, 0.022f, 0.02f), eyeMat);
            Part(PrimitiveType.Sphere, head, new Vector3(0.052f, 0.16f, 0.128f), new Vector3(0.032f, 0.022f, 0.02f), eyeMat);
            Part(PrimitiveType.Cube, head, new Vector3(0f, 0.04f, 0.13f), new Vector3(0.09f, 0.012f, 0.01f), MatLib.Cached("obs_mouth", () => MatLib.Make(new Color(0.1f, 0f, 0f), null, 0.9f)));

            shL = Pivot(torso, "HombroI", new Vector3(-0.21f, 0.82f, 0f));
            shR = Pivot(torso, "HombroD", new Vector3(0.21f, 0.82f, 0f));
            elL = Arm(shL, skin);
            elR = Arm(shR, skin);

            hipL = Pivot(hips, "PiernaI", new Vector3(-0.11f, 0f, 0f));
            hipR = Pivot(hips, "PiernaD", new Vector3(0.11f, 0f, 0f));
            knL = Leg(hipL, skin);
            knR = Leg(hipR, skin);

            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                rends.Add(r);
                r.shadowCastingMode = ShadowCastingMode.On;
            }
            SetVisible(false);
        }

        Transform Arm(Transform sh, Material m)
        {
            Part(PrimitiveType.Capsule, sh, new Vector3(0f, -0.38f, 0f), new Vector3(0.075f, 0.4f, 0.075f), m);
            var el = Pivot(sh, "Codo", new Vector3(0f, -0.78f, 0f));
            Part(PrimitiveType.Capsule, el, new Vector3(0f, -0.38f, 0f), new Vector3(0.06f, 0.4f, 0.06f), m);
            var hand = Pivot(el, "Mano", new Vector3(0f, -0.78f, 0f));
            for (int i = 0; i < 4; i++)
            {
                var f = Pivot(hand, "Dedo", new Vector3(-0.03f + i * 0.02f, 0f, 0f));
                f.localRotation = Quaternion.Euler(0f, 0f, -8f + i * 5f);
                Part(PrimitiveType.Cube, f, new Vector3(0f, -0.11f, 0f), new Vector3(0.012f, 0.22f, 0.012f), m);
            }
            return el;
        }

        Transform Leg(Transform hip, Material m)
        {
            Part(PrimitiveType.Capsule, hip, new Vector3(0f, -0.27f, 0f), new Vector3(0.1f, 0.28f, 0.1f), m);
            var kn = Pivot(hip, "Rodilla", new Vector3(0f, -0.54f, 0f));
            Part(PrimitiveType.Capsule, kn, new Vector3(0f, -0.26f, 0f), new Vector3(0.08f, 0.27f, 0.08f), m);
            Part(PrimitiveType.Cube, kn, new Vector3(0f, -0.5f, 0.06f), new Vector3(0.09f, 0.04f, 0.22f), m);
            return kn;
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
        }

        /// <summary>Anima el cuerpo. speed en m/s; stare = cabeza fija en lookAt; lunge = brazos hacia delante.</summary>
        public void Animate(float speed, bool stare, Vector3 lookAt, bool lunge, float dt)
        {
            if (!Visible) return;
            float sp = Mathf.Clamp01(speed / 4f);
            phase += dt * (0.5f + speed * 2.6f);
            float swing = Mathf.Sin(phase) * 32f * Mathf.Clamp01(speed / 1.2f);
            float t = Time.time;

            hips.localPosition = new Vector3(0f, 1.05f + Mathf.Abs(Mathf.Sin(phase)) * 0.05f * sp - 0.03f * sp + Mathf.Sin(t * 1.3f) * 0.008f, 0f);
            torso.localRotation = Quaternion.Euler(14f + sp * 16f + Mathf.Sin(t * 0.9f) * 1.5f, Mathf.Sin(phase) * 4f * sp, 0f);

            hipL.localRotation = Quaternion.Euler(swing, 0f, 0f);
            hipR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            knL.localRotation = Quaternion.Euler(Mathf.Max(0f, -Mathf.Sin(phase)) * 45f * sp + 4f, 0f, 0f);
            knR.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(phase)) * 45f * sp + 4f, 0f, 0f);

            if (lunge)
            {
                shL.localRotation = Quaternion.Slerp(shL.localRotation, Quaternion.Euler(-95f, 0f, 12f), dt * 10f);
                shR.localRotation = Quaternion.Slerp(shR.localRotation, Quaternion.Euler(-95f, 0f, -12f), dt * 10f);
                elL.localRotation = Quaternion.Slerp(elL.localRotation, Quaternion.Euler(-15f, 0f, 0f), dt * 10f);
                elR.localRotation = Quaternion.Slerp(elR.localRotation, Quaternion.Euler(-15f, 0f, 0f), dt * 10f);
            }
            else
            {
                float a = -swing * 0.45f;
                shL.localRotation = Quaternion.Euler(a - sp * 20f, 0f, 7f + Mathf.Sin(t * 1.1f) * 2f);
                shR.localRotation = Quaternion.Euler(-a - sp * 20f, 0f, -7f - Mathf.Sin(t * 1.3f) * 2f);
                elL.localRotation = Quaternion.Euler(-8f - sp * 25f, 0f, 0f);
                elR.localRotation = Quaternion.Euler(-8f - sp * 25f, 0f, 0f);
            }

            // espasmos de la cabeza
            twitchTimer -= dt;
            if (twitchTimer <= 0f)
            {
                twitchTimer = stare ? Random.Range(0.8f, 2.6f) : Random.Range(1.5f, 4f);
                twitchRoll = Random.Range(-28f, 28f);
                twitchYaw = Random.Range(-12f, 12f);
            }
            curRoll = Mathf.Lerp(curRoll, twitchRoll, dt * 18f);
            curYaw = Mathf.Lerp(curYaw, twitchYaw, dt * 18f);

            Quaternion target = Quaternion.Euler(-14f, curYaw, curRoll);
            if (stare)
            {
                Vector3 to = lookAt - head.position;
                if (to.sqrMagnitude > 0.01f)
                {
                    Quaternion world = Quaternion.LookRotation(to.normalized, Vector3.up);
                    Quaternion local = Quaternion.Inverse(neck.rotation) * world;
                    Vector3 e = local.eulerAngles;
                    float yaw = Mathf.Clamp(Mathf.DeltaAngle(0f, e.y), -75f, 75f);
                    float pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, e.x), -40f, 40f);
                    target = Quaternion.Euler(pitch, yaw, curRoll * 0.8f);
                }
            }
            head.localRotation = Quaternion.Slerp(head.localRotation, target, dt * (stare ? 6f : 3f));

            for (int i = 0; i < rags.Count; i++)
                rags[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 2.3f + i) * (6f + sp * 18f) + sp * 25f, 0f, Mathf.Sin(t * 1.7f + i * 2f) * 4f);

            eyeFlicker -= dt;
            if (eyeFlicker <= 0f)
            {
                eyeFlicker = Random.Range(0.05f, 0.3f);
                float k = Random.value < 0.08f ? 0.1f : Random.Range(0.75f, 1.1f);
                MatLib.SetEmission(eyeMat, new Color(2.6f, 0.75f, 0.6f) * k);
            }
        }

        void OnDestroy() { if (eyeMat != null) Destroy(eyeMat); }
    }
}
