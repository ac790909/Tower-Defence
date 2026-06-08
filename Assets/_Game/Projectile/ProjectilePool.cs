using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Projectile
{
    public class ProjectilePool : MonoBehaviour
    {
        public static ProjectilePool Instance { get; private set; }

        [SerializeField] private int preloadCount = 30;
        [SerializeField] private Transform poolParent;

        private Dictionary<string, Queue<GameObject>> pool = new Dictionary<string, Queue<GameObject>>();
        private Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Register(string key, GameObject prefab)
        {
            if (pool.ContainsKey(key)) return;

            prefabs[key] = prefab;
            pool[key] = new Queue<GameObject>();

            for (int i = 0; i < preloadCount; i++)
            {
                GameObject obj = Create(key);
                obj.SetActive(false);
                pool[key].Enqueue(obj);
            }
        }

        private GameObject Create(string key)
        {
            if (!prefabs.ContainsKey(key)) return null;
            GameObject obj = Instantiate(prefabs[key], poolParent != null ? poolParent : transform);
            obj.name = key;
            return obj;
        }

        public GameObject Get(string key)
        {
            if (!pool.ContainsKey(key)) return null;
            if (pool[key].Count > 0)
            {
                GameObject obj = pool[key].Dequeue();
                obj.SetActive(true);
                return obj;
            }
            var newObj = Create(key);
            if (newObj != null) newObj.SetActive(true);
            return newObj;
        }

        public void Return(string key, GameObject obj)
        {
            if (!pool.ContainsKey(key))
            {
                Destroy(obj);
                return;
            }

            // 清理投射物视觉状态，确保下次复用无残留
            var trail = obj.GetComponent<TrailRenderer>();
            if (trail != null) trail.Clear();

            obj.SetActive(false);
            obj.transform.position = Vector3.zero;
            obj.transform.rotation = Quaternion.identity;
            obj.transform.localScale = Vector3.one;
            pool[key].Enqueue(obj);
        }
    }
}
