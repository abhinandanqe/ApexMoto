using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ApexMoto
{
    /// <summary>
    /// Universal WheelCollider vehicle physics (FixedUpdate) supporting 2-wheel motorcycles
    /// (with lean & wheelie balance) and 4-wheel SUVs/Supercars/Monster Trucks.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class BikeController : MonoBehaviour
    {
        public static BikeController Instance { get; private set; }
        public static readonly List<BikeController> AllVehicles = new List<BikeController>();

        public BikeSpec Spec { get; private set; }
        public float CurrentSpeedKmh { get; private set; }
        public float WheelieTimer { get; private set; }
        public float AirTime { get; private set; }
        public bool IsGrounded { get; private set; }
        public float LeanAngleDeg { get; private set; }
        public bool IsPlayerDriving { get; private set; }

        private Rigidbody _rb;
        private WheelCollider[] _wheels;
        private Transform _visualRoot;
        private Transform _frontWheelVis;
        private Transform _rearWheelVis;
        private Transform _handlebarPivot;
        private Transform _riderPivot;

        private float _topSpeedKmh = 165f;
        private float _maxTorque = 1450f;
        private float _handlingMult = 1.0f;

        private float _throttleInput;
        private float _brakeInput;
        private float _leanInput;
        private float _touchGas;
        private float _touchBrake;
        private float _touchLeanLeft;
        private float _touchLeanRight;
        private float _currentSteer;
        private float _wheelSpin;

        private void OnEnable() => AllVehicles.Add(this);
        private void OnDisable() => AllVehicles.Remove(this);

        private void Awake()
        {
            if (Instance == null) Instance = this;
            _rb = GetComponent<Rigidbody>();
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _visualRoot = new GameObject("BikeVisualRoot").transform;
            _visualRoot.SetParent(transform, false);
        }

        public static BikeController SpawnCustomVehicle(BikeSpec spec, Vector3 pos, Quaternion rot)
        {
            GameObject go = new GameObject("Vehicle_" + spec.name);
            go.transform.SetPositionAndRotation(pos, rot);
            BikeController bc = go.AddComponent<BikeController>();
            bc.ConfigureVehicle(spec, spec.baseTopSpeedKmh, spec.baseMotorTorque, spec.baseHandling);
            return bc;
        }

        public void ApplySelectedBikeFromGarage()
        {
            if (Garage.Instance == null) return;
            int idx = SaveManager.GetSelectedBike();
            BikeSpec spec = Garage.Instance.GetBike(idx);
            ConfigureVehicle(spec, Garage.Instance.GetEffectiveTopSpeed(idx), Garage.Instance.GetEffectiveTorque(idx), Garage.Instance.GetEffectiveHandling(idx));
        }

        public void ConfigureVehicle(BikeSpec spec, float topSpeed, float torque, float handling)
        {
            Spec = spec;
            _topSpeedKmh = topSpeed;
            _maxTorque = torque;
            _handlingMult = handling;

            _rb.mass = spec.isFourWheeler ? 1100f : 210f;
            _rb.centerOfMass = new Vector3(0f, spec.isFourWheeler ? 0.45f : 0.36f, 0.04f);
            _rb.linearDamping = 0.06f;
            _rb.angularDamping = spec.isFourWheeler ? 0.35f : 0.8f;

            RebuildColliders(spec);
            Garage.BuildVehicleVisuals(_visualRoot, spec, out _frontWheelVis, out _rearWheelVis, out _handlebarPivot, out _riderPivot);
        }

        public void SetControlsActive(bool active)
        {
            IsPlayerDriving = active;
            if (active) Instance = this;
            if (!active)
            {
                _touchGas = 0f;
                _touchBrake = 0f;
                _touchLeanLeft = 0f;
                _touchLeanRight = 0f;
            }
        }

        public void SetTouchGas(bool held) => _touchGas = held ? 1f : 0f;
        public void SetTouchBrake(bool held) => _touchBrake = held ? 1f : 0f;
        public void SetTouchLeanLeft(bool held) => _touchLeanLeft = held ? 1f : 0f;
        public void SetTouchLeanRight(bool held) => _touchLeanRight = held ? 1f : 0f;

        public void TeleportTo(Vector3 pos, Quaternion rot)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(pos, rot);
        }

        private void RebuildColliders(BikeSpec spec)
        {
            foreach (Collider c in GetComponents<Collider>()) Destroy(c);
            foreach (Transform ch in transform)
            {
                if (ch.name.StartsWith("WheelCol_")) Destroy(ch.gameObject);
            }

            BoxCollider chassisCol = gameObject.AddComponent<BoxCollider>();
            if (spec.isFourWheeler)
            {
                float lift = spec.style == BikeStyle.MonsterTruck ? 0.55f : 0f;
                chassisCol.center = new Vector3(0f, 0.72f + lift, 0f);
                chassisCol.size = new Vector3(1.85f, 0.85f, 4.0f);
                float r = spec.style == BikeStyle.MonsterTruck ? 0.68f : (spec.style == BikeStyle.OffroadSUV ? 0.44f : 0.36f);
                _wheels = new WheelCollider[]
                {
                    CreateWheelCol("WheelCol_FL", new Vector3(-0.92f, r, 1.32f), r),
                    CreateWheelCol("WheelCol_FR", new Vector3(0.92f, r, 1.32f), r),
                    CreateWheelCol("WheelCol_RL", new Vector3(-0.92f, r, -1.32f), r),
                    CreateWheelCol("WheelCol_RR", new Vector3(0.92f, r, -1.32f), r)
                };
            }
            else
            {
                chassisCol.center = new Vector3(0f, 0.68f, 0.02f);
                chassisCol.size = new Vector3(0.46f, 0.65f, 1.65f);
                _wheels = new WheelCollider[]
                {
                    CreateWheelCol("WheelCol_F", new Vector3(0f, 0.34f, 0.74f), 0.34f),
                    CreateWheelCol("WheelCol_R", new Vector3(0f, 0.34f, -0.74f), 0.34f)
                };
            }
        }

        private WheelCollider CreateWheelCol(string name, Vector3 pos, float radius)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            WheelCollider wc = go.AddComponent<WheelCollider>();
            wc.radius = radius;
            wc.mass = Spec.isFourWheeler ? 35f : 18f;
            wc.suspensionDistance = Spec.isFourWheeler ? 0.22f : 0.16f;
            JointSpring sp = wc.suspensionSpring;
            sp.spring = Spec.isFourWheeler ? 38000f : 18000f;
            sp.damper = Spec.isFourWheeler ? 4500f : 2200f;
            sp.targetPosition = 0.5f;
            wc.suspensionSpring = sp;

            WheelFrictionCurve fwd = wc.forwardFriction;
            fwd.stiffness = 1.65f;
            wc.forwardFriction = fwd;
            WheelFrictionCurve side = wc.sidewaysFriction;
            side.stiffness = 1.90f;
            wc.sidewaysFriction = side;
            return wc;
        }

        private void Update()
        {
            if (IsPlayerDriving) ReadCombinedInput();
            AnimateVisuals(Time.deltaTime);

            if (IsPlayerDriving && MotoAudioSynth.Instance != null)
                MotoAudioSynth.Instance.UpdateEngine(CurrentSpeedKmh, _throttleInput, true);
        }

        private void FixedUpdate()
        {
            if (_wheels == null || _wheels.Length == 0) return;

            if (!IsPlayerDriving)
            {
                foreach (WheelCollider w in _wheels)
                {
                    w.motorTorque = 0f;
                    w.brakeTorque = 3200f;
                }
                if (!Spec.isFourWheeler) StabilizeBike();
                return;
            }

            CurrentSpeedKmh = _rb.linearVelocity.magnitude * 3.6f;
            float speedFactor = Mathf.Clamp01(CurrentSpeedKmh / 140f);
            float maxSteer = Mathf.Lerp(Spec.isFourWheeler ? 34f : 26f, 10f, speedFactor) * _handlingMult;
            _currentSteer = Mathf.Lerp(_currentSteer, _leanInput * maxSteer, Time.fixedDeltaTime * 9f);

            float speedRatio = CurrentSpeedKmh / _topSpeedKmh;
            float torque = speedRatio < 1f ? _throttleInput * _maxTorque * (1f - speedRatio * 0.3f) : 0f;
            float brakeT = _brakeInput * (Spec.isFourWheeler ? 4200f : 2800f);

            // Reverse gear if stopped & holding brake on 4-wheelers
            if (Spec.isFourWheeler && _brakeInput > 0.5f && CurrentSpeedKmh < 4f && Vector3.Dot(_rb.linearVelocity, transform.forward) <= 0.5f)
            {
                torque = -_maxTorque * 0.55f;
                brakeT = 0f;
            }

            if (Spec.isFourWheeler)
            {
                _wheels[0].steerAngle = _currentSteer;
                _wheels[1].steerAngle = _currentSteer;
                _wheels[2].motorTorque = torque;
                _wheels[3].motorTorque = torque;
                for (int i = 0; i < 4; i++) _wheels[i].brakeTorque = brakeT;
            }
            else
            {
                _wheels[0].steerAngle = _currentSteer;
                _wheels[1].motorTorque = torque;
                _wheels[0].brakeTorque = brakeT * 1.15f;
                _wheels[1].brakeTorque = brakeT * 0.85f;
                if (_throttleInput > 0.6f && CurrentSpeedKmh > 12f && CurrentSpeedKmh < _topSpeedKmh * 0.72f)
                    _rb.AddRelativeTorque(Vector3.left * (_throttleInput * 420f), ForceMode.Force);
                StabilizeBike();
            }

            bool anyGrounded = false;
            for (int i = 0; i < _wheels.Length; i++)
            {
                if (_wheels[i].GetGroundHit(out _)) anyGrounded = true;
            }
            IsGrounded = anyGrounded;

            if (!IsGrounded)
            {
                AirTime += Time.fixedDeltaTime;
                if (MissionManager.Instance != null && AirTime > 0.35f)
                    MissionManager.Instance.AddStuntPoints(Mathf.RoundToInt(AirTime * 45f * Time.fixedDeltaTime * 10f));
            }
            else AirTime = 0f;

            if (!Spec.isFourWheeler && !_wheels[0].GetGroundHit(out _) && _wheels[1].GetGroundHit(out _) && CurrentSpeedKmh > 25f)
            {
                WheelieTimer += Time.fixedDeltaTime;
                if (MissionManager.Instance != null && WheelieTimer > 0.4f)
                    MissionManager.Instance.AddStuntPoints(4);
            }
            else WheelieTimer = 0f;
        }

        private void StabilizeBike()
        {
            Vector3 torqueAxis = Vector3.Cross(transform.up, Vector3.up);
            _rb.AddTorque(torqueAxis * 1650f - _rb.angularVelocity * 180f, ForceMode.Force);
            Vector3 e = _rb.rotation.eulerAngles;
            float pitch = Mathf.Clamp(e.x > 180f ? e.x - 360f : e.x, -34f, 34f);
            float roll = Mathf.Clamp(e.z > 180f ? e.z - 360f : e.z, -28f, 28f);
            _rb.MoveRotation(Quaternion.Euler(pitch, e.y, roll));
        }

        private void AnimateVisuals(float dt)
        {
            if (!Spec.isFourWheeler)
            {
                float targetLean = IsPlayerDriving ? -_leanInput * Mathf.Lerp(10f, 32f, Mathf.Clamp01(CurrentSpeedKmh / 90f)) : 0f;
                LeanAngleDeg = Mathf.Lerp(LeanAngleDeg, targetLean, dt * 8f);
                if (_visualRoot != null) _visualRoot.localRotation = Quaternion.Euler(0f, 0f, LeanAngleDeg);
                if (_riderPivot != null)
                {
                    _riderPivot.gameObject.SetActive(IsPlayerDriving);
                    _riderPivot.localRotation = Quaternion.Euler(_throttleInput * 6f - _brakeInput * 5f, 0f, LeanAngleDeg * 0.25f);
                }
                if (_handlebarPivot != null) _handlebarPivot.localRotation = Quaternion.Euler(0f, _currentSteer * 0.85f, 0f);
            }

            float wheelCirc = 2f * Mathf.PI * 0.34f;
            _wheelSpin += (CurrentSpeedKmh / 3.6f / wheelCirc) * 360f * dt;
            if (_frontWheelVis != null) _frontWheelVis.localRotation = Quaternion.Euler(_wheelSpin, 0f, 0f);
            if (_rearWheelVis != null) _rearWheelVis.localRotation = Quaternion.Euler(_wheelSpin, 0f, 0f);
        }

        private void ReadCombinedInput()
        {
            float kbGas = 0f, kbBrake = 0f, kbLean = 0f;
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) kbGas = 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) kbBrake = 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbLean += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbLean -= 1f;
            }
            float tiltLean = 0f;
            if (SaveManager.IsTiltEnabled() && Accelerometer.current != null)
            {
                if (!Accelerometer.current.enabled) InputSystem.EnableDevice(Accelerometer.current);
                tiltLean = Mathf.Clamp(Accelerometer.current.acceleration.ReadValue().x * 2.1f, -1f, 1f);
            }
            _throttleInput = Mathf.Max(_touchGas, kbGas);
            _brakeInput = Mathf.Max(_touchBrake, kbBrake);
            _leanInput = Mathf.Clamp((_touchLeanRight - _touchLeanLeft) + kbLean + tiltLean, -1f, 1f);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!IsPlayerDriving) return;
            float impact = collision.relativeVelocity.magnitude;
            if (impact > 7.5f)
            {
                MotoAudioSynth.Instance?.PlayCrash(impact / 28f);
                CameraFollow.Instance?.TriggerCrashShake(Mathf.Clamp01(impact / 30f) * 0.45f);
            }
        }
    }
}