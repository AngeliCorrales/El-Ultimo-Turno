using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ElUltimoTurno
{
    /// <summary>
    /// Cuerpo de LA ENFERMERA: figura femenina de 1,8 m con uniforme antiguo, delantal manchado, cofia con cruz,
    /// mascarilla y pelo negro que le tapa el rostro. Animación procedural: paso irregular (arrastra una pierna),
    /// inmovilidad con la cabeza ladeada, espasmos, carrera encorvada con los brazos extendidos y agacharse a mirar bajo las camas.
    /// </summary>
    public class NurseBody : MonoBehaviour
    {
        Transform hips, torso, neck, head, shL, shR, elL, elR, hipL, hipR, knL, knR;
        readonly List<Transform> strands = new List<Transform>();
        readonly List<Transform> fingers = new List<Transform>();
        readonly List<Renderer> rends = new List<Renderer>();
        Material eyeMat;
        public bool Visible { get; private set; }
        float phase, twitchTimer, twitchRoll, twitchYaw, curRoll, curYaw, snap, crouchK, lungeK;
        float eyeFlicker;

        public Vector3 HeadPos { get { return head != null ? head.position : transform.position + Vector3.up * 1.65f; } }
        public Vector3 ChestPos { get { return transform.position + Vector3.up * 1.3f; } }

        public static NurseBody Build(Transform parent)
        {
            var b = parent.gameObject.AddComponent<NurseBody>();
            b.Construct();
            return b;
        }

        void Construct()
        {
            Material uni = MatLib.Cached("nurse_uniform", () => MatLib.Make(Color.white, TexCh2.Uniform, 0.12f));
            Material apron = MatLib.Cached("nurse_apron", () => MatLib.Make(new Color(0.82f, 0.8f, 0.74f), TexCh2.Uniform, 0.08f));
            Material skin = MatLib.Cached("nurse_skin", () => MatLib.Make(new Color(0.55f, 0.55f, 0.53f), null, 0.35f));
            Material hair = MatLib.Cached("nurse_hair", () => MatLib.Make(new Color(0.015f, 0.014f, 0.016f), null, 0.6f));
            Material stock = MatLib.Cached("nurse_stock", () => MatLib.Make(new Color(0.12f, 0.11f, 0.1f), null, 0.4f));
            Material shoe = MatLib.Cached("nurse_shoe", () => MatLib.Make(new Color(0.05f, 0.045f, 0.04f), null, 0.7f));
            Material red = MatLib.Cached("nurse_red", () => MatLib.Make(new Color(0.5f, 0.03f, 0.02f), null, 0.4f));
            Material mask = MatLib.Cached("nurse_mask", () => MatLib.Make(new Color(0.7f, 0.69f, 0.64f), TexCh2.Uniform, 0.05f));
            eyeMat = MatLib.Emissive(new Color(0.1f, 0.1f, 0.1f), new Color(0.9f, 0.9f, 0.85f));

            hips = Pivot(transform, "Cadera", new Vector3(0f, 0.92f, 0f));
            // falda y delantal
            Part(PrimitiveType.Cylinder, hips, new Vector3(0f, -0.3f, 0f), new Vector3(0.44f, 0.34f, 0.36f), uni);
            Part(PrimitiveType.Cylinder, hips, new Vector3(0f, -0.04f, 0f), new Vector3(0.34f, 0.08f, 0.27f), uni);
            Part(PrimitiveType.Cube, hips, new Vector3(0f, -0.28f, 0.17f), new Vector3(0.3f, 0.6f, 0.02f), apron);
            Part(PrimitiveType.Cube, hips, new Vector3(0.05f, -0.42f, 0.182f), new Vector3(0.09f, 0.14f, 0.006f), red);

            torso = Pivot(hips, "Torso", Vector3.zero);
            Part(PrimitiveType.Capsule, torso, new Vector3(0f, 0.3f, 0f), new Vector3(0.3f, 0.32f, 0.2f), uni);
            Part(PrimitiveType.Cube, torso, new Vector3(0f, 0.28f, 0.095f), new Vector3(0.24f, 0.34f, 0.02f), apron);
            Part(PrimitiveType.Cube, torso, new Vector3(0f, 0.57f, 0.02f), new Vector3(0.18f, 0.05f, 0.16f), apron);

            neck = Pivot(torso, "Cuello", new Vector3(0f, 0.6f, 0.02f));
            Part(PrimitiveType.Cylinder, neck, new Vector3(0f, 0.05f, 0f), new Vector3(0.07f, 0.06f, 0.07f), skin);
            head = Pivot(neck, "Cabeza", new Vector3(0f, 0.11f, 0.01f));
            Part(PrimitiveType.Sphere, head, new Vector3(0f, 0.11f, 0.01f), new Vector3(0.18f, 0.23f, 0.2f), skin);
            Part(PrimitiveType.Sphere, head, new Vector3(0f, 0.12f, -0.035f), new Vector3(0.21f, 0.26f, 0.19f), hair);
            Part(PrimitiveType.Cube, head, new Vector3(0f, 0.04f, 0.095f), new Vector3(0.15f, 0.09f, 0.03f), mask);
            Part(PrimitiveType.Sphere, head, new Vector3(-0.04f, 0.13f, 0.09f), new Vector3(0.022f, 0.012f, 0.012f), eyeMat);
            Part(PrimitiveType.Sphere, head, new Vector3(0.04f, 0.13f, 0.09f), new Vector3(0.022f, 0.012f, 0.012f), eyeMat);
            // cofia con cruz
            var cap = Pivot(head, "Cofia", new Vector3(0f, 0.24f, 0.0f));
            cap.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            Part(PrimitiveType.Cube, cap, Vector3.zero, new Vector3(0.2f, 0.06f, 0.13f), apron);
            Part(PrimitiveType.Cube, cap, new Vector3(0f, 0.002f, 0.066f), new Vector3(0.016f, 0.05f, 0.004f), red);
            Part(PrimitiveType.Cube, cap, new Vector3(0f, 0.002f, 0.066f), new Vector3(0.05f, 0.016f, 0.004f), red);
            // mechones delante de la cara (rostro parcialmente oculto)
            for (int i = 0; i < 7; i++)
            {
                var s = Pivot(head, "Mechon", new Vector3(-0.075f + i * 0.025f, 0.21f, 0.105f - Mathf.Abs(i - 3) * 0.006f));
                Part(PrimitiveType.Cube, s, new Vector3(0f, -0.2f - (i % 3) * 0.04f, 0f), new Vector3(0.022f, 0.42f + (i % 3) * 0.08f, 0.01f), hair);
                strands.Add(s);
            }
            for (int i = 0; i < 5; i++)
            {
                var s = Pivot(head, "PeloEspalda", new Vector3(-0.08f + i * 0.04f, 0.16f, -0.09f));
                Part(PrimitiveType.Cube, s, new Vector3(0f, -0.25f, 0f), new Vector3(0.04f, 0.55f, 0.02f), hair);
                strands.Add(s);
            }

            shL = Pivot(torso, "HombroI", new Vector3(-0.17f, 0.53f, 0f));
            shR = Pivot(torso, "HombroD", new Vector3(0.17f, 0.53f, 0f));
            elL = Arm(shL, uni, skin);
            elR = Arm(shR, uni, skin);

            hipL = Pivot(hips, "PiernaI", new Vector3(-0.085f, 0f, 0f));
            hipR = Pivot(hips, "PiernaD", new Vector3(0.085f, 0f, 0f));
            knL = Leg(hipL, stock, shoe);
            knR = Leg(hipR, stock, shoe);

            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                rends.Add(r);
                r.shadowCastingMode = ShadowCastingMode.On;
            }
            SetVisible(false);
        }

        Transform Arm(Transform sh, Material sleeve, Material skin)
        {
            Part(PrimitiveType.Capsule, sh, new Vector3(0f, -0.24f, 0f), new Vector3(0.075f, 0.25f, 0.075f), sleeve);
            var el = Pivot(sh, "Codo", new Vector3(0f, -0.48f, 0f));
            Part(PrimitiveType.Capsule, el, new Vector3(0f, -0.25f, 0f), new Vector3(0.055f, 0.26f, 0.055f), skin);
            var hand = Pivot(el, "Mano", new Vector3(0f, -0.52f, 0f));
            Part(PrimitiveType.Cube, hand, new Vector3(0f, -0.04f, 0f), new Vector3(0.06f, 0.08f, 0.025f), skin);
            for (int i = 0; i < 4; i++)
            {
                var f = Pivot(hand, "Dedo", new Vector3(-0.022f + i * 0.015f, -0.08f, 0f));
                f.localRotation = Quaternion.Euler(0f, 0f, -6f + i * 4f);
                Part(PrimitiveType.Cube, f, new Vector3(0f, -0.08f, 0f), new Vector3(0.009f, 0.16f, 0.009f), skin);
                fingers.Add(f);
            }
            return el;
        }

        Transform Leg(Transform hip, Material stock, Material shoe)
        {
            Part(PrimitiveType.Capsule, hip, new Vector3(0f, -0.23f, 0f), new Vector3(0.085f, 0.24f, 0.085f), stock);
            var kn = Pivot(hip, "Rodilla", new Vector3(0f, -0.46f, 0f));
            Part(PrimitiveType.Capsule, kn, new Vector3(0f, -0.21f, 0f), new Vector3(0.07f, 0.22f, 0.07f), stock);
            Part(PrimitiveType.Cube, kn, new Vector3(0f, -0.43f, 0.04f), new Vector3(0.075f, 0.05f, 0.19f), shoe);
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

        /// <summary>
        /// speed en m/s; stare: cabeza fija en lookAt; lunge: brazos extendidos (persecución);
        /// crouch: agachada mirando bajo las camas.
        /// </summary>
        public void Animate(float speed, bool stare, Vector3 lookAt, bool lunge, bool crouch, float dt)
        {
            if (!Visible) return;
            float t = Time.time;
            float sp = Mathf.Clamp01(speed / 4f);
            phase += dt * (0.4f + speed * 2.9f);
            float walk = Mathf.Clamp01(speed / 1.1f);
            float swing = Mathf.Sin(phase) * 28f * walk;
            crouchK = Mathf.MoveTowards(crouchK, crouch ? 1f : 0f, dt * 2.5f);
            lungeK = Mathf.MoveTowards(lungeK, lunge ? 1f : 0f, dt * 4f);

            // paso irregular: la pierna izquierda se arrastra
            float drag = Mathf.Max(0f, Mathf.Sin(phase)) * 0.035f * walk;
            hips.localPosition = new Vector3(0f, 0.92f - drag - crouchK * 0.34f + Mathf.Abs(Mathf.Cos(phase)) * 0.025f * sp + Mathf.Sin(t * 1.1f) * 0.006f, 0f);
            hips.localRotation = Quaternion.Euler(0f, Mathf.Sin(phase) * 5f * walk, -drag * 120f);
            float lean = 4f + sp * 22f + lungeK * 10f + crouchK * 55f;
            torso.localRotation = Quaternion.Euler(lean + Mathf.Sin(t * 0.8f) * 1.2f, Mathf.Sin(phase) * 3f * walk, 0f);

            hipL.localRotation = Quaternion.Euler(swing * 0.6f - crouchK * 70f, 0f, 0f);
            hipR.localRotation = Quaternion.Euler(-swing - crouchK * 70f, 0f, 0f);
            knL.localRotation = Quaternion.Euler(Mathf.Max(0f, -Mathf.Sin(phase)) * 18f * walk + 3f + crouchK * 95f, 0f, 0f);
            knR.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(phase)) * 48f * walk + 3f + crouchK * 95f, 0f, 0f);

            if (lungeK > 0.01f)
            {
                Quaternion aL = Quaternion.Euler(-88f + Mathf.Sin(t * 13f) * 6f, 0f, 10f), aR = Quaternion.Euler(-92f + Mathf.Sin(t * 11f) * 6f, 0f, -10f);
                Quaternion iL = Quaternion.Euler(-swing * 0.3f, 0f, 6f), iR = Quaternion.Euler(swing * 0.3f, 0f, -6f);
                shL.localRotation = Quaternion.Slerp(iL, aL, lungeK);
                shR.localRotation = Quaternion.Slerp(iR, aR, lungeK);
                elL.localRotation = Quaternion.Euler(-10f * lungeK, 0f, 0f);
                elR.localRotation = Quaternion.Euler(-10f * lungeK, 0f, 0f);
            }
            else
            {
                float a = -swing * 0.3f;
                shL.localRotation = Quaternion.Euler(a - crouchK * 40f, 0f, 5f + Mathf.Sin(t * 0.9f) * 1.5f);
                shR.localRotation = Quaternion.Euler(-a - crouchK * 60f, 0f, -5f - Mathf.Sin(t * 1.2f) * 1.5f);
                elL.localRotation = Quaternion.Euler(-4f - crouchK * 20f, 0f, 0f);
                elR.localRotation = Quaternion.Euler(-4f - crouchK * 35f, 0f, 0f);
            }
            for (int i = 0; i < fingers.Count; i++)
                fingers[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 7f + i * 1.7f) * (stare ? 14f : 5f) - lungeK * 25f, 0f, -6f + (i % 4) * 4f);

            // cabeza: ladeada mientras observa, espasmos bruscos de vez en cuando
            twitchTimer -= dt;
            if (twitchTimer <= 0f)
            {
                twitchTimer = stare ? Random.Range(1.2f, 3.4f) : Random.Range(2f, 5f);
                twitchRoll = stare ? Random.Range(18f, 42f) * (Random.value < 0.5f ? -1f : 1f) : Random.Range(-14f, 14f);
                twitchYaw = Random.Range(-10f, 10f);
                if (Random.value < 0.35f) snap = 1f;
            }
            float follow = snap > 0f ? 30f : 3f;
            snap = Mathf.MoveTowards(snap, 0f, dt * 4f);
            curRoll = Mathf.Lerp(curRoll, twitchRoll, dt * follow);
            curYaw = Mathf.Lerp(curYaw, twitchYaw, dt * follow);

            Quaternion target = Quaternion.Euler(8f + crouchK * 20f, curYaw, curRoll);
            if (stare || crouchK > 0.5f)
            {
                Vector3 to = lookAt - head.position;
                if (to.sqrMagnitude > 0.01f)
                {
                    Quaternion world = Quaternion.LookRotation(to.normalized, Vector3.up);
                    Quaternion local = Quaternion.Inverse(neck.rotation) * world;
                    Vector3 e = local.eulerAngles;
                    float yaw = Mathf.Clamp(Mathf.DeltaAngle(0f, e.y), -80f, 80f);
                    float pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, e.x), -45f, 50f);
                    target = Quaternion.Euler(pitch, yaw, curRoll * (stare ? 1f : 0.4f));
                }
            }
            head.localRotation = Quaternion.Slerp(head.localRotation, target, dt * (stare ? 5f : 3f));

            for (int i = 0; i < strands.Count; i++)
                strands[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.9f + i) * (3f + sp * 10f) + sp * 18f, 0f, Mathf.Sin(t * 1.3f + i * 2f) * 3f);

            eyeFlicker -= dt;
            if (eyeFlicker <= 0f)
            {
                eyeFlicker = Random.Range(0.06f, 0.4f);
                float k = stare ? Random.Range(0.6f, 1.2f) : (Random.value < 0.6f ? 0f : Random.Range(0.2f, 0.6f));
                MatLib.SetEmission(eyeMat, new Color(0.9f, 0.9f, 0.85f) * k);
            }
        }

        void OnDestroy() { if (eyeMat != null) Destroy(eyeMat); }
    }
}
