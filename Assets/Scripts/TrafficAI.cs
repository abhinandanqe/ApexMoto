using System.Collections.Generic;
using UnityEngine;

namespace ApexMoto
{
    /// <summary>
    /// Pooled AI Traffic car following city and highway loop waypoints with forward gap braking.
    /// </summary>
    public class TrafficAI : MonoBehaviour
    {
        public static readonly List<TrafficAI> ActiveCars = new List<TrafficAI>();

        public float cruiseSpeed = 16f;
        private Vector3[] _waypoints;
        private int _wpIndex;
        private float _laneOffset;

        private void OnEnable() => ActiveCars.Add(this);
        private void OnDisable() => ActiveCars.Remove(this);

        public void InitRoute(Vector3[] waypoints, int startIndex, float laneOffset)
        {
            _waypoints = waypoints;
            _wpIndex = startIndex % waypoints.Length;
            _laneOffset = laneOffset;
        }

        public static GameObject CreateCarModel(Color bodyColor)
        {
            GameObject root = new GameObject("TrafficCar");
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.72f, 0f);
            col.size = new Vector3(1.9f, 1.35f, 4.2f);

            Material bodyMat = Garage.MakePBR(bodyColor, 0.6f, 0.85f);
            Material glassMat = Garage.MakePBR(new Color(0.08f, 0.10f, 0.14f), 0.3f, 0.95f);
            Material tireMat = Garage.MakePBR(new Color(0.07f, 0.07f, 0.08f), 0f, 0.22f);
            Material headMat = Garage.MakePBR(Color.white, 0.1f, 0.9f, new Color(1.2f, 1.15f, 0.9f));
            Material tailMat = Garage.MakePBR(Color.red, 0.1f, 0.8f, new Color(1.1f, 0.08f, 0.08f));

            CarPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.52f, 0f), new Vector3(1.88f, 0.56f, 4.15f), bodyMat);
            CarPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 1.02f, -0.18f), new Vector3(1.62f, 0.48f, 2.05f), glassMat);
            CarPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.56f, 2.09f), new Vector3(1.50f, 0.14f, 0.05f), headMat);
            CarPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.56f, -2.09f), new Vector3(1.50f, 0.14f, 0.05f), tailMat);

            Vector3[] wp = { new Vector3(-0.92f, 0.34f, 1.32f), new Vector3(0.92f, 0.34f, 1.32f), new Vector3(-0.92f, 0.34f, -1.32f), new Vector3(0.92f, 0.34f, -1.32f) };
            for (int i = 0; i < 4; i++)
            {
                Transform t = CarPart(root.transform, PrimitiveType.Cylinder, wp[i], new Vector3(0.68f, 0.14f, 0.68f), tireMat);
                t.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            root.AddComponent<TrafficAI>();
            return root;
        }

        private static Transform CarPart(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        private void Update()
        {
            if (_waypoints == null || _waypoints.Length == 0) return;

            Vector3 wp = _waypoints[_wpIndex];
            Vector3 nextWp = _waypoints[(_wpIndex + 1) % _waypoints.Length];
            Vector3 segDir = (nextWp - wp).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, segDir);
            Vector3 targetPos = wp + right * _laneOffset;

            Vector3 toTarget = targetPos - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude < 5.0f)
            {
                _wpIndex = (_wpIndex + 1) % _waypoints.Length;
                return;
            }

            // Simple forward spacing check to avoid piling into car ahead
            float speed = cruiseSpeed;
            if (Physics.Raycast(transform.position + Vector3.up * 0.7f, transform.forward, out RaycastHit hit, 10f))
            {
                if (hit.collider.GetComponent<TrafficAI>() != null)
                    speed = 0f;
            }

            Quaternion look = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 4.5f);
            transform.position += transform.forward * (speed * Time.deltaTime);
        }
    }
}