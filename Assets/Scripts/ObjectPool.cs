using System;
using System.Collections.Generic;
using UnityEngine;

namespace ApexMoto
{
    /// <summary>
    /// Lightweight mobile-friendly Object Pool to reuse Coins, Traffic Vehicles,
    /// and Spark VFX without runtime Instantiate/Destroy GC allocations.
    /// </summary>
    public class ObjectPool : MonoBehaviour
    {
        private readonly Dictionary<string, Queue<GameObject>> _pools = new Dictionary<string, Queue<GameObject>>();
        private readonly Dictionary<string, Transform> _containers = new Dictionary<string, Transform>();

        public void Prewarm(string key, Func<GameObject> factory, int count)
        {
            if (!_pools.ContainsKey(key))
            {
                _pools[key] = new Queue<GameObject>();
                GameObject holder = new GameObject("Pool_" + key);
                holder.transform.SetParent(transform, false);
                _containers[key] = holder.transform;
            }

            for (int i = 0; i < count; i++)
            {
                GameObject item = factory();
                item.transform.SetParent(_containers[key], false);
                item.SetActive(false);
                _pools[key].Enqueue(item);
            }
        }

        public GameObject Spawn(string key, Func<GameObject> fallbackFactory, Vector3 position, Quaternion rotation)
        {
            if (!_pools.TryGetValue(key, out Queue<GameObject> q))
            {
                q = new Queue<GameObject>();
                _pools[key] = q;
                GameObject holder = new GameObject("Pool_" + key);
                holder.transform.SetParent(transform, false);
                _containers[key] = holder.transform;
            }

            GameObject obj = null;
            while (q.Count > 0 && obj == null)
                obj = q.Dequeue();

            if (obj == null)
                obj = fallbackFactory();

            obj.transform.SetParent(_containers[key], false);
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            return obj;
        }

        public void Despawn(string key, GameObject obj)
        {
            if (obj == null) return;
            obj.SetActive(false);
            if (_pools.TryGetValue(key, out Queue<GameObject> q))
                q.Enqueue(obj);
            else
                Destroy(obj);
        }
    }
}