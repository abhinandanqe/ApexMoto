using UnityEngine;
using UnityEngine.InputSystem;

namespace ApexMoto
{
    public enum SandboxWeapon
    {
        Pistol,
        AssaultRifle,
        RPG
    }

    /// <summary>
    /// On-foot player character controller for Indian-Bikes-style open-world sandbox:
    /// walk, sprint, jump, aim/shoot Pistol/Rifle/RPG, and enter/exit any spawned Bike or Car.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerAvatar : MonoBehaviour
    {
        public static PlayerAvatar Instance { get; private set; }

        public bool IsOnFoot { get; private set; }
        public BikeController NearbyVehicle { get; private set; }
        public BikeController DrivenVehicle { get; private set; }
        public SandboxWeapon CurrentWeapon { get; private set; } = SandboxWeapon.AssaultRifle;

        private CharacterController _cc;
        private Transform _visualRoot;
        private Vector2 _moveInput;
        private Vector3 _velocity;
        private float _yaw;
        private float _pitch = 10f;
        private float _fireCooldown;

        private void Awake()
        {
            Instance = this;
            _cc = GetComponent<CharacterController>();
            _cc.radius = 0.38f;
            _cc.height = 1.82f;
            _cc.center = new Vector3(0f, 0.92f, 0f);

            _visualRoot = new GameObject("OnFootVisual").transform;
            _visualRoot.SetParent(transform, false);
            Material leather = Garage.MakePBR(new Color(0.12f, 0.18f, 0.30f), 0.05f, 0.4f);
            Material visor = Garage.MakePBR(Color.black, 0.2f, 0.9f);
            Material chrome = Garage.MakePBR(new Color(0.22f, 0.22f, 0.24f), 0.3f, 0.4f);
            Garage.BuildRider(_visualRoot, new Color(0.82f, 0.22f, 0.14f), leather, visor, chrome, false);
            SetOnFoot(false);
        }

        public void SetOnFoot(bool onFoot)
        {
            IsOnFoot = onFoot;
            _cc.enabled = onFoot;
            _visualRoot.gameObject.SetActive(onFoot);
            if (onFoot && DrivenVehicle != null)
            {
                DrivenVehicle.SetControlsActive(false);
                DrivenVehicle = null;
            }
            if (CameraFollow.Instance != null)
                CameraFollow.Instance.SetTarget(onFoot ? transform : (DrivenVehicle != null ? DrivenVehicle.transform : null));
        }

        public void MountVehicle(BikeController veh)
        {
            if (veh == null) return;
            IsOnFoot = false;
            _cc.enabled = false;
            _visualRoot.gameObject.SetActive(false);
            DrivenVehicle = veh;
            veh.SetControlsActive(true);
            CameraFollow.Instance?.SetTarget(veh.transform);
        }

        public void ExitCurrentVehicle()
        {
            if (DrivenVehicle == null) return;
            Vector3 exitPos = DrivenVehicle.transform.position - DrivenVehicle.transform.right * 1.8f + Vector3.up * 0.4f;
            DrivenVehicle.SetControlsActive(false);
            DrivenVehicle = null;
            transform.position = exitPos;
            SetOnFoot(true);
            MotoAudioSynth.Instance?.UpdateEngine(0f, 0f, false);
        }

        public void SetMoveInput(Vector2 mv) => _moveInput = Vector2.ClampMagnitude(mv, 1f);
        public void AddLookDelta(Vector2 d)
        {
            _yaw += d.x * 0.22f;
            _pitch = Mathf.Clamp(_pitch - d.y * 0.22f, -35f, 55f);
        }
        public void TriggerJump()
        {
            if (IsOnFoot && _cc.isGrounded) _velocity.y = 8.2f;
        }
        public void CycleWeapon()
        {
            CurrentWeapon = (SandboxWeapon)(((int)CurrentWeapon + 1) % 3);
        }

        public void FireWeapon()
        {
            if (!IsOnFoot || _fireCooldown > 0f) return;
            _fireCooldown = CurrentWeapon == SandboxWeapon.AssaultRifle ? 0.14f : (CurrentWeapon == SandboxWeapon.Pistol ? 0.32f : 1.1f);

            Camera cam = Camera.main;
            Vector3 origin = cam != null ? cam.transform.position : transform.position + Vector3.up * 1.5f;
            Vector3 dir = cam != null ? cam.transform.forward : transform.forward;

            if (CurrentWeapon == SandboxWeapon.RPG)
            {
                MotoAudioSynth.Instance?.PlayGunshot();
                if (Physics.Raycast(origin, dir, out RaycastHit hit, 140f))
                    TriggerExplosion(hit.point);
                else
                    TriggerExplosion(origin + dir * 70f);
                return;
            }

            MotoAudioSynth.Instance?.PlayGunshot();
            if (Physics.Raycast(origin, dir, out RaycastHit bHit, 110f))
            {
                Rigidbody rb = bHit.collider.GetComponentInParent<Rigidbody>();
                if (rb != null) rb.AddForceAtPosition(dir * 650f, bHit.point, ForceMode.Impulse);
            }
        }

        private void TriggerExplosion(Vector3 pos)
        {
            MotoAudioSynth.Instance?.PlayExplosion();
            CameraFollow.Instance?.TriggerCrashShake(0.55f);
            Collider[] cols = Physics.OverlapSphere(pos, 12f);
            foreach (Collider c in cols)
            {
                Rigidbody rb = c.GetComponentInParent<Rigidbody>();
                if (rb != null) rb.AddExplosionForce(18000f, pos, 12f, 2.5f);
            }
            GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(flash.GetComponent<Collider>());
            flash.transform.position = pos;
            flash.transform.localScale = Vector3.one * 6f;
            flash.GetComponent<Renderer>().sharedMaterial = Garage.MakePBR(new Color(1f, 0.4f, 0.05f), 0f, 0.3f, new Color(1.6f, 0.7f, 0.1f));
            Destroy(flash, 0.25f);
        }

        private void Update()
        {
            if (!IsOnFoot) return;
            float dt = Time.deltaTime;
            _fireCooldown = Mathf.Max(0f, _fireCooldown - dt);

            if (Keyboard.current != null)
            {
                Vector2 km = Vector2.zero;
                if (Keyboard.current.wKey.isPressed) km.y += 1f;
                if (Keyboard.current.sKey.isPressed) km.y -= 1f;
                if (Keyboard.current.dKey.isPressed) km.x += 1f;
                if (Keyboard.current.aKey.isPressed) km.x -= 1f;
                if (km.sqrMagnitude > 0.01f) _moveInput = km.normalized;
                if (Keyboard.current.spaceKey.wasPressedThisFrame) TriggerJump();
            }

            Vector3 fwd = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
            Vector3 move = (fwd * _moveInput.y + right * _moveInput.x) * (_moveInput.magnitude > 0.8f ? 8.5f : 5.5f);

            if (_cc.isGrounded && _velocity.y < 0f) _velocity.y = -2f;
            _velocity.y -= 21f * dt;
            _cc.Move((move + Vector3.up * _velocity.y) * dt);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

            // Detect nearest vehicle
            NearbyVehicle = null;
            float best = 20f;
            for (int i = 0; i < BikeController.AllVehicles.Count; i++)
            {
                BikeController v = BikeController.AllVehicles[i];
                if (v == null) continue;
                float sq = (v.transform.position - transform.position).sqrMagnitude;
                if (sq < best) { best = sq; NearbyVehicle = v; }
            }
        }
    }
}