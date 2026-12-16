using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class EnemyObjectPool : MonoBehaviour
{
    public static EnemyObjectPool Instance { get; private set; }

    [Header("Pool Configuration")]
    [SerializeField] private int defaultCapacity = 10;
    [SerializeField] private int maxPoolSize = 150;
    [SerializeField] private bool collectionCheck = true;

    private readonly Dictionary<GameObject, IObjectPool<GameObject>> poolDictionary = new Dictionary<GameObject, IObjectPool<GameObject>>();
    private readonly Dictionary<GameObject, GameObject> instanceToPrefabMap = new Dictionary<GameObject, GameObject>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private IObjectPool<GameObject> GetOrCreatePool(GameObject prefab)
    {
        if (poolDictionary.TryGetValue(prefab, out IObjectPool<GameObject> existingPool))
        {
            return existingPool;
        }

        IObjectPool<GameObject> newPool = new ObjectPool<GameObject>(
            createFunc: () =>
            {
                GameObject obj = Instantiate(prefab, transform);
                instanceToPrefabMap[obj] = prefab;
                return obj;
            },
            actionOnGet: obj =>
            {
                if (obj != null)
                {
                    obj.SetActive(true);
                }
            },
            actionOnRelease: obj =>
            {
                if (obj != null)
                {
                    obj.SetActive(false);
                }
            },
            actionOnDestroy: obj =>
            {
                if (obj != null)
                {
                    instanceToPrefabMap.Remove(obj);
                    Destroy(obj);
                }
            },
            collectionCheck: collectionCheck,
            defaultCapacity: defaultCapacity,
            maxSize: maxPoolSize
        );

        poolDictionary[prefab] = newPool;
        return newPool;
    }

    /// <summary>
    /// Retrieve an enemy instance from the pool.
    /// </summary>
    public GameObject GetEnemy(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
        {
            Debug.LogError("[EnemyObjectPool] Cannot spawn null prefab!");
            return null;
        }

        IObjectPool<GameObject> pool = GetOrCreatePool(prefab);
        GameObject enemyObj = pool.Get();

        if (enemyObj != null)
        {
            enemyObj.transform.position = position;
            enemyObj.transform.rotation = rotation;
        }

        return enemyObj;
    }

    /// <summary>
    /// Return an active enemy instance to the pool.
    /// </summary>
    public void ReturnEnemy(GameObject enemyObj)
    {
        if (enemyObj == null) return;

        if (instanceToPrefabMap.TryGetValue(enemyObj, out GameObject prefab))
        {
            if (poolDictionary.TryGetValue(prefab, out IObjectPool<GameObject> pool))
            {
                pool.Release(enemyObj);
                return;
            }
        }

        // Fallback if not tracked in pool
        enemyObj.SetActive(false);
    }
}
