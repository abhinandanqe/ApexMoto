using UnityEngine;

namespace ApexMoto
{
    public class CameraFollow : MonoBehaviour
    {
        public static CameraFollow Instance { get; private set; }

        public Transform target;
        public float baseFov = 60f;
        public float maxFov = 84f;

        private Camera _cam;
        private Vector3 _velocity;
        private float _shakeAmount;
        private bool _garageMode = true;

        private void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
        }

        public void SetGarageMode(bool garage) => _garageMode = garage;
        public void SetTarget(Transform t) => target = t;
        public void TriggerCrashShake(float amount) => _shakeAmount = Mathf.Max(_shakeAmount, amount);

        private void LateUpdate()
        {
            if (target == null && BikeController.Instance != null)
                target = BikeController.Instance.transform;
            if (target == null || _cam == null) return;

            if (_garageMode)
            {
                float t = Time.time * 0.42f;
                Vector3 orbit = target.position + new Vector3(Mathf.Sin(t) * 3.6f, 1.45f, Mathf.Cos(t) * 3.6f);
                transform.position = Vector3.Lerp(transform.position, orbit, Time.deltaTime * 6f);
                transform.LookAt(target.position + Vector3.up * 0.72f);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, 48f, Time.deltaTime * 6f);
                return;
            }

            bool onFoot = PlayerAvatar.Instance != null && PlayerAvatar.Instance.IsOnFoot;
            BikeController driven = PlayerAvatar.Instance != null ? PlayerAvatar.Instance.DrivenVehicle : BikeController.Instance;
            bool isFourWheeler = !onFoot && driven != null && driven.Spec.isFourWheeler;
            float speedKmh = (!onFoot && driven != null) ? driven.CurrentSpeedKmh : 0f;
            float speedNorm = Mathf.Clamp01(speedKmh / 210f);

            float desiredFov = onFoot ? 60f : Mathf.Lerp(baseFov, maxFov, speedNorm);
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, desiredFov, Time.deltaTime * 5.5f);

            Vector3 offset = onFoot
                ? new Vector3(0.45f, 1.85f, -3.4f)
                : (isFourWheeler ? new Vector3(0f, 3.1f, -6.8f) : new Vector3(0f, 2.25f, -4.6f));

            Vector3 flatFwd = new Vector3(target.forward.x, 0f, target.forward.z).normalized;
            if (flatFwd.sqrMagnitude < 0.01f) flatFwd = Vector3.forward;
            Quaternion flatRot = Quaternion.LookRotation(flatFwd, Vector3.up);

            Vector3 desiredPos = target.position + flatRot * offset;
            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, onFoot ? 0.07f : 0.11f);

            _shakeAmount = Mathf.MoveTowards(_shakeAmount, 0f, Time.deltaTime * 1.4f);
            if (_shakeAmount > 0.002f)
                transform.position += Random.insideUnitSphere * _shakeAmount;

            Vector3 lookPoint = target.position + Vector3.up * (onFoot ? 1.45f : 1.05f) + flatFwd * (onFoot ? 8f : Mathf.Lerp(4f, 9f, speedNorm));
            transform.LookAt(lookPoint);
        }
    }
}