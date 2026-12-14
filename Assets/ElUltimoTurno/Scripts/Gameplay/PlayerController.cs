using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>
    /// Controlador en primera persona: movimiento, carrera con resistencia, agacharse, linterna con batería,
    /// interacción, escondites, pasos, respiración y animaciones sutiles de cámara.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movimiento")]
        public float walkSpeed = 2.5f;
        public float runSpeed = 5.0f;
        public float crouchSpeed = 1.3f;
        public float gravity = -15f;
        [Header("Resistencia")]
        public float stamina = 100f;
        public float staminaDrain = 15f;
        public float staminaRegen = 11f;
        [Header("Linterna")]
        public float battery = 85f;
        public float batteryDrain = 0.22f;
        [Header("Interacción")]
        public float reach = 2.3f;

        public CharacterController cc;
        public Transform head;
        public Light flash;
        public bool crouching, hidden, locked, exhausted;
        public HidingSpot hideSpot;
        public Interactable target;
        public bool IsRunning { get; private set; }
        public bool FlashOn { get { return flashOn && battery > 0.5f; } }
        public float Fear;   // 0..1, calculado a partir del peligro

        bool flashOn;
        float yaw, pitch, hideYaw, hidePitch;
        float yVel, bob, stepAcc, regenDelay, landShake;
        float camHeight = 1.62f, curHeight = 1.75f;
        float flashLowTimer;
        Vector3 headBase;
        Camera cam;
        bool wasOutside = true;

        public void Init(Camera c, Vector3 pos, float startYaw)
        {
            cam = c;
            cc = GetComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.33f; cc.center = new Vector3(0f, 0.875f, 0f);
            cc.stepOffset = 0.3f; cc.slopeLimit = 50f; cc.skinWidth = 0.06f; cc.minMoveDistance = 0f;
            Teleport(pos, startYaw);

            head = new GameObject("Cabeza").transform;
            head.SetParent(transform, false);
            head.localPosition = new Vector3(0f, camHeight, 0f);
            headBase = head.localPosition;
            cam.transform.SetParent(head, false);
            cam.transform.localPosition = Vector3.zero;
            cam.transform.localRotation = Quaternion.identity;
            cam.fieldOfView = 70f;

            var fl = new GameObject("Linterna");
            fl.transform.SetParent(transform, false);
            flash = fl.AddComponent<Light>();
            flash.type = LightType.Spot;
            flash.range = 24f; flash.spotAngle = 60f; flash.innerSpotAngle = 28f;
            flash.intensity = 3.2f; flash.color = new Color(1f, 0.95f, 0.86f);
            flash.shadows = LightShadows.Soft; flash.shadowStrength = 0.9f;
            flash.enabled = false;
        }

        public void Teleport(Vector3 pos, float newYaw)
        {
            bool e = cc.enabled;
            cc.enabled = false;
            transform.position = pos;
            yaw = newYaw; pitch = 0f;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            cc.enabled = e;
            yVel = 0f;
        }

        public float Yaw { get { return yaw; } }

        public void SetFlash(bool on, bool sound = true)
        {
            if (!Game.I.inv.Has("linterna")) { flashOn = false; return; }
            flashOn = on;
            if (sound) Game.I.audioMgr.Play2D("flash_click", 0.7f);
        }

        public void ForceLook(float newYaw, float newPitch)
        {
            yaw = newYaw; pitch = newPitch;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || cam == null) return;
            float dt = Time.deltaTime;
            UpdateFlashlight(dt);
            UpdateFear(dt);

            if (!g.CanControl || locked)
            {
                target = null;
                IsRunning = false;
                return;
            }

            if (hidden) { UpdateHidden(dt); return; }

            // mirar
            Vector2 look = GameInput.Look * Settings.Sensitivity;
            yaw += look.x;
            pitch += Settings.InvertY ? look.y : -look.y;
            pitch = Mathf.Clamp(pitch, -85f, 85f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // agacharse
            bool wantCrouch = GameInput.Crouch;
            if (!wantCrouch && crouching)
            {
                if (Physics.SphereCast(transform.position + Vector3.up * 0.9f, 0.3f, Vector3.up, out RaycastHit _, 0.9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    wantCrouch = true;
            }
            crouching = wantCrouch;
            float targetH = crouching ? 1.1f : 1.75f;
            curHeight = Mathf.MoveTowards(curHeight, targetH, dt * 4f);
            cc.height = curHeight;
            cc.center = new Vector3(0f, curHeight * 0.5f, 0f);
            float targetCam = crouching ? 0.98f : 1.62f;
            camHeight = Mathf.MoveTowards(camHeight, targetCam, dt * 3.5f);

            // moverse
            Vector2 mv = GameInput.Move;
            bool moving = mv.sqrMagnitude > 0.01f;
            bool wantsRun = GameInput.Run && moving && !crouching && mv.y > 0.1f;
            if (exhausted && stamina > 30f) exhausted = false;
            IsRunning = wantsRun && !exhausted && stamina > 0f;
            if (IsRunning)
            {
                stamina -= staminaDrain * dt;
                regenDelay = 1.1f;
                if (stamina <= 0f) { stamina = 0f; exhausted = true; }
            }
            else
            {
                regenDelay -= dt;
                if (regenDelay <= 0f) stamina = Mathf.Min(100f, stamina + staminaRegen * dt * (moving ? 0.6f : 1f));
            }
            float speed = crouching ? crouchSpeed : (IsRunning ? runSpeed : walkSpeed);
            if (exhausted) speed = Mathf.Min(speed, walkSpeed * 0.85f);
            Vector3 dir = transform.right * mv.x + transform.forward * mv.y;
            Vector3 vel = dir * speed;
            if (cc.isGrounded && yVel < 0f) yVel = -2f;
            yVel += gravity * dt;
            vel.y = yVel;
            Vector3 before = transform.position;
            cc.Move(vel * dt);
            Vector3 moved = transform.position - before; moved.y = 0f;
            float horiz = moved.magnitude;

            // pasos y balanceo de cámara
            float stride = crouching ? 0.55f : (IsRunning ? 1.05f : 0.78f);
            if (cc.isGrounded && horiz > 0.0005f)
            {
                bob += horiz / stride * Mathf.PI;
                stepAcc += horiz;
                if (stepAcc >= stride)
                {
                    stepAcc = 0f;
                    bool outside = g.CurrentZone == "exterior";
                    string clip = outside ? ("step_out" + Random.Range(0, 2)) : ("step" + Random.Range(0, 4));
                    float vol = crouching ? 0.15f : (IsRunning ? 0.65f : 0.38f);
                    g.audioMgr.Play3D(clip, transform.position, vol, Random.Range(0.9f, 1.1f), 14f);
                    float noise = crouching ? 0f : (IsRunning ? 12f : 3.5f);
                    if (noise > 0f) g.Noise(transform.position, noise);
                }
            }
            float bobAmt = crouching ? 0.018f : (IsRunning ? 0.06f : 0.035f);
            float bobY = Mathf.Sin(bob) * bobAmt * Mathf.Clamp01(horiz / (speed * dt + 0.0001f));
            float bobX = Mathf.Cos(bob * 0.5f) * bobAmt * 0.6f * Mathf.Clamp01(horiz / (speed * dt + 0.0001f));
            float shake = Fear * 0.006f;
            Vector3 jitter = new Vector3((Mathf.PerlinNoise(Time.time * 9f, 1f) - 0.5f) * shake, (Mathf.PerlinNoise(Time.time * 9f, 5f) - 0.5f) * shake, 0f);
            head.localPosition = Vector3.Lerp(head.localPosition, new Vector3(bobX, camHeight + bobY, 0f) + jitter, dt * 14f);
            float roll = -mv.x * 1.6f + Mathf.Sin(bob * 0.5f) * (IsRunning ? 0.8f : 0.3f);
            head.localRotation = Quaternion.Euler(pitch, 0f, roll);
            float fov = IsRunning ? 75f : 70f;
            fov += Fear * 4f;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, dt * 4f);

            // linterna (tecla)
            if (GameInput.Flashlight) SetFlash(!flashOn);

            // interacción
            target = null;
            RaycastHit hit;
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var it = hit.collider.GetComponentInParent<Interactable>();
                if (it != null && it.Available && it.enabled) target = it;
            }
            if (target != null && GameInput.Interact) target.Interact(this);

            bool outsideNow = g.CurrentZone == "exterior";
            if (outsideNow != wasOutside) wasOutside = outsideNow;
        }

        void LateUpdate()
        {
            if (flash == null || head == null) return;
            flash.transform.position = head.position + head.rotation * new Vector3(0.16f, -0.14f, 0.15f);
            flash.transform.rotation = Quaternion.Slerp(flash.transform.rotation, head.rotation, Time.deltaTime * 14f);
        }

        void UpdateFlashlight(float dt)
        {
            var g = Game.I;
            bool on = flashOn && g.inv.Has("linterna");
            if (on)
            {
                battery = Mathf.Max(0f, battery - batteryDrain * dt);
                if (battery <= 0f && g.inv.Count("pilas") > 0)
                {
                    g.inv.Remove("pilas");
                    battery = 40f;
                    g.ui.Toast("Batería agotada: has cambiado las pilas (+40%).");
                    g.audioMgr.Play2D("flash_click", 0.8f);
                }
            }
            float k = 1f;
            if (battery <= 0.5f) k = 0.07f;
            else if (battery < 10f)
            {
                flashLowTimer -= dt;
                if (flashLowTimer <= 0f) flashLowTimer = Random.Range(0.05f, 0.5f);
                k = flashLowTimer < 0.08f ? 0.15f : 0.6f;
            }
            flash.enabled = on;
            flash.intensity = 3.2f * k;
        }

        public void AddBattery(float amount)
        {
            battery = Mathf.Min(100f, battery + amount);
        }

        void UpdateFear(float dt)
        {
            var g = Game.I;
            float danger = g.ThreatDanger;
            Fear = Mathf.Lerp(Fear, danger, dt * 2f);
            var a = g.audioMgr;
            float run = 1f - stamina / 100f;
            a.breathTarget = g.state == GState.Playing ? Mathf.Clamp01(run * 0.55f + Fear * 0.45f + (hidden ? 0.25f : 0f)) : 0f;
            a.breathPitch = 1f + Fear * 0.25f + run * 0.15f;
            a.heartTarget = g.state == GState.Playing ? Mathf.Clamp01((Fear - 0.2f) * 1.1f) : 0f;
            a.heartPitch = 1f + Fear * 0.6f;
        }

        // ================================================================ escondites
        public void EnterHide(HidingSpot spot)
        {
            hidden = true;
            hideSpot = spot;
            hideYaw = 0f; hidePitch = 0f;
            cc.enabled = false;
            crouching = false;
            head.position = spot.camPoint.position;
            head.rotation = spot.camPoint.rotation;
            Game.I.audioMgr.Play3D("door_open", spot.transform.position, 0.4f, 1.5f);
            Game.I.ui.Toast("Te has escondido. Contén la respiración" + (FlashOn ? " y apaga la linterna (F)." : "."));
        }

        void UpdateHidden(float dt)
        {
            Vector2 look = GameInput.Look * Settings.Sensitivity;
            hideYaw = Mathf.Clamp(hideYaw + look.x, -40f, 40f);
            hidePitch = Mathf.Clamp(hidePitch + (Settings.InvertY ? look.y : -look.y), -30f, 30f);
            head.position = hideSpot.camPoint.position;
            head.rotation = hideSpot.camPoint.rotation * Quaternion.Euler(hidePitch, hideYaw, 0f);
            stamina = Mathf.Min(100f, stamina + staminaRegen * dt);
            if (GameInput.Flashlight) SetFlash(!flashOn);
            target = null;
            if (GameInput.Interact) ExitHide();
        }

        public void ExitHide()
        {
            if (!hidden) return;
            var spot = hideSpot;
            hidden = false;
            hideSpot = null;
            Vector3 exit = spot.exitPos;
            Teleport(exit, spot.exitYaw);
            cc.enabled = true;
            head.localPosition = new Vector3(0f, camHeight, 0f);
            head.localRotation = Quaternion.identity;
            Game.I.audioMgr.Play3D("door_open", spot.transform.position, 0.4f, 1.4f);
        }

        public string HidePrompt { get { return hidden ? "Salir del escondite" : null; } }
    }
}
