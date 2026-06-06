using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Enemy
{
    public class EnemyPool : MonoBehaviour
    {
        public static EnemyPool Instance { get; private set; }

        [SerializeField] private int preloadCount = 20;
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

        /// <summary>Register a prefab under the given key. (原始接口，向后兼容)</summary>
        public void RegisterEnemy(string key, GameObject prefab)
        {
            if (pool.ContainsKey(key)) return;

            prefabs[key] = prefab;
            pool[key] = new Queue<GameObject>();

            for (int i = 0; i < preloadCount; i++)
            {
                GameObject obj = CreateEnemy(key);
                obj.SetActive(false);
                pool[key].Enqueue(obj);
            }
        }

        /// <summary>Register using EnemyConfig: key = config.enemyName, prefab = config.modelPrefab.</summary>
        public void RegisterEnemy(EnemyConfig config)
        {
            if (config == null || config.modelPrefab == null) return;
            RegisterEnemy(config.enemyName, config.modelPrefab);
        }

        private GameObject CreateEnemy(string key)
        {
            if (!prefabs.ContainsKey(key)) return null;
            GameObject obj = Instantiate(prefabs[key], poolParent != null ? poolParent : transform);
            obj.name = key;
            EnemyBase enemy = obj.GetComponent<EnemyBase>();
            if (enemy != null)
                enemy.SetPoolReference(this, key);
            return obj;
        }

        public GameObject Get(string key)
        {
            if (!pool.ContainsKey(key))
            {
                Debug.LogWarning($"[EnemyPool] Key '{key}' not registered. Ensure RegisterEnemy is called before Get.");
                return null;
            }

            if (pool[key].Count > 0)
            {
                GameObject obj = pool[key].Dequeue();
                obj.SetActive(true);
                return obj;
            }

            var newObj = CreateEnemy(key);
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
            obj.SetActive(false);
            obj.transform.position = Vector3.zero;
            obj.transform.rotation = Quaternion.identity;
            obj.transform.localScale = Vector3.one;
            pool[key].Enqueue(obj);
        }
    }
}
