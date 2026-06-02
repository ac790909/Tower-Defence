using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Core
{
    [System.Serializable]
    public class PoolInfo
    {
        public GameObject prefab;
        public int preloadCount = 10;
        public bool expandable = true;
        public Transform parent;
    }

    public class PoolManager : MonoBehaviour
    {
        public static PoolManager Instance { get; private set; }

        [SerializeField] private List<PoolInfo> pools = new List<PoolInfo>();
        private Dictionary<string, Queue<GameObject>> poolDictionary = new Dictionary<string, Queue<GameObject>>();
        private Dictionary<string, PoolInfo> poolInfoMap = new Dictionary<string, PoolInfo>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializePools();
        }

        private void InitializePools()
        {
            foreach (var pool in pools)
            {
                if (pool.prefab == null) continue;
                string key = pool.prefab.name;
                poolDictionary[key] = new Queue<GameObject>();
                poolInfoMap[key] = pool;

                Transform parent = pool.parent != null ? pool.parent : transform;
                for (int i = 0; i < pool.preloadCount; i++)
                {
                    GameObject obj = CreateNewObject(key);
                    obj.SetActive(false);
                    poolDictionary[key].Enqueue(obj);
                }
            }
        }

        private GameObject CreateNewObject(string key)
        {
            if (!poolInfoMap.ContainsKey(key)) return null;
            var info = poolInfoMap[key];
            GameObject obj = Instantiate(info.prefab, info.parent != null ? info.parent : transform);
            obj.name = key;
            return obj;
        }

        public GameObject Get(string key)
        {
            if (!poolDictionary.ContainsKey(key))
            {
                Debug.LogWarning($"Pool '{key}' does not exist");
                return null;
            }

            if (poolDictionary[key].Count > 0)
            {
                GameObject obj = poolDictionary[key].Dequeue();
                obj.SetActive(true);
                return obj;
            }

            if (poolInfoMap[key].expandable)
            {
                GameObject obj = CreateNewObject(key);
                obj.SetActive(true);
                return obj;
            }

            Debug.LogWarning($"Pool '{key}' exhausted and not expandable");
            return null;
        }

        public void Return(string key, GameObject obj)
        {
            if (!poolDictionary.ContainsKey(key))
            {
                Destroy(obj);
                return;
            }
            obj.SetActive(false);
            poolDictionary[key].Enqueue(obj);
        }

        public void RegisterPool(GameObject prefab, int preloadCount = 10, bool expandable = true, Transform parent = null)
        {
            string key = prefab.name;
            if (poolDictionary.ContainsKey(key)) return;

            poolDictionary[key] = new Queue<GameObject>();
            poolInfoMap[key] = new PoolInfo
            {
                prefab = prefab,
                preloadCount = preloadCount,
                expandable = expandable,
                parent = parent != null ? parent : transform
            };

            for (int i = 0; i < preloadCount; i++)
            {
                GameObject obj = CreateNewObject(key);
                obj.SetActive(false);
                poolDictionary[key].Enqueue(obj);
            }
        }

        public void ClearAll()
        {
            foreach (var kvp in poolDictionary)
            {
                foreach (var obj in kvp.Value)
                    Destroy(obj);
            }
            poolDictionary.Clear();
            poolInfoMap.Clear();
        }
    }
}
